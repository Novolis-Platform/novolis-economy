using Novolis.Economy.Production;

namespace Novolis.Economy.Logistics;

internal static class LogisticsEngineAdvanceHourHubStall
{
  public static void ResetHubStallOrDefer(
    ActiveShipment shipment,
    InventoryStore inventory,
    IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
    List<ActiveShipment> delivered)
  {
    if (shipment.Phase == ShipmentPhase.Underway)
      shipment.HubStallHours = 0;
    else if (shipment.Phase == ShipmentPhase.Loading)
      LogisticsEngine.DeferAtHubForFuelOrToll(shipment, inventory, hubs, delivered);
  }
}