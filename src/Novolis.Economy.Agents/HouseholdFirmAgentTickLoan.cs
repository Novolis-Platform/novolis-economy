using Novolis.Economy;
using Novolis.Economy.Finance;
using Novolis.Economy.Population;

namespace Novolis.Economy.Agents;

internal static class HouseholdFirmAgentTickLoan
{
  public static bool TryLend(
    HouseholdFirmAgent agent,
    AgentContext context,
    CohortState cohort,
    decimal floor,
    decimal surplus)
  {
    var policy = agent.Policy;
    var loanPrincipal = policy.LoanPrincipal ?? Money.From(Math.Min(25m, Math.Floor(surplus * 0.25m)));
    if (policy.PreferredBorrower is not { } borrower)
      return false;

    if (!CanOriginate(agent.FirmId, context, cohort, floor, loanPrincipal, borrower, policy.MaxActiveLoans))
      return false;

    context.Enqueue(new OriginateLoan(
      agent.FirmId,
      borrower,
      loanPrincipal,
      policy.AnnualInterestRate,
      policy.TermHours));
    agent.SetLastDecision($"lend {loanPrincipal.Amount:0.##}");
    return true;
  }

  private static bool CanOriginate(
    FirmId lenderId,
    AgentContext context,
    CohortState cohort,
    decimal floor,
    Money loanPrincipal,
    FirmId borrower,
    int maxActiveLoans)
  {
    if (loanPrincipal.Amount <= 0m || cohort.BudgetRemaining.Amount - loanPrincipal.Amount <= floor)
      return false;

    if (context.World.IsCreditFrozen(borrower))
      return false;

    var active = context.World.Loans.Count(l =>
      l.LenderFirmId.Equals(lenderId)
      && l.BorrowerFirmId.Equals(borrower)
      && l.Status == LoanStatus.Active);
    return active < maxActiveLoans;
  }
}