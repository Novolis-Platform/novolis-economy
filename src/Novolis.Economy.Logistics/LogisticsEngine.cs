using Novolis.Economy;
using Novolis.Economy.Production;

namespace Novolis.Economy.Logistics;

/// <summary>Advances and creates shipments (legacy single-leg and multi-leg hub network).</summary>
public static class LogisticsEngine
{
  /// <summary>
  /// Hours a multi-leg shipment may remain stuck at a hub waiting for fuel or toll payment
  /// before cargo is unloaded in place and the shipment cancelled.
  /// </summary>
  public const int MaxHubStallHours = 48;

  /// <summary>Legacy: pulls stock and creates an in-transit shipment on a FreightRoute.</summary>
  public static ActiveShipment? TryDepart(
    InventoryStore inventory,
    FirmId firmId,
    FreightRoute route,
    ProductId productId,
    Quantity quantity,
    SimulationHour now,
    out Money unitCost)
  {
    unitCost = Money.Zero;
    var key = new InventoryKey(firmId, route.Origin, productId);
    if (!inventory.TryTake(key, quantity, out _, out var totalCost) || quantity.Value <= 0m)
    {
      return null;
    }

    unitCost = Money.From(totalCost.Amount / quantity.Value);
    return new ActiveShipment(
      ShipmentId.From(LogisticsEngineShipmentIds.Create(firmId, now, productId, quantity)),
      firmId,
      route.Id,
      productId,
      quantity,
      unitCost,
      Math.Max(1, route.TransitHours),
      now);
  }

  /// <summary>
  /// Multi-leg: pull cargo at origin hub, begin loading dwell, bunker for first leg when fuel is configured.
  /// Pass quantity zero for empty reposition (no inventory take).
  /// </summary>
  public static ActiveShipment? TryDepartItinerary(
    InventoryStore inventory,
    FirmId firmId,
    TransportHub originHub,
    Itinerary itinerary,
    VehicleClass vehicle,
    ProductId productId,
    Quantity quantity,
    ProductId? fuelProductId,
    SimulationHour now,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    out Money unitCost,
    out string? failReason,
    TransitProfile profile = TransitProfile.StandardCommercial) =>
    LogisticsEngineTryDepartItinerary.Try(
      inventory,
      firmId,
      originHub,
      itinerary,
      vehicle,
      productId,
      quantity,
      fuelProductId,
      now,
      corridors,
      out unitCost,
      out failReason,
      profile);

  /// <summary>Ticks all shipments one hour.</summary>
  public static LogisticsTickResult AdvanceHour(
    IList<ActiveShipment> shipments,
    InventoryStore inventory,
    IReadOnlyDictionary<FreightRouteId, FreightRoute> routes,
    IReadOnlyDictionary<TransportHubId, TransportHub>? hubs = null,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor>? corridors = null,
    Dictionary<TransportHubId, int>? berthUsage = null,
    Func<FirmId, Money, bool>? tryPayToll = null,
    Money fuelUnitCost = default) =>
    LogisticsEngineAdvanceHour.AdvanceHour(
      shipments,
      inventory,
      routes,
      hubs,
      corridors,
      berthUsage,
      tryPayToll,
      fuelUnitCost);

  /// <summary>
  /// Counts a fuel/toll stall hour. After <see cref="MaxHubStallHours"/>, unloads cargo at the
  /// current hub and cancels so the hull can resume work.
  /// </summary>
  /// <returns>True when the shipment was abandoned.</returns>
  internal static bool DeferAtHubForFuelOrToll(
    ActiveShipment shipment,
    InventoryStore inventory,
    IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
    List<ActiveShipment> delivered)
  {
    _ = delivered;
    shipment.HubStallHours++;
    if (shipment.HubStallHours >= MaxHubStallHours)
    {
      AbandonAtCurrentHub(shipment, inventory, hubs);
      return true;
    }

    shipment.Phase = ShipmentPhase.Loading;
    shipment.SegmentHoursRemaining = 1;
    return false;
  }

  private static void AbandonAtCurrentHub(
    ActiveShipment shipment,
    InventoryStore inventory,
    IReadOnlyDictionary<TransportHubId, TransportHub> hubs)
  {
    var hub = hubs[shipment.CurrentHubId];
    inventory.Add(
      new InventoryKey(shipment.FirmId, hub.LocationId, shipment.ProductId),
      new ProductBatch(
        shipment.ProductId,
        shipment.Quantity,
        new ProductQuality(100m),
        shipment.UnitCost,
        shipment.DepartedAt.Date,
        BrandId: null));
    shipment.Status = ShipmentStatus.Cancelled;
    shipment.Phase = ShipmentPhase.Cancelled;
    shipment.HubStallHours = 0;
  }

  internal static bool EnsureFuelForNextLeg(
    ActiveShipment shipment,
    InventoryStore inventory,
    IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    Money fuelUnitCost,
    ref Quantity fuelBunkered)
  {
    _ = fuelUnitCost;
    if (shipment.FuelProductId is not { } fuelId || shipment.Vehicle is null)
    {
      return true;
    }

    var next = corridors[shipment.Itinerary.CorridorIds[shipment.LegIndex]];
    var burn = ItineraryPlanner.FuelBurnForLeg(next, shipment.Vehicle, shipment.TransitProfile);
    var deficit = Quantity.From(Math.Max(0m, burn.Value - shipment.OnboardFuel.Value));
    if (deficit.Value > 0m)
    {
      if (!LogisticsEngineBunker.TryBunker(
            inventory,
            shipment.FirmId,
            hubs[shipment.CurrentHubId],
            fuelId,
            deficit,
            shipment.Vehicle,
            shipment,
            out var bunkered))
      {
        return false;
      }

      fuelBunkered = Quantity.From(fuelBunkered.Value + bunkered.Value);
    }

    // Opportunistic top-up so later legs need fewer mid-hub bunkers.
    var room = Quantity.From(Math.Max(0m, shipment.Vehicle.FuelTankCapacity.Value - shipment.OnboardFuel.Value));
    if (room.Value > 0m
        && LogisticsEngineBunker.TryBunker(
          inventory,
          shipment.FirmId,
          hubs[shipment.CurrentHubId],
          fuelId,
          room,
          shipment.Vehicle,
          shipment,
          out var topped))
    {
      fuelBunkered = Quantity.From(fuelBunkered.Value + topped.Value);
    }

    return true;
  }

  internal static void StartFinalUnload(
    ActiveShipment shipment,
    IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
    InventoryStore inventory,
    List<ActiveShipment> delivered)
  {
    shipment.Phase = ShipmentPhase.Unloading;
    shipment.SegmentHoursRemaining = Math.Max(0, hubs[shipment.CurrentHubId].DwellHours);
    if (shipment.SegmentHoursRemaining == 0)
    {
      CompleteDelivery(shipment, inventory, hubs, delivered);
    }
  }

  internal static void AdvanceLegacy(
    ActiveShipment shipment,
    InventoryStore inventory,
    IReadOnlyDictionary<FreightRouteId, FreightRoute> routes,
    List<ActiveShipment> delivered)
  {
    shipment.HoursRemaining--;
    if (shipment.HoursRemaining > 0)
    {
      return;
    }

    if (!routes.TryGetValue(shipment.RouteId, out var route))
    {
      shipment.Status = ShipmentStatus.Cancelled;
      return;
    }

    var accepted = inventory.Add(
      new InventoryKey(shipment.FirmId, route.Destination, shipment.ProductId),
      new ProductBatch(
        shipment.ProductId,
        shipment.Quantity,
        new ProductQuality(100m),
        shipment.UnitCost,
        shipment.DepartedAt.Date,
        BrandId: null));
    if (accepted.Value < shipment.Quantity.Value)
    {
      shipment.Quantity = accepted;
    }

    shipment.Status = ShipmentStatus.Delivered;
    shipment.Phase = ShipmentPhase.Delivered;
    delivered.Add(shipment);
  }

  internal static void CompleteDelivery(
    ActiveShipment shipment,
    InventoryStore inventory,
    IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
    List<ActiveShipment> delivered) =>
    LogisticsEngineCompleteDelivery.Complete(shipment, inventory, hubs, delivered);

  internal static void BeginLegOrWait(
    ActiveShipment shipment,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    IReadOnlyDictionary<TransportHubId, TransportHub>? hubs,
    Dictionary<TransportHubId, int>? berthUsage,
    Func<FirmId, Money, bool>? canPayToll,
    ref Money tollsPaid,
    List<(ActiveShipment Shipment, TransportCorridorId CorridorId)>? legStarts = null)
  {
    if (hubs is not null && berthUsage is not null && !TryClaimBerth(shipment.CurrentHubId, hubs, berthUsage))
    {
      shipment.Phase = ShipmentPhase.WaitingBerth;
      return;
    }

    BeginLeg(shipment, corridors, canPayToll, ref tollsPaid, legStarts);
  }

  internal static void BeginLeg(
    ActiveShipment shipment,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    Func<FirmId, Money, bool>? tryPayToll,
    ref Money tollsPaid,
    List<(ActiveShipment Shipment, TransportCorridorId CorridorId)>? legStarts) =>
    LogisticsEngineBeginLeg.Begin(shipment, corridors, tryPayToll, ref tollsPaid, legStarts);

  internal static bool TryClaimBerth(
    TransportHubId hubId,
    IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
    Dictionary<TransportHubId, int> berthUsage)
  {
    if (!hubs.TryGetValue(hubId, out var hub) || hub.BerthCapacity <= 0)
    {
      return true;
    }

    var used = berthUsage.GetValueOrDefault(hubId);
    if (used >= hub.BerthCapacity)
    {
      return false;
    }

    berthUsage[hubId] = used + 1;
    return true;
  }

}
