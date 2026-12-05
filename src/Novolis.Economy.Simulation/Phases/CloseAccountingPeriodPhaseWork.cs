using Novolis.Economy;
using Novolis.Economy.Accounting;

namespace Novolis.Economy.Simulation.Phases;

internal static class CloseAccountingPeriodPhaseWork
{
  public static void Run(SimulationContext context)
  {
    var world = context.State.World;
    var hour = context.State.Clock;
    if (!ShouldClosePeriod(world, hour))
      return;

    AdvanceCorePeriod(context, world);
    EmitPeriodClosedEvents(context, world, hour);
    ResetCohortBudgetsIfNeeded(world);
  }

  private static bool ShouldClosePeriod(EconomyWorld world, SimulationHour hour)
  {
    var period = world.Policy.PeriodHours;
    return period > 0 && (hour.HourIndex + 1) % period == 0;
  }

  private static void AdvanceCorePeriod(SimulationContext context, EconomyWorld world)
  {
    world.CoreState = context.PeriodEngine.Advance(world.CoreState).Economy;
  }

  private static void EmitPeriodClosedEvents(
    SimulationContext context,
    EconomyWorld world,
    SimulationHour hour)
  {
    foreach (var firmId in world.Firms.Keys.OrderBy(id => id.Value))
      context.State.AppendEvent(new AccountingPeriodClosed(firmId, hour.Date, hour));
  }

  private static void ResetCohortBudgetsIfNeeded(EconomyWorld world)
  {
    if (world.Policy.CohortBudgetResetMode == CohortBudgetResetMode.CarryForward)
      return;

    foreach (var cohort in world.Cohorts)
      cohort.ResetBudget();
  }
}