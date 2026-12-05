using Novolis.Economy;
using Novolis.Economy.Accounting;
using Novolis.Economy.Logistics;

namespace Novolis.Economy.Simulation.Phases;

internal static class AllocateLaborPhaseWork
{
  public static void Run(SimulationContext context)
  {
    var world = context.State.World;
    world.AllocatedLaborHours.Clear();
    var crewDemand = BuildCrewDemand(world);

    if (world.RegionLaborPoolsActive)
      AllocateLaborRegionPools.Apply(world);

    AllocateFirmLabor(world, context, crewDemand);
  }

  private static Dictionary<FirmId, decimal> BuildCrewDemand(EconomyWorld world)
  {
    var crewDemand = new Dictionary<FirmId, decimal>();
    foreach (var shipment in world.Shipments.Where(s =>
               !s.IsLegacy && s.Phase == ShipmentPhase.Underway && s.Vehicle is not null))
    {
      var hours = shipment.Vehicle!.CrewLaborPerUnderwayHour;
      crewDemand[shipment.FirmId] = crewDemand.GetValueOrDefault(shipment.FirmId) + hours;
    }

    return crewDemand;
  }

  private static void AllocateFirmLabor(
    EconomyWorld world,
    SimulationContext context,
    Dictionary<FirmId, decimal> crewDemand)
  {
    foreach (var (firmId, available) in world.AvailableLaborHours.OrderBy(kv => kv.Key.Value))
    {
      if (world.IsHousehold(firmId))
        continue;

      var planned = world.ProductionPlans
        .Where(p => p.Key.Firm == firmId)
        .Sum(p => p.Value.Value * world.Policy.LaborHoursPerOutputUnit);
      var crew = crewDemand.GetValueOrDefault(firmId);
      var crewAllocated = Math.Min(crew, available);
      var manufacturingCap = Math.Max(0m, available - crewAllocated);
      var allocated = Math.Min(manufacturingCap, planned);
      world.AllocatedLaborHours[firmId] = allocated;
      var wage = Money.From((allocated + crewAllocated) * world.Policy.WageRatePerHour.Amount);
      if (wage.Amount <= 0m || !world.Ledgers.TryGetValue(firmId, out var ledger))
        continue;

      LedgerEngine.AccrueWages(ledger, wage, context.State.Clock.Date);
      world.AccruedWages[firmId] = world.AccruedWages.GetValueOrDefault(firmId) + wage;
    }
  }
}