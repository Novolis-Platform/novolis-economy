using Novolis.Economy.Core.Finance;

namespace Novolis.Economy.Core.Extensions;

internal static class EconomyStateInsightForEntityWork
{
    public static EntityFinancialInsight Build(EconomyState state, LegalEntityId id)
    {
        if (!state.Entities.TryGetValue(id, out var entity))
            throw new InvalidOperationException($"Unknown entity {id}.");

        var liq = Liquidity.Of(state, id);
        var solvency = Liquidity.SimpleSolvency(state, id);
        var asBorrower = EconomyStateInsightForEntityWork.LoansAsBorrower(state, id);
        var asLender = EconomyStateInsightForEntityWork.LoansAsLender(state, id);
        var receivable = EconomyStateInsightForEntityWork.PendingReceivable(state, id);

        return new EntityFinancialInsight(
            Id: id,
            Kind: entity.Kind,
            Cash: CashLedger.Balance(state, entity.Id),
            Deposits: DepositLedger.TotalFor(state, id),
            LoansAsBorrower: asBorrower,
            LoansAsLender: asLender,
            UndrawnCommittedCredit: liq.UndrawnCommittedCredit,
            PendingObligationsDue: liq.DueNow,
            PendingObligationsReceivable: receivable,
            Liquidity: liq,
            SimpleSolvency: solvency,
            IsIlliquid: liq.Surplus.Amount < 0m,
            IsInsolventHint: solvency.Amount < 0m);
    }

    private static Money LoansAsBorrower(EconomyState state, LegalEntityId id) =>
        Money.From(
            ClaimLedger.LoanView(state)
                .Where(l => l.Borrower.Equals(id) && l.Status is LoanStatus.Performing or LoanStatus.Delinquent)
                .Sum(l => l.PrincipalOutstanding.Amount));

    private static Money LoansAsLender(EconomyState state, LegalEntityId id) =>
        Money.From(
            ClaimLedger.LoanView(state)
                .Where(l => l.Lender.Equals(id) && l.Status is LoanStatus.Performing or LoanStatus.Delinquent)
                .Sum(l => l.PrincipalOutstanding.Amount));

    private static Money PendingReceivable(EconomyState state, LegalEntityId id) =>
        Money.From(
            state.Obligations
                .Where(o => o.Creditor.Equals(id) && o.Status == ObligationStatus.Pending)
                .Sum(o => o.Amount.Amount));
}