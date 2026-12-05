using Novolis.Economy.Core;
using Novolis.Economy.Core.Production;

namespace Novolis.Economy.Simulation.Bounded;

internal static class ApplyProductionStepLogic
{
  public static BoundedPeriodState Apply(BoundedPeriodState current)
  {
    var state = current;
    foreach (var (activityId, runCount) in current.Scratch.ActualRuns)
    {
      if (runCount <= 0m || !current.Activities.TryGetValue(activityId, out var activity))
        continue;
      state = ApplyActivityRun(state, activity, runCount);
    }

    return state;
  }

  private static BoundedPeriodState ApplyActivityRun(
    BoundedPeriodState state,
    Activity activity,
    decimal runCount)
  {
    state = state.WithEconomy(ProductionCalculator.ApplyRuns(state, activity, runCount));
    state = RecordInputFlows(state, activity, runCount);
    return RecordOutputFlows(state, activity, runCount);
  }

  private static BoundedPeriodState RecordInputFlows(
    BoundedPeriodState state,
    Activity activity,
    decimal runCount)
  {
    foreach (var input in activity.Recipe.Inputs)
    {
      if (input.Quantity <= 0m)
        continue;
      state = state.WithFlows(
        state.Flows.RecordConsumedQuantity(
          state.AssetFor(input.ResourceId),
          input.Quantity * runCount));
    }

    return state;
  }

  private static BoundedPeriodState RecordOutputFlows(
    BoundedPeriodState state,
    Activity activity,
    decimal runCount)
  {
    foreach (var output in activity.Recipe.Outputs)
    {
      if (output.Quantity <= 0m)
        continue;
      state = state.WithFlows(
        state.Flows.RecordProductionQuantity(
          state.AssetFor(output.ResourceId),
          output.Quantity * runCount));
    }

    return state;
  }
}