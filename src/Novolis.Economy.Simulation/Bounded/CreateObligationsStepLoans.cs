using Novolis.Economy.Core;
using Novolis.Economy.Core.Finance;

namespace Novolis.Economy.Simulation.Bounded;

internal static class CreateObligationsStepLoans
{
  public static BoundedPeriodState Apply(BoundedPeriodState state, int due)
  {
    var loans = ClaimLedger.LoanView(state).ToDictionary(loan => loan.Id);
    state = AccrueInterestObligations(state, due, loans);
    state = state with { Loans = loans };
    state = state.WithEconomy(ClaimLedger.SyncFromLegacyLoans(state));
    return CreatePrincipalObligations(state, due, loans);
  }

  private static BoundedPeriodState AccrueInterestObligations(
    BoundedPeriodState state,
    int due,
    Dictionary<LoanId, Loan> loans)
  {
    foreach (var loan in loans.Values.Where(l => l.Status == LoanStatus.Performing))
    {
      var interest = Money.From(loan.PrincipalOutstanding.Amount * loan.InterestRatePerPeriod);
      if (interest.Amount <= 0m)
        continue;
      state = state.WithEconomy(ObligationEngine.Create(
        state, loan.Borrower, loan.Lender, interest, due, ObligationKind.Interest));
      var rem = loan.RemainingPeriods - 1;
      loans[loan.Id] = rem <= 0
        ? loan with { RemainingPeriods = 0 }
        : loan with { RemainingPeriods = rem };
    }

    return state;
  }

  private static BoundedPeriodState CreatePrincipalObligations(
    BoundedPeriodState state,
    int due,
    Dictionary<LoanId, Loan> loans)
  {
    foreach (var loan in loans.Values.Where(l =>
               l.Status == LoanStatus.Performing && l.RemainingPeriods <= 0))
    {
      if (loan.PrincipalOutstanding.Amount <= 0m)
        continue;
      state = state.WithEconomy(ObligationEngine.Create(
        state,
        loan.Borrower,
        loan.Lender,
        loan.PrincipalOutstanding,
        due,
        ObligationKind.Principal));
    }

    return state;
  }
}