using Novolis.Economy;
using Novolis.Economy.Accounting;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation.Phases;

internal static class RunProductionPhaseWork
{
  public static void Run(SimulationContext context)
  {
    var world = context.State.World;
    var hour = context.State.Clock;
    var inventoryBefore = CoreInventoryBridge.Snapshot(world);

    if (world.Policy.EnableSpoilage)
      ApplySpoilage(context, world, hour);

    RunProductionPlans(context, world, hour);
    CoreInventoryBridge.ReconcileChanges(world, inventoryBefore);
  }

  private static void ApplySpoilage(SimulationContext context, EconomyWorld world, SimulationHour hour)
  {
    foreach (var (key, qty, cost) in ProductionEngine.ApplySpoilage(world.Inventory, world.Products, hour))
    {
      if (world.Ledgers.TryGetValue(key.FirmId, out var ledger) && cost.Amount > 0m)
        LedgerEngine.WriteOffInventory(ledger, cost, hour.Date);

      context.State.AppendEvent(new InventorySpoiled(hour, key.FirmId, key.ProductId, qty));
    }
  }

  private static void RunProductionPlans(
    SimulationContext context,
    EconomyWorld world,
    SimulationHour hour)
  {
    foreach (var plan in world.ProductionPlans.OrderBy(p => p.Key.Firm.Value).ThenBy(p => p.Key.Product.Value))
    {
      if (!TryRunPlan(context, world, hour, plan.Key, plan.Value))
        continue;
    }
  }

  private static bool TryRunPlan(
    SimulationContext context,
    EconomyWorld world,
    SimulationHour hour,
    (FirmId Firm, FacilityId Facility, ProductId Product) planKey,
    Quantity planRate)
  {
    if (!world.Facilities.TryGetValue(planKey.Facility, out var facility) ||
        !world.Products.TryGetValue(planKey.Product, out var product))
      return false;

    var labor = world.AllocatedLaborHours.GetValueOrDefault(planKey.Firm);
    var productivity = world.Productivity.GetValueOrDefault(planKey.Firm, 1m);
    var produced = ProductionEngine.TryProduce(
      product,
      world.Inventory,
      planKey.Firm,
      facility.StorageLocation,
      planRate,
      facility.ManufacturingCapacity,
      labor,
      world.Policy.LaborHoursPerOutputUnit,
      productivity,
      hour.Date,
      out var unitCost);
    if (produced.Value <= 0m)
      return false;

    var usedLabor = produced.Value * world.Policy.LaborHoursPerOutputUnit;
    world.AllocatedLaborHours[planKey.Firm] = Math.Max(0m, labor - usedLabor);
    context.State.AppendEvent(new BatchProduced(
      hour, planKey.Firm, planKey.Facility, planKey.Product, produced, unitCost));
    return true;
  }
}