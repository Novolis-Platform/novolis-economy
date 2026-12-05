using Novolis.Economy;
using Novolis.Economy.Accounting;

namespace Novolis.Economy.Simulation.Phases;

internal static class AllocateLaborPhaseFirmPay
{
  public static void AllocateOneFirm(
    EconomyWorld world,
    SimulationContext context,
    FirmId firmId,
    decimal available,
    decimal crewDemand)
  {
    var planned = world.ProductionPlans
      .Where(p => p.Key.Firm == firmId)
      .Sum(p => p.Value.Value * world.Policy.LaborHoursPerOutputUnit);
    var crewAllocated = Math.Min(crewDemand, available);
    var manufacturingCap = Math.Max(0m, available - crewAllocated);
    var allocated = Math.Min(manufacturingCap, planned);
    world.AllocatedLaborHours[firmId] = allocated;
    AccrueWages(world, context, firmId, allocated + crewAllocated);
  }

  private static void AccrueWages(
    EconomyWorld world,
    SimulationContext context,
    FirmId firmId,
    decimal laborHours)
  {
    var wage = Money.From(laborHours * world.Policy.WageRatePerHour.Amount);
    if (wage.Amount <= 0m || !world.Ledgers.TryGetValue(firmId, out var ledger))
      return;

    LedgerEngine.AccrueWages(ledger, wage, context.State.Clock.Date);
    world.AccruedWages[firmId] = world.AccruedWages.GetValueOrDefault(firmId) + wage;
  }
}