using Novolis.Economy;
using Novolis.Economy.Core;
using Novolis.Economy.Core.Finance;
using Novolis.Economy.Core.Holdings;
using Novolis.Economy.Core.Transactions;

namespace Novolis.Economy.Simulation.Bounded;

internal static class TransferOwnershipPaymentsStepPurchase
{
  public static bool TryApply(
    BoundedPeriodState state,
    HouseholdCohort cohort,
    LegalEntityId buyerId,
    PostedPrice price,
    ResourceHolding holding,
    Money cost,
    decimal qty,
    out BoundedPeriodState next)
  {
    next = state;
    try
    {
      var asset = state.AssetFor(price.ResourceId);
      next = EnsurePositions(state, buyerId, holding.Owner);
      next = ApplyTransaction(next, cohort, buyerId, holding, asset, qty, cost);
      next = UpdateProjections(next, cohort, buyerId, holding, price, asset, qty);
      next = next.WithFlows(next.Flows.RecordCashMoved(cost));
      return true;
    }
    catch (InvalidOperationException)
    {
      return false;
    }
  }

  private static BoundedPeriodState EnsurePositions(
    BoundedPeriodState state,
    LegalEntityId buyerId,
    LegalEntityId sellerId)
  {
    var next = state.WithEconomy(CashLedger.EnsurePosition(state, buyerId));
    return next.WithEconomy(CashLedger.EnsurePosition(next, sellerId));
  }

  private static BoundedPeriodState ApplyTransaction(
    BoundedPeriodState state,
    HouseholdCohort cohort,
    LegalEntityId buyerId,
    ResourceHolding holding,
    EconomicAssetId asset,
    decimal qty,
    Money cost) =>
    state.WithEconomy(EconomicTransactionEngine.Apply(
      state,
      EconomicTransaction.Create(
        state,
        [
          new PositionChange(EconomicIdentity.For(holding.Owner), asset, -qty, cohort.RegionId),
          new PositionChange(EconomicIdentity.For(buyerId), asset, qty, cohort.RegionId),
          new PositionChange(
            EconomicIdentity.For(buyerId),
            state.MonetaryAssetId,
            -cost.Amount,
            Region: null),
          new PositionChange(
            EconomicIdentity.For(holding.Owner),
            state.MonetaryAssetId,
            cost.Amount,
            Region: null),
        ],
        "posted-price-purchase")));

  private static BoundedPeriodState UpdateProjections(
    BoundedPeriodState state,
    HouseholdCohort cohort,
    LegalEntityId buyerId,
    ResourceHolding holding,
    PostedPrice price,
    EconomicAssetId asset,
    decimal qty)
  {
    var next = state.WithEconomy(PositionLedger.UpdateLegacyResourceProjection(
      state,
      holding.Owner,
      cohort.RegionId,
      price.ResourceId,
      holding.Quantity - qty));
    return next.WithEconomy(PositionLedger.UpdateLegacyResourceProjection(
      next,
      buyerId,
      cohort.RegionId,
      price.ResourceId,
      PositionLedger.GetQuantity(
        next,
        EconomicIdentity.For(buyerId),
        cohort.RegionId,
        asset)));
  }
}