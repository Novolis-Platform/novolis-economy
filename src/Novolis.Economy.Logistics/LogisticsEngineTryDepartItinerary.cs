using Novolis.Economy;
using Novolis.Economy.Production;

namespace Novolis.Economy.Logistics;

internal static class LogisticsEngineTryDepartItinerary
{
  public static ActiveShipment? Try(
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
    TransitProfile profile)
  {
    unitCost = Money.Zero;
    failReason = null;
    if (!TryValidate(itinerary, quantity, vehicle, corridors, out failReason))
      return null;

    var cargoKey = new InventoryKey(firmId, originHub.LocationId, productId);
    if (!TryTakeCargo(inventory, cargoKey, productId, quantity, now, ref unitCost, out failReason))
      return null;

    var shipment = CreateShipment(
      firmId, originHub, itinerary, vehicle, productId, quantity, fuelProductId, now, unitCost, profile);

    if (!TryOriginFuel(inventory, firmId, originHub, vehicle, productId, quantity, fuelProductId, cargoKey, unitCost, now, corridors, profile, shipment, out failReason))
      return null;

    MaybeBeginFirstLeg(shipment, corridors);
    return shipment;
  }

  private static bool TryValidate(
    Itinerary itinerary,
    Quantity quantity,
    VehicleClass vehicle,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    out string? failReason)
  {
    failReason = null;
    if (itinerary.LegCount == 0)
    {
      failReason = "empty-itinerary";
      return false;
    }

    if (quantity.Value > vehicle.CargoCapacity.Value)
    {
      failReason = "cargo-exceeds-vehicle";
      return false;
    }

    var firstCorridor = corridors[itinerary.CorridorIds[0]];
    if (quantity.Value > firstCorridor.MaxCargo.Value)
    {
      failReason = "cargo-exceeds-corridor";
      return false;
    }

    return true;
  }

  private static bool TryTakeCargo(
    InventoryStore inventory,
    InventoryKey cargoKey,
    ProductId productId,
    Quantity quantity,
    SimulationHour now,
    ref Money unitCost,
    out string? failReason)
  {
    failReason = null;
    if (quantity.Value <= 0m)
      return true;

    if (inventory.TryTake(cargoKey, quantity, out _, out var totalCost))
    {
      unitCost = Money.From(totalCost.Amount / quantity.Value);
      return true;
    }

    failReason = "cargo-unavailable";
    return false;
  }

  private static ActiveShipment CreateShipment(
    FirmId firmId,
    TransportHub originHub,
    Itinerary itinerary,
    VehicleClass vehicle,
    ProductId productId,
    Quantity quantity,
    ProductId? fuelProductId,
    SimulationHour now,
    Money unitCost,
    TransitProfile profile) =>
    new(
      ShipmentId.From(LogisticsEngineShipmentIds.Create(firmId, now, productId, quantity)),
      firmId,
      productId,
      quantity,
      unitCost,
      now,
      itinerary,
      vehicle,
      originHub.Id,
      fuelProductId)
    {
      Phase = ShipmentPhase.Loading,
      SegmentHoursRemaining = Math.Max(0, originHub.DwellHours),
      PlannedLegBurn = Quantity.Zero,
      LegHoursTotal = 0,
      TransitProfile = profile,
    };

  private static bool TryOriginFuel(
    InventoryStore inventory,
    FirmId firmId,
    TransportHub originHub,
    VehicleClass vehicle,
    ProductId productId,
    Quantity quantity,
    ProductId? fuelProductId,
    InventoryKey cargoKey,
    Money unitCost,
    SimulationHour now,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    TransitProfile profile,
    ActiveShipment shipment,
    out string? failReason)
  {
    failReason = null;
    if (fuelProductId is not { } fuelId)
      return true;

    var firstCorridor = corridors[shipment.Itinerary.CorridorIds[0]];
    var needed = ItineraryPlanner.FuelBurnForLeg(firstCorridor, vehicle, profile);
    if (LogisticsEngineBunker.TryBunker(inventory, firmId, originHub, fuelId, needed, vehicle, shipment, out _))
    {
      TopUpOriginTank(inventory, firmId, originHub, fuelId, vehicle, shipment);
      return true;
    }

    RestoreCargo(inventory, cargoKey, productId, quantity, unitCost, now);
    failReason = "fuel-unavailable";
    return false;
  }

  private static void TopUpOriginTank(
    InventoryStore inventory,
    FirmId firmId,
    TransportHub originHub,
    ProductId fuelId,
    VehicleClass vehicle,
    ActiveShipment shipment)
  {
    var room = Quantity.From(Math.Max(0m, vehicle.FuelTankCapacity.Value - shipment.OnboardFuel.Value));
    if (room.Value > 0m)
      LogisticsEngineBunker.TryBunker(inventory, firmId, originHub, fuelId, room, vehicle, shipment, out _);
  }

  private static void RestoreCargo(
    InventoryStore inventory,
    InventoryKey cargoKey,
    ProductId productId,
    Quantity quantity,
    Money unitCost,
    SimulationHour now)
  {
    if (quantity.Value <= 0m)
      return;

    inventory.Add(
      cargoKey,
      new ProductBatch(productId, quantity, new ProductQuality(100m), unitCost, now.Date, BrandId: null));
  }

  private static void MaybeBeginFirstLeg(
    ActiveShipment shipment,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors)
  {
    if (shipment.SegmentHoursRemaining != 0)
      return;

    Money tolls = Money.Zero;
    LogisticsEngine.BeginLegOrWait(shipment, corridors, hubs: null, berthUsage: null, canPayToll: null, ref tolls);
  }
}