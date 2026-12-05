using Novolis.Economy;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation.Phases;

internal static class RunProductionPhaseRecord
{
  public static void Record(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    (FirmId Firm, FacilityId Facility, ProductId Product) planKey,
    Quantity produced,
    Money unitCost,
    decimal laborBefore)
  {
    var usedLabor = produced.Value * world.Policy.LaborHoursPerOutputUnit;
    world.AllocatedLaborHours[planKey.Firm] = Math.Max(0m, laborBefore - usedLabor);
    context.State.AppendEvent(new BatchProduced(
      hour, planKey.Firm, planKey.Facility, planKey.Product, produced, unitCost));
  }
}