using Novolis.Economy.Core.Transactions;

namespace Novolis.Economy.Core.Finance;

internal static class CreditEngineRepayPrincipalWork
{
    public static EconomyState Execute(EconomyState state, LoanId loanId, Money amount)
    {
        if (amount.Amount <= 0m)
            return state;
        var loan = ClaimLedger.LoanView(state).FirstOrDefault(candidate => candidate.Id.Equals(loanId));
        if (loan is null)
            throw new InvalidOperationException($"Unknown loan {loanId}.");
        if (loan.Status is LoanStatus.Repaid or LoanStatus.Defaulted)
            throw new InvalidOperationException($"Loan {loanId} is {loan.Status}.");

        var pay = Money.From(Math.Min(amount.Amount, loan.PrincipalOutstanding.Amount));
        if (pay.Amount <= 0m)
            return state;

        state = CreditEngineRepayPrincipalWork.ApplyPayment(state, loan, pay);
        state = CreditEngineRepayPrincipalWork.UpdateLoanPrincipal(state, loan, loanId, pay);
        return EconomicTransactionEngine.Apply(
            state,
            EconomicTransaction.Create(
                state,
                [
                    new SettleClaim(
                        ClaimLedger.ClaimIdFor(loanId),
                        new AssetAmount(state.MonetaryAssetId, pay.Amount))
                ],
                "loan-principal-settlement"));
    }

    private static EconomyState ApplyPayment(EconomyState state, Loan loan, Money pay)
    {
        var lender = state.Entities[loan.Lender];
        if (lender.Kind == LegalEntityKind.Bank)
        {
            state = DepositLedger.Debit(state, loan.Borrower, loan.Lender, pay);
            return state.WithFlows(state.Flows.RecordMoneyDestroyed(pay));
        }

        state = CashLedger.Transfer(state, loan.Borrower, loan.Lender, pay);
        return state.WithFlows(state.Flows.RecordCashMoved(pay));
    }

    private static EconomyState UpdateLoanPrincipal(
        EconomyState state,
        Loan loan,
        LoanId loanId,
        Money pay)
    {
        var remaining = loan.PrincipalOutstanding - pay;
        var loans = new Dictionary<LoanId, Loan>(state.Loans)
        {
            [loanId] = loan with
            {
                PrincipalOutstanding = remaining,
                Status = remaining.Amount <= 1e-12m ? LoanStatus.Repaid : loan.Status
            }
        };
        return state with { Loans = loans };
    }
}