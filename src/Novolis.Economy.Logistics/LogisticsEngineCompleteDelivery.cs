using Novolis.Economy;
using Novolis.Economy.Production;

namespace Novolis.Economy.Logistics;

internal static class LogisticsEngineCompleteDelivery
{
  public static void Complete(
    ActiveShipment shipment,
    InventoryStore inventory,
    IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
    List<ActiveShipment> delivered)
  {
    if (shipment.Quantity.Value <= 0m)
    {
      MarkEmptyDelivered(shipment, delivered);
      return;
    }

    var hub = hubs[shipment.CurrentHubId];
    if (TryDeferForStoreLimit(shipment, inventory, hub))
      return;

    if (!TryAcceptCargo(shipment, inventory, hub))
    {
      shipment.Phase = ShipmentPhase.Unloading;
      shipment.SegmentHoursRemaining = Math.Max(1, hub.DwellHours);
      return;
    }

    MarkDelivered(shipment, delivered);
  }

  private static void MarkEmptyDelivered(ActiveShipment shipment, List<ActiveShipment> delivered)
  {
    shipment.Status = ShipmentStatus.Delivered;
    shipment.Phase = ShipmentPhase.Delivered;
    delivered.Add(shipment);
  }

  private static bool TryDeferForStoreLimit(
    ActiveShipment shipment,
    InventoryStore inventory,
    TransportHub hub)
  {
    if (!inventory.Limits.TryGetHard(hub.LocationId, shipment.ProductId, out _))
      return false;

    var room = inventory.Limits.Room(inventory, hub.LocationId, shipment.ProductId);
    if (room + 0.0000001m >= shipment.Quantity.Value)
      return false;

    shipment.Phase = ShipmentPhase.Unloading;
    shipment.SegmentHoursRemaining = Math.Max(1, hub.DwellHours);
    return true;
  }

  private static bool TryAcceptCargo(
    ActiveShipment shipment,
    InventoryStore inventory,
    TransportHub hub)
  {
    var key = new InventoryKey(shipment.FirmId, hub.LocationId, shipment.ProductId);
    var accepted = inventory.Add(
      key,
      new ProductBatch(
        shipment.ProductId,
        shipment.Quantity,
        new ProductQuality(100m),
        shipment.UnitCost,
        shipment.DepartedAt.Date,
        BrandId: null));
    return accepted.Value + 0.0000001m >= shipment.Quantity.Value;
  }

  private static void MarkDelivered(ActiveShipment shipment, List<ActiveShipment> delivered)
  {
    shipment.Status = ShipmentStatus.Delivered;
    shipment.Phase = ShipmentPhase.Delivered;
    delivered.Add(shipment);
  }
}