using Novolis.Economy.Core.Finance;

namespace Novolis.Economy.Core.Extensions;

internal static class ProjectedBooksExtensionsWorkTotals
{
    public static ProjectedBooksComponents Gather(EconomyState state, LegalEntity entity)
    {
        var cash = CashLedger.Balance(state, entity.Id);
        var depositsHeld = DepositLedger.TotalFor(state, entity.Id);
        var (holdingsValued, unpriced) = state.HoldingsValuation(entity.Id);

        return new ProjectedBooksComponents(
            Cash: cash,
            DepositsHeld: depositsHeld,
            LoansReceivable: ProjectedBooksExtensionsWork.LoansReceivable(state, entity.Id),
            LoansPayable: ProjectedBooksExtensionsWork.LoansPayable(state, entity.Id),
            ObligationsReceivable: ProjectedBooksExtensionsWork.ObligationsReceivable(state, entity.Id),
            ObligationsPayable: ProjectedBooksExtensionsWork.ObligationsPayable(state, entity.Id),
            HoldingsValued: holdingsValued,
            HoldingsUnpricedQuantity: unpriced,
            DepositLiabilities: ProjectedBooksExtensionsWork.DepositLiabilities(state, entity),
            UndrawnCommitted: ProjectedBooksExtensionsWork.UndrawnCommitted(state, entity.Id));
    }
}