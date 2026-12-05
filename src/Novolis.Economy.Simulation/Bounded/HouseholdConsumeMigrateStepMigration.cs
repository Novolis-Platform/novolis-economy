using Novolis.Economy.Core;

namespace Novolis.Economy.Simulation.Bounded;

internal static class HouseholdConsumeMigrateStepMigration
{
  public static bool TryApplyMove(
    BoundedPeriodState state,
    Dictionary<CohortId, HouseholdCohort> cohorts,
    HouseholdCohort cohort,
    bool taxPush,
    ref int migrated,
    out Dictionary<CohortId, HouseholdCohort> updatedCohorts)
  {
    updatedCohorts = cohorts;
    if (!TryGetLiveCohort(cohorts, cohort, out var live))
      return false;
    if (!ShouldMigrate(state, cohorts, live, taxPush, out var overflow))
      return false;
    if (!TryPickTarget(state, cohorts, live, overflow, out var target, out var move))
      return false;

    updatedCohorts = ApplyMove(state, cohorts, live, target.Id, move, ref migrated);
    return true;
  }

  private static bool TryGetLiveCohort(
    Dictionary<CohortId, HouseholdCohort> cohorts,
    HouseholdCohort cohort,
    out HouseholdCohort live)
  {
    live = cohort;
    if (cohort.Profile.MigrationPreference < 0.5m || cohort.HouseholdCount <= 0)
      return false;
    return cohorts.TryGetValue(cohort.Id, out live!) && live.HouseholdCount > 0;
  }

  private static bool ShouldMigrate(
    BoundedPeriodState state,
    Dictionary<CohortId, HouseholdCohort> cohorts,
    HouseholdCohort live,
    bool taxPush,
    out bool overflow)
  {
    overflow = false;
    if (!state.Regions.TryGetValue(live.RegionId, out var home))
      return false;

    var tempState = state with { Cohorts = cohorts };
    overflow = RegionCapacity.RemainingLiving(tempState, home) < 0;
    var taxMotivated = taxPush &&
                       live.Profile.MigrationPreference >=
                       state.Specification.Migration.MinimumMigrationPreference;
    return overflow || taxMotivated;
  }

  private static bool TryPickTarget(
    BoundedPeriodState state,
    Dictionary<CohortId, HouseholdCohort> cohorts,
    HouseholdCohort live,
    bool overflow,
    out Region region,
    out int move)
  {
    region = null!;
    move = 0;
    var tempState = state with { Cohorts = cohorts };
    var candidates = state.Regions.Values
      .Where(r => !r.Id.Equals(live.RegionId))
      .Select(r => (Region: r, Slack: RegionCapacity.RemainingLiving(tempState, r)))
      .Where(x => x.Slack > 0)
      .OrderByDescending(x => x.Slack)
      .ToList();
    if (candidates.Count == 0)
      return false;

    region = candidates[0].Region;
    var slack = (int)candidates[0].Slack;
    move = overflow
      ? Math.Min(live.HouseholdCount, slack)
      : Math.Min(Math.Max(1, live.HouseholdCount / 2), slack);
    return move > 0;
  }

  private static Dictionary<CohortId, HouseholdCohort> ApplyMove(
    BoundedPeriodState state,
    Dictionary<CohortId, HouseholdCohort> cohorts,
    HouseholdCohort live,
    RegionId targetId,
    int move,
    ref int migrated)
  {
    var updated = new Dictionary<CohortId, HouseholdCohort>(cohorts);
    if (move >= live.HouseholdCount)
    {
      updated[live.Id] = live with { RegionId = targetId };
      migrated += live.HouseholdCount;
      return updated;
    }

    updated[live.Id] = live with { HouseholdCount = live.HouseholdCount - move };
    var splitId = DeterministicIds.CohortSplitIdFor(state, live.Id, targetId, move);
    updated[splitId] = live with { Id = splitId, RegionId = targetId, HouseholdCount = move };
    migrated += move;
    return updated;
  }
}