using Novolis.Economy.Core.Transactions;

namespace Novolis.Economy.Core.Finance;

internal static class CreditEngineDrawFacilityWork
{
    public static EconomyState Execute(
        EconomyState state,
        CreditFacilityId facilityId,
        Money amount,
        decimal interestRatePerPeriod,
        int termPeriods)
    {
        if (amount.Amount <= 0m)
            return state;
        if (!state.CreditFacilities.TryGetValue(facilityId, out var facility))
            throw new InvalidOperationException($"Unknown facility {facilityId}.");
        if (amount.Amount > facility.Available.Amount + 1e-12m)
            throw new InvalidOperationException("Draw exceeds available facility.");

        state = CreditEngineDrawFacilityWork.ApplyFacilityDraw(state, facilityId, facility, amount);
        state = CreditEngineDrawFacilityWork.UpsertLoan(
            state,
            facility,
            amount,
            interestRatePerPeriod,
            termPeriods);

        var provider = state.Entities[facility.Provider];
        return provider.Kind == LegalEntityKind.Bank
            ? CreditEngineDrawFacilityWork.FundBankDraw(state, facility, amount)
            : CreditEngineDrawFacilityWork.FundNonBankDraw(state, facility, amount);
    }

    private static EconomyState ApplyFacilityDraw(
        EconomyState state,
        CreditFacilityId facilityId,
        CreditFacility facility,
        Money amount)
    {
        var facilities = new Dictionary<CreditFacilityId, CreditFacility>(state.CreditFacilities)
        {
            [facilityId] = facility with { Drawn = facility.Drawn + amount }
        };
        return state with { CreditFacilities = facilities };
    }

    private static EconomyState UpsertLoan(
        EconomyState state,
        CreditFacility facility,
        Money amount,
        decimal interestRatePerPeriod,
        int termPeriods)
    {
        var loanId = DeterministicIds.LoanIdFor(
            state,
            facility.Provider,
            facility.Borrower);
        var loans = new Dictionary<LoanId, Loan>(state.Loans)
        {
            [loanId] = new Loan(
                loanId,
                facility.Provider,
                facility.Borrower,
                amount,
                interestRatePerPeriod,
                termPeriods,
                LoanStatus.Performing)
        };
        state = state with { Loans = loans };
        return EconomicTransactionEngine.Apply(
            state,
            EconomicTransaction.Create(
                state,
                [new CreateClaim(ClaimLedger.FromLoan(state, loans[loanId]))],
                "loan-origination"));
    }

    private static EconomyState FundBankDraw(
        EconomyState state,
        CreditFacility facility,
        Money amount)
    {
        state = DepositLedger.Credit(state, facility.Borrower, facility.Provider, amount);
        return state.WithFlows(state.Flows.RecordMoneyCreated(amount));
    }

    private static EconomyState FundNonBankDraw(
        EconomyState state,
        CreditFacility facility,
        Money amount)
    {
        state = CashLedger.Transfer(state, facility.Provider, facility.Borrower, amount);
        return state.WithFlows(state.Flows.RecordCashMoved(amount));
    }
}