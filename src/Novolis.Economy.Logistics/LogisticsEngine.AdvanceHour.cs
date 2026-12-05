using Novolis.Economy;
using Novolis.Economy.Production;

namespace Novolis.Economy.Logistics;

internal static class LogisticsEngineAdvanceHour
{
  /// <summary>Ticks all shipments one hour.</summary>
  public static LogisticsTickResult AdvanceHour(
    IList<ActiveShipment> shipments,
    InventoryStore inventory,
    IReadOnlyDictionary<FreightRouteId, FreightRoute> routes,
    IReadOnlyDictionary<TransportHubId, TransportHub>? hubs = null,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor>? corridors = null,
    Dictionary<TransportHubId, int>? berthUsage = null,
    Func<FirmId, Money, bool>? tryPayToll = null,
    Money fuelUnitCost = default)
  {
    hubs ??= new Dictionary<TransportHubId, TransportHub>();
    corridors ??= new Dictionary<TransportCorridorId, TransportCorridor>();
    berthUsage ??= new Dictionary<TransportHubId, int>();
    if (fuelUnitCost.Amount <= 0m)
      fuelUnitCost = Money.From(1m);

    var state = new LogisticsAdvanceHourTickState();
    foreach (var shipment in shipments
               .Where(s => s.Status == ShipmentStatus.InTransit)
               .OrderBy(s => s.Id.Value))
    {
      AdvanceOneInTransitShipment(
        shipment,
        inventory,
        routes,
        hubs,
        corridors,
        berthUsage,
        tryPayToll,
        fuelUnitCost,
        state);
    }

    return state.ToResult();
  }

  private static void AdvanceOneInTransitShipment(
    ActiveShipment shipment,
    InventoryStore inventory,
    IReadOnlyDictionary<FreightRouteId, FreightRoute> routes,
    IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    Dictionary<TransportHubId, int> berthUsage,
    Func<FirmId, Money, bool>? tryPayToll,
    Money fuelUnitCost,
    LogisticsAdvanceHourTickState state)
  {
    shipment.CrewLaborThisTick = 0m;

    if (shipment.IsLegacy)
    {
      LogisticsEngine.AdvanceLegacy(shipment, inventory, routes, state.Delivered);
      return;
    }

    if (shipment.Vehicle is null || corridors.Count == 0 || hubs.Count == 0)
    {
      shipment.Phase = ShipmentPhase.Cancelled;
      shipment.Status = ShipmentStatus.Cancelled;
      return;
    }

    switch (shipment.Phase)
    {
      case ShipmentPhase.WaitingBerth:
        AdvanceWaitingBerth(shipment, inventory, hubs, corridors, tryPayToll, fuelUnitCost, berthUsage, state);
        break;
      case ShipmentPhase.Loading:
      case ShipmentPhase.Unloading:
        AdvanceLoadingOrUnloading(shipment, inventory, hubs, corridors, tryPayToll, fuelUnitCost, berthUsage, state);
        break;
      case ShipmentPhase.Underway:
        LogisticsEngineAdvanceHourUnderway.Advance(
          shipment, inventory, hubs, corridors, tryPayToll, fuelUnitCost, berthUsage, state);
        break;
    }
  }

  private static void AdvanceWaitingBerth(
    ActiveShipment shipment,
    InventoryStore inventory,
    IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    Func<FirmId, Money, bool>? tryPayToll,
    Money fuelUnitCost,
    Dictionary<TransportHubId, int> berthUsage,
    LogisticsAdvanceHourTickState state)
  {
    if (!LogisticsEngine.TryClaimBerth(shipment.CurrentHubId, hubs, berthUsage))
      return;

    if (shipment.LegIndex >= shipment.Itinerary.LegCount)
    {
      LogisticsEngine.StartFinalUnload(shipment, hubs, inventory, state.Delivered);
      return;
    }

    if (!state.TryEnsureFuelForNextLeg(shipment, inventory, hubs, corridors, fuelUnitCost))
    {
      LogisticsEngine.DeferAtHubForFuelOrToll(shipment, inventory, hubs, state.Delivered);
      return;
    }

    state.BeginLegAndAccumulateTolls(shipment, corridors, tryPayToll);
    LogisticsEngineAdvanceHourHubStall.ResetHubStallOrDefer(shipment, inventory, hubs, state.Delivered);
  }

  private static void AdvanceLoadingOrUnloading(
    ActiveShipment shipment,
    InventoryStore inventory,
    IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    Func<FirmId, Money, bool>? tryPayToll,
    Money fuelUnitCost,
    Dictionary<TransportHubId, int> berthUsage,
    LogisticsAdvanceHourTickState state)
  {
    if (shipment.SegmentHoursRemaining > 0)
      shipment.SegmentHoursRemaining--;

    if (shipment.SegmentHoursRemaining > 0)
      return;

    if (shipment.Phase == ShipmentPhase.Unloading && shipment.LegIndex >= shipment.Itinerary.LegCount)
    {
      LogisticsEngine.CompleteDelivery(shipment, inventory, hubs, state.Delivered);
      return;
    }

    if (shipment.LegIndex >= shipment.Itinerary.LegCount)
      return;

    if (!state.TryEnsureFuelForNextLeg(shipment, inventory, hubs, corridors, fuelUnitCost))
    {
      LogisticsEngine.DeferAtHubForFuelOrToll(shipment, inventory, hubs, state.Delivered);
      return;
    }

    state.BeginLegOrWaitAndAccumulateTolls(shipment, corridors, hubs, berthUsage, tryPayToll);
    if (shipment.Phase == ShipmentPhase.Underway)
      shipment.HubStallHours = 0;
    else if (shipment.Phase == ShipmentPhase.Loading)
      LogisticsEngine.DeferAtHubForFuelOrToll(shipment, inventory, hubs, state.Delivered);
  }

}