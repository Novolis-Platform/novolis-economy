using Novolis.Economy.Core.Transactions;

namespace Novolis.Economy.Core.Finance;

/// <summary>Loan / credit / deposit / obligation operations (SPEC §11–§15).</summary>
public static class CreditEngine
{
    /// <summary>
    /// Draw on a facility: increases Drawn and creates/augments a performing loan.
    /// Bank providers create a matching deposit liability (endogenous money).
    /// Non-bank lenders transfer cash.
    /// </summary>
    public static EconomyState DrawFacility(
        EconomyState state,
        CreditFacilityId facilityId,
        Money amount,
        decimal interestRatePerPeriod,
        int termPeriods) =>
        CreditEngineDrawFacilityWork.Execute(
            state,
            facilityId,
            amount,
            interestRatePerPeriod,
            termPeriods);

    /// <summary>Non-facility direct loan: bank creates deposit; lender transfers cash.</summary>
    public static EconomyState OriginateLoan(
        EconomyState state,
        LegalEntityId lenderId,
        LegalEntityId borrowerId,
        Money principal,
        decimal interestRatePerPeriod,
        int termPeriods)
    {
        if (principal.Amount <= 0m)
            return state;
        var lender = state.Entities[lenderId];
        var loanId = DeterministicIds.LoanIdFor(state, lenderId, borrowerId);
        var loans = new Dictionary<LoanId, Loan>(state.Loans)
        {
            [loanId] = new Loan(
                loanId,
                lenderId,
                borrowerId,
                principal,
                interestRatePerPeriod,
                termPeriods,
                LoanStatus.Performing)
        };
        state = state with { Loans = loans };
        state = EconomicTransactionEngine.Apply(
            state,
            EconomicTransaction.Create(
                state,
                [new CreateClaim(ClaimLedger.FromLoan(state, loans[loanId]))],
                "loan-origination"));

        if (lender.Kind == LegalEntityKind.Bank)
        {
            state = DepositLedger.Credit(state, borrowerId, lenderId, principal);
            state = state.WithFlows(state.Flows.RecordMoneyCreated(principal));
        }
        else
        {
            state = CashLedger.Transfer(state, lenderId, borrowerId, principal);
            state = state.WithFlows(state.Flows.RecordCashMoved(principal));
        }

        return state;
    }

    /// <summary>
    /// Repay loan principal. Bank loans destroy matching deposits at the lending bank;
    /// non-bank loans transfer cash borrower → lender.
    /// </summary>
    public static EconomyState RepayPrincipal(EconomyState state, LoanId loanId, Money amount) =>
        CreditEngineRepayPrincipalWork.Execute(state, loanId, amount);
}