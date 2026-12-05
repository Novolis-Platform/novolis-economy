using Novolis.Economy.Core;
using Novolis.Economy.Core.Holdings;
using Novolis.Economy.Core.Production;

namespace Novolis.Economy.Simulation.Bounded;

internal static class HouseholdConsumeMigrateStepLogic
{
  public static BoundedPeriodState Apply(BoundedPeriodState current)
  {
    var state = ConsumeHoldings(current);
    return ApplyMigration(state);
  }

  private static BoundedPeriodState ConsumeHoldings(BoundedPeriodState state)
  {
    foreach (var cohort in state.Cohorts.Values)
    {
      if (cohort.HouseholdEntityId is not { } hid)
        continue;
      var consumeRate = Math.Clamp(cohort.Profile.ConsumptionWeight, 0m, 1m);
      var holdings = PositionLedger.ResourceView(state)
        .Where(h => h.Owner.Equals(hid) && h.RegionId.Equals(cohort.RegionId))
        .ToList();
      foreach (var h in holdings)
      {
        if (!state.Resources.TryGetValue(h.ResourceId, out var res) ||
            res.Kind != ResourceKind.ConsumerGood)
          continue;
        var eat = h.Quantity * consumeRate;
        if (eat <= 0m)
          continue;
        state = state.WithEconomy(HoldingLedger.Debit(
          state, hid, h.RegionId, h.ResourceId, eat));
      }
    }

    return state;
  }

  private static BoundedPeriodState ApplyMigration(BoundedPeriodState state)
  {
    var cohorts = new Dictionary<CohortId, HouseholdCohort>(state.Cohorts);
    var migrated = 0;
    var taxRate = state.Specification.Fiscal.HouseholdTaxRate > 0m
      ? state.Specification.Fiscal.HouseholdTaxRate
      : state.Policy.HouseholdTaxRate;
    var taxPush = taxRate >= state.Specification.Migration.TaxPushThreshold;

    foreach (var cohort in state.Cohorts.Values.ToList())
    {
      if (!HouseholdConsumeMigrateStepMigration.TryApplyMove(
            state, cohorts, cohort, taxPush, ref migrated, out var nextCohorts))
        continue;
      cohorts = nextCohorts;
    }

    return state with
    {
      Cohorts = cohorts,
      Scratch = state.Scratch with { HouseholdsMigrated = migrated },
    };
  }
}