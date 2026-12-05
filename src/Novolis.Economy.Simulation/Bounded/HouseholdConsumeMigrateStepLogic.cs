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
      if (!TryMigrateCohort(state, cohorts, cohort, taxPush, ref migrated, out var nextCohorts))
        continue;
      cohorts = nextCohorts;
    }

    return state with
    {
      Cohorts = cohorts,
      Scratch = state.Scratch with { HouseholdsMigrated = migrated },
    };
  }

  private static bool TryMigrateCohort(
    BoundedPeriodState state,
    Dictionary<CohortId, HouseholdCohort> cohorts,
    HouseholdCohort cohort,
    bool taxPush,
    ref int migrated,
    out Dictionary<CohortId, HouseholdCohort> updatedCohorts)
  {
    updatedCohorts = cohorts;
    if (cohort.Profile.MigrationPreference < 0.5m || cohort.HouseholdCount <= 0)
      return false;
    if (!state.Regions.TryGetValue(cohort.RegionId, out var home))
      return false;
    if (!cohorts.TryGetValue(cohort.Id, out var live) || live.HouseholdCount <= 0)
      return false;

    var tempState = state with { Cohorts = cohorts };
    var overflow = RegionCapacity.RemainingLiving(tempState, home) < 0;
    var taxMotivated = taxPush &&
                       live.Profile.MigrationPreference >=
                       state.Specification.Migration.MinimumMigrationPreference;
    if (!overflow && !taxMotivated)
      return false;

    var candidates = state.Regions.Values
      .Where(r => !r.Id.Equals(live.RegionId))
      .Select(r => (Region: r, Slack: RegionCapacity.RemainingLiving(tempState, r)))
      .Where(x => x.Slack > 0)
      .OrderByDescending(x => x.Slack)
      .ToList();
    if (candidates.Count == 0)
      return false;

    var target = candidates[0].Region;
    var slack = (int)candidates[0].Slack;
    int move;
    if (overflow)
      move = Math.Min(live.HouseholdCount, slack);
    else
      move = Math.Min(Math.Max(1, live.HouseholdCount / 2), slack);

    if (move <= 0)
      return false;

    updatedCohorts = new Dictionary<CohortId, HouseholdCohort>(cohorts);
    if (move >= live.HouseholdCount)
    {
      updatedCohorts[live.Id] = live with { RegionId = target.Id };
      migrated += live.HouseholdCount;
    }
    else
    {
      updatedCohorts[live.Id] = live with { HouseholdCount = live.HouseholdCount - move };
      var splitId = DeterministicIds.CohortSplitIdFor(state, live.Id, target.Id, move);
      updatedCohorts[splitId] = live with { Id = splitId, RegionId = target.Id, HouseholdCount = move };
      migrated += move;
    }

    return true;
  }
}