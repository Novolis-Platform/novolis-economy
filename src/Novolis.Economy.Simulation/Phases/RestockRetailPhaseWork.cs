using Novolis.Economy;
using Novolis.Economy.Logistics;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation.Phases;

internal static class RestockRetailPhaseWork
{
  public static void Run(SimulationContext context)
  {
    var world = context.State.World;
    var hour = context.State.Clock;
    foreach (var (facilityId, routeId) in world.RestockRoutes.OrderBy(kv => kv.Key.Value))
    {
      if (!TryGetRestockFacility(world, facilityId, routeId, out var facility, out var route))
        continue;

      RestockFacilityProducts(context, world, hour, facilityId, facility, route);
    }
  }

  private static bool TryGetRestockFacility(
    EconomyWorld world,
    FacilityId facilityId,
    FreightRouteId routeId,
    out FacilityBinding facility,
    out FreightRoute route)
  {
    facility = null!;
    route = null!;
    if (!world.Facilities.TryGetValue(facilityId, out facility!)
        || !world.Routes.TryGetValue(routeId, out route!)
        || facility.RetailLocation is null)
      return false;

    return true;
  }

  private static void RestockFacilityProducts(
    SimulationContext context,
    EconomyWorld world,
    SimulationHour hour,
    FacilityId facilityId,
    FacilityBinding facility,
    FreightRoute route)
  {
    var products = world.RetailPrices
      .Where(p => p.Key.Firm == facility.FirmId && p.Key.Facility == facilityId)
      .Select(p => p.Key.Product)
      .Distinct()
      .OrderBy(p => p.Value);

    foreach (var productId in products)
      TryRestockOneProduct(context, world, hour, facility, route, productId);
  }

  private static void TryRestockOneProduct(
    SimulationContext context,
    EconomyWorld world,
    SimulationHour hour,
    FacilityBinding facility,
    FreightRoute route,
    ProductId productId)
  {
    var key = new InventoryKey(facility.FirmId, facility.StorageLocation, productId);
    var available = world.Inventory.GetQuantity(key);
    if (available.Value <= 0m)
      return;

    var qty = Quantity.From(Math.Min(available.Value, route.Capacity.Value));
    var inventoryBefore = CoreInventoryBridge.Snapshot(world);
    var shipment = LogisticsEngine.TryDepart(
      world.Inventory, facility.FirmId, route, productId, qty, hour, out _);
    CoreInventoryBridge.ReconcileChanges(world, inventoryBefore);
    if (shipment is null)
      return;

    world.Shipments.Add(shipment);
    context.State.AppendEvent(new ShipmentDeparted(
      hour, shipment.Id.Value, facility.FirmId, productId, qty));
  }
}