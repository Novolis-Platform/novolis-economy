using Novolis.Economy.Abstractions;

namespace Novolis.Economy.Finance;

internal static class LoanEngineRepay
{
  public static Money TryRepay<TLedger>(
    Loan loan,
    IDictionary<FirmId, TLedger> ledgers,
    Money amount,
    SimulationHour hour,
    bool lenderIsHousehold,
    Action<FirmId, Money>? creditHouseholdBudget)
    where TLedger : ILoanLedger<SimulationDate>
  {
    if (!TryGetLedgers(loan, ledgers, amount, out var lender, out var borrower))
      return Money.Zero;

    var pay = ComputePayment(borrower.Cash.Amount, loan.PrincipalRemaining.Amount, amount.Amount);
    if (pay <= 0m)
      return Money.Zero;

    var money = Money.From(pay);
    PostRepayment(lenderIsHousehold, lender, borrower, money, hour, creditHouseholdBudget, loan);
    ApplyPrincipalReduction(loan, pay);
    return money;
  }

  private static bool TryGetLedgers<TLedger>(
    Loan loan,
    IDictionary<FirmId, TLedger> ledgers,
    Money amount,
    out TLedger lender,
    out TLedger borrower)
    where TLedger : ILoanLedger<SimulationDate>
  {
    lender = default!;
    borrower = default!;
    if (loan.Status is not LoanStatus.Active and not LoanStatus.Defaulted || amount.Amount <= 0m)
      return false;

    if (!ledgers.TryGetValue(loan.LenderFirmId, out var lenderLedger)
        || !ledgers.TryGetValue(loan.BorrowerFirmId, out var borrowerLedger))
      return false;

    lender = lenderLedger;
    borrower = borrowerLedger;
    return true;
  }

  private static decimal ComputePayment(decimal borrowerCash, decimal principalRemaining, decimal requested) =>
    Math.Min(requested, Math.Min(borrowerCash, principalRemaining));

  private static void PostRepayment<TLedger>(
    bool lenderIsHousehold,
    TLedger lender,
    TLedger borrower,
    Money money,
    SimulationHour hour,
    Action<FirmId, Money>? creditHouseholdBudget,
    Loan loan)
    where TLedger : ILoanLedger<SimulationDate>
  {
    if (lenderIsHousehold)
    {
      lender.PostHouseholdLoanRepayment(borrower, money, hour.Date);
      creditHouseholdBudget?.Invoke(loan.LenderFirmId, money);
      return;
    }

    lender.PostLoanRepayment(borrower, money, hour.Date);
  }

  private static void ApplyPrincipalReduction(Loan loan, decimal pay)
  {
    loan.PrincipalRemaining = Money.From(loan.PrincipalRemaining.Amount - pay);
    if (loan.PrincipalRemaining.Amount <= 0.0000001m)
    {
      loan.PrincipalRemaining = Money.Zero;
      loan.Status = LoanStatus.Closed;
    }
  }
}