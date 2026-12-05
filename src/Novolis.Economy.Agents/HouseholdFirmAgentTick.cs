using Novolis.Economy.Population;

namespace Novolis.Economy.Agents;

internal static class HouseholdFirmAgentTick
{
  public static void Run(HouseholdFirmAgent agent, AgentContext context)
  {
    var cohort = context.World.FindCohortByHousehold(agent.FirmId);
    if (cohort is null)
    {
      agent.SetLastDecision("no cohort");
      return;
    }

    if (!TrySpendSurplus(agent, context, cohort))
      agent.SetLastDecision(HouseholdFirmAgentTickIdle.Label(context.World, cohort));
  }

  private static bool TrySpendSurplus(HouseholdFirmAgent agent, AgentContext context, CohortState cohort)
  {
    var world = context.World;
    if (!world.IsAboveComfort(cohort))
      return false;

    var floor = world.ComfortFloor(cohort).Amount;
    var surplus = cohort.BudgetRemaining.Amount - floor;
    if (surplus <= 0m)
      return false;

    if (HouseholdFirmAgentTickLoan.TryLend(agent, context, cohort, floor, surplus))
      return true;

    return HouseholdFirmAgentTickEquity.TryBuy(agent, context, cohort, floor, surplus);
  }
}