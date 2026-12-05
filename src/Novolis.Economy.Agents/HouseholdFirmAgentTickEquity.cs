using Novolis.Economy;
using Novolis.Economy.Population;

namespace Novolis.Economy.Agents;

internal static class HouseholdFirmAgentTickEquity
{
  public static bool TryBuy(
    HouseholdFirmAgent agent,
    AgentContext context,
    CohortState cohort,
    decimal floor,
    decimal surplus)
  {
    var policy = agent.Policy;
    var price = policy.PurchasePrice ?? Money.From(Math.Min(20m, Math.Floor(surplus * 0.2m)));
    if (policy.PreferredIssuer is not { } issuer)
      return false;

    if (!CanPurchase(context, cohort, floor, price, issuer, policy.PurchaseFraction))
      return false;

    context.Enqueue(new PurchaseOwnership(issuer, agent.FirmId, policy.PurchaseFraction, price));
    agent.SetLastDecision($"invest {price.Amount:0.##}");
    return true;
  }

  private static bool CanPurchase(
    AgentContext context,
    CohortState cohort,
    decimal floor,
    Money price,
    FirmId issuer,
    decimal purchaseFraction) =>
    price.Amount > 0m
    && purchaseFraction > 0m
    && cohort.BudgetRemaining.Amount - price.Amount > floor
    && context.World.CanIssueShares(issuer);
}