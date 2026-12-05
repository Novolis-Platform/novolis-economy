using Novolis.Economy;
using Novolis.Economy.Production;

namespace Novolis.Economy.Logistics;

internal static class LogisticsEngineBunker
{
  public static bool TryBunker(
    InventoryStore inventory,
    FirmId firmId,
    TransportHub hub,
    ProductId fuelProductId,
    Quantity needed,
    VehicleClass vehicle,
    ActiveShipment shipment,
    out Quantity bunkered)
  {
    bunkered = Quantity.Zero;
    if (needed.Value <= 0m)
      return true;

    var buy = ComputeBuyQuantity(shipment, vehicle, needed);
    if (buy.Value <= 0m)
      return shipment.OnboardFuel.Value + 0.0000001m >= needed.Value;

    var key = new InventoryKey(firmId, hub.LocationId, fuelProductId);
    if (!inventory.TryTake(key, buy, out _, out _))
      return false;

    shipment.OnboardFuel = Quantity.From(shipment.OnboardFuel.Value + buy.Value);
    bunkered = buy;
    return shipment.OnboardFuel.Value + 0.0000001m >= needed.Value;
  }

  private static Quantity ComputeBuyQuantity(ActiveShipment shipment, VehicleClass vehicle, Quantity needed)
  {
    var room = Quantity.From(Math.Max(0m, vehicle.FuelTankCapacity.Value - shipment.OnboardFuel.Value));
    return Quantity.From(Math.Min(needed.Value, room.Value));
  }
}