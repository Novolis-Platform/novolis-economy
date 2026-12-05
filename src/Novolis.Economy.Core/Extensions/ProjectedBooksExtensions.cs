using Novolis.Economy.Core.Finance;
using Novolis.Economy.Core.Holdings;

namespace Novolis.Economy.Core.Extensions;

/// <summary>
/// Project accounting-shaped reports from Core stocks and flows.
/// Pure reads — does not mutate state or post to ops FirmLedgers.
/// </summary>
public static class ProjectedBooksExtensions
{
    /// <summary>Value holdings at posted prices; unpriced quantity reported separately.</summary>
    public static (Money Valued, decimal UnpricedQuantity) HoldingsValuation(
        this EconomyState state,
        LegalEntityId owner)
    {
        decimal valued = 0m;
        decimal unpriced = 0m;
        var context = new ValuationContext(
            state.MonetaryAssetId,
            state.Period,
            ValuationMethod.PostedPrice);
        foreach (var position in PositionLedger.Snapshot(state).Values
                     .Where(x => x.Owner.Equals(EconomicIdentity.For(owner)))
                     .Where(x => !x.Asset.Equals(state.MonetaryAssetId)))
        {
            if (Valuation.TryValue(state, position, context, out var value))
                valued += value.Amount;
            else
                unpriced += position.Quantity;
        }

        return (Money.From(valued), unpriced);
    }

    /// <summary>Projected BS for one entity.</summary>
    public static ProjectedBalanceSheet ProjectedBooks(this EconomyState state, LegalEntityId id) =>
        ProjectedBooksExtensionsWork.Build(state, id);

    /// <summary>Projected BS for every entity.</summary>
    public static IReadOnlyList<ProjectedBalanceSheet> ProjectedEntityBooks(this EconomyState state) =>
        state.Entities.Keys
            .OrderBy(id => state.Entities[id].Kind.ToString())
            .ThenBy(id => id.Value)
            .Select(state.ProjectedBooks)
            .ToList();

    /// <summary>Last-period flow appropriation (not firm GAAP revenue).</summary>
    public static ProjectedPeriodIncome ProjectedPeriodIncome(this EconomyState state)
    {
        var f = state.Flows;
        return new ProjectedPeriodIncome(
            f.MoneyCreated,
            f.MoneyDestroyed,
            f.NetMoneyCreated,
            f.WagesAccrued,
            f.TaxCollected,
            f.TransfersPaid,
            f.ObligationsPaid,
            f.ProductionOutputValue,
            f.ProductionQuantities);
    }

    /// <summary>Sectoral matrix by <see cref="LegalEntityKind"/>.</summary>
    public static IReadOnlyList<SectoralBooksRow> SectoralBooks(this EconomyState state)
    {
        var books = state.ProjectedEntityBooks();
        return books
            .GroupBy(b => b.Kind)
            .OrderBy(g => g.Key.ToString())
            .Select(g => new SectoralBooksRow(
                Kind: g.Key,
                EntityCount: g.Count(),
                Cash: Money.From(g.Sum(x => x.Cash.Amount)),
                DepositsHeld: Money.From(g.Sum(x => x.DepositsHeld.Amount)),
                DepositLiabilities: Money.From(g.Sum(x => x.DepositLiabilities.Amount)),
                LoansReceivable: Money.From(g.Sum(x => x.LoansReceivable.Amount)),
                LoansPayable: Money.From(g.Sum(x => x.LoansPayable.Amount)),
                ObligationsReceivable: Money.From(g.Sum(x => x.ObligationsReceivable.Amount)),
                ObligationsPayable: Money.From(g.Sum(x => x.ObligationsPayable.Amount)),
                HoldingsValued: Money.From(g.Sum(x => x.HoldingsValued.Amount)),
                HoldingsUnpricedQuantity: g.Sum(x => x.HoldingsUnpricedQuantity),
                NetWorth: Money.From(g.Sum(x => x.NetWorth.Amount))))
            .ToList();
    }

    /// <summary>Full projected accounts for dashboards / Sins.</summary>
    public static ProjectedAccountsSnapshot ProjectedAccounts(this EconomyState state)
    {
        var entities = state.ProjectedEntityBooks();
        return new ProjectedAccountsSnapshot(
            Sectors: state.SectoralBooks(),
            Entities: entities,
            LastPeriod: state.ProjectedPeriodIncome(),
            AggregateNetWorth: Money.From(entities.Sum(e => e.NetWorth.Amount)),
            AggregateHoldingsUnpricedQuantity: entities.Sum(e => e.HoldingsUnpricedQuantity));
    }
}
