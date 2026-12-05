using Novolis.Economy.Core.Finance;

namespace Novolis.Economy.Core.Extensions;

internal static class ProjectedBooksExtensionsWork
{
    public static ProjectedBalanceSheet Build(EconomyState state, LegalEntityId id)
    {
        if (!state.Entities.TryGetValue(id, out var entity))
            throw new InvalidOperationException($"Unknown entity {id}.");

        var parts = ProjectedBooksExtensionsWorkTotals.Gather(state, entity);
        var assets = Money.From(
            parts.Cash.Amount + parts.DepositsHeld.Amount + parts.LoansReceivable.Amount +
            parts.ObligationsReceivable.Amount + parts.HoldingsValued.Amount);
        var liabilities = Money.From(
            parts.DepositLiabilities.Amount + parts.LoansPayable.Amount + parts.ObligationsPayable.Amount);
        var net = Money.From(assets.Amount - liabilities.Amount);

        return new ProjectedBalanceSheet(
            Id: id,
            Kind: entity.Kind,
            Cash: parts.Cash,
            DepositsHeld: parts.DepositsHeld,
            LoansReceivable: parts.LoansReceivable,
            ObligationsReceivable: parts.ObligationsReceivable,
            HoldingsValued: parts.HoldingsValued,
            HoldingsUnpricedQuantity: parts.HoldingsUnpricedQuantity,
            DepositLiabilities: parts.DepositLiabilities,
            LoansPayable: parts.LoansPayable,
            ObligationsPayable: parts.ObligationsPayable,
            UndrawnCommittedCredit: parts.UndrawnCommitted,
            TotalAssets: assets,
            TotalLiabilities: liabilities,
            NetWorth: net);
    }

    internal static Money LoansReceivable(EconomyState state, LegalEntityId id) =>
        Money.From(
            ClaimLedger.LoanView(state)
                .Where(l => l.Lender.Equals(id) && l.Status is LoanStatus.Performing or LoanStatus.Delinquent)
                .Sum(l => l.PrincipalOutstanding.Amount));

    internal static Money LoansPayable(EconomyState state, LegalEntityId id) =>
        Money.From(
            ClaimLedger.LoanView(state)
                .Where(l => l.Borrower.Equals(id) && l.Status is LoanStatus.Performing or LoanStatus.Delinquent)
                .Sum(l => l.PrincipalOutstanding.Amount));

    internal static Money ObligationsReceivable(EconomyState state, LegalEntityId id) =>
        Money.From(
            state.Obligations
                .Where(o => o.Creditor.Equals(id) && o.Status is ObligationStatus.Pending or ObligationStatus.Delinquent)
                .Sum(o => o.Amount.Amount));

    internal static Money ObligationsPayable(EconomyState state, LegalEntityId id) =>
        Money.From(
            state.Obligations
                .Where(o => o.Debtor.Equals(id) && o.Status is ObligationStatus.Pending or ObligationStatus.Delinquent)
                .Sum(o => o.Amount.Amount));

    internal static Money DepositLiabilities(EconomyState state, LegalEntity entity) =>
        entity.Kind == LegalEntityKind.Bank
            ? Money.From(state.Deposits.Where(d => d.Bank.Equals(entity.Id)).Sum(d => d.Balance.Amount))
            : Money.Zero;

    internal static Money UndrawnCommitted(EconomyState state, LegalEntityId id) =>
        Money.From(
            state.CreditFacilities.Values
                .Where(f => f.Borrower.Equals(id) && f.IsCommitted)
                .Sum(f => f.Available.Amount));
}