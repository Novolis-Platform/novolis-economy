using Novolis.Economy.Core;
using Novolis.Economy.Core.Finance;
using Novolis.Economy.Core.Holdings;

namespace Novolis.Economy.Simulation.Bounded;

internal static class MarkDelinquencyStepLogic
{
  public static BoundedPeriodState Apply(BoundedPeriodState current)
  {
    var obligations = MarkDefaultedObligations(current);
    var loans = BuildLoanStatusMap(current, obligations);
    loans = MarkRepaidLoans(loans, obligations);
    return SyncClaimsAndLoans(current with { Obligations = obligations, Loans = loans });
  }

  private static List<PaymentObligation> MarkDefaultedObligations(BoundedPeriodState current)
  {
    var obligations = current.Obligations.ToList();
    for (var i = 0; i < obligations.Count; i++)
    {
      var o = obligations[i];
      if (o.Status != ObligationStatus.Delinquent)
        continue;
      if (current.Period - o.DuePeriod >=
          current.Specification.Credit.DelinquencyPeriodsBeforeDefault)
        obligations[i] = o with { Status = ObligationStatus.Defaulted };
    }

    return obligations;
  }

  private static Dictionary<LoanId, Loan> BuildLoanStatusMap(
    BoundedPeriodState current,
    IReadOnlyList<PaymentObligation> obligations)
  {
    var loans = ClaimLedger.LoanView(current).ToDictionary(loan => loan.Id);
    foreach (var loan in loans.Values.ToList())
    {
      if (loan.Status is not (LoanStatus.Performing or LoanStatus.Delinquent))
        continue;
      if (!HasDelinquentLoanObligation(obligations, loan))
        continue;

      loans[loan.Id] = loan with
      {
        Status = obligations.Any(o =>
          o.Debtor.Equals(loan.Borrower) && o.Status == ObligationStatus.Defaulted)
          ? LoanStatus.Defaulted
          : LoanStatus.Delinquent
      };
    }

    return loans;
  }

  private static bool HasDelinquentLoanObligation(IReadOnlyList<PaymentObligation> obligations, Loan loan) =>
    obligations.Any(o =>
      o.Debtor.Equals(loan.Borrower)
      && o.Creditor.Equals(loan.Lender)
      && o.Status is ObligationStatus.Delinquent or ObligationStatus.Defaulted
      && o.Kind is ObligationKind.Interest or ObligationKind.Principal);

  private static Dictionary<LoanId, Loan> MarkRepaidLoans(
    Dictionary<LoanId, Loan> loans,
    IReadOnlyList<PaymentObligation> obligations)
  {
    foreach (var loan in loans.Values.ToList())
    {
      if (loan.PrincipalOutstanding.Amount > 1e-12m)
        continue;
      var pending = obligations.Any(o =>
        o.Debtor.Equals(loan.Borrower)
        && o.Creditor.Equals(loan.Lender)
        && o.Status == ObligationStatus.Pending
        && o.Kind is ObligationKind.Interest or ObligationKind.Principal);
      if (!pending)
        loans[loan.Id] = loan with { Status = LoanStatus.Repaid };
    }

    return loans;
  }

  private static BoundedPeriodState SyncClaimsAndLoans(BoundedPeriodState next)
  {
    foreach (var loan in next.Loans.Values)
    {
      var claim = ClaimLedger.Snapshot(next).GetValueOrDefault(
        ClaimLedger.ClaimIdFor(loan.Id));
      if (claim is null || claim.Status == loan.Status)
        continue;
      next = next.WithEconomy(ClaimLedger.Upsert(next, claim with { Status = loan.Status }));
    }

    return next.WithEconomy(ClaimLedger.SyncFromLegacyLoans(next));
  }
}