using Novolis.Economy.Core;
using Novolis.Economy.Core.Finance;
using Novolis.Economy.Core.Holdings;
using Novolis.Economy.Core.Production;
using Novolis.Economy.Core.Transactions;
using CoreLegalEntityKind = Novolis.Economy.Core.LegalEntityKind;

namespace Novolis.Economy.Simulation.Bounded;

internal static class TransferOwnershipPaymentsStepLogic
{
  public static BoundedPeriodState Apply(BoundedPeriodState current)
  {
    var state = current;
    foreach (var cohort in state.Cohorts.Values)
      state = ApplyCohortPurchases(state, cohort);
    return state;
  }

  private static BoundedPeriodState ApplyCohortPurchases(
    BoundedPeriodState state,
    HouseholdCohort cohort)
  {
    if (cohort.HouseholdEntityId is not { } buyerId || !state.Entities.ContainsKey(buyerId))
      return state;

    var budget = ComputePurchaseBudget(state, cohort, buyerId);
    foreach (var price in state.PostedPrices.Values.Where(p => p.RegionId.Equals(cohort.RegionId)))
      state = ApplyPostedPrice(state, cohort, buyerId, price, ref budget);

    return state;
  }

  private static Money ComputePurchaseBudget(
    BoundedPeriodState state,
    HouseholdCohort cohort,
    LegalEntityId buyerId)
  {
    var availableCash = cohort.HouseholdEntityId is { } linkedHousehold &&
                        state.Entities.ContainsKey(linkedHousehold)
      ? CashLedger.Balance(state, linkedHousehold).Amount
      : HouseholdMath.TotalCash(cohort).Amount;
    var budget = Money.From(
      availableCash * Math.Clamp(cohort.Profile.ConsumptionWeight, 0m, 1m));
    return Money.From(Math.Min(budget.Amount, CashLedger.Balance(state, buyerId).Amount));
  }

  private static BoundedPeriodState ApplyPostedPrice(
    BoundedPeriodState state,
    HouseholdCohort cohort,
    LegalEntityId buyerId,
    PostedPrice price,
    ref Money budget)
  {
    if (budget.Amount <= 0m || price.UnitPrice.Amount <= 0m)
      return state;
    if (!state.Resources.TryGetValue(price.ResourceId, out var res) ||
        res.Kind != ResourceKind.ConsumerGood)
      return state;

    var sellers = PositionLedger.ResourceView(state)
      .Where(h => h.RegionId.Equals(cohort.RegionId) &&
                  h.ResourceId.Equals(price.ResourceId) &&
                  h.Quantity > 0m &&
                  !h.Owner.Equals(buyerId) &&
                  state.Entities.TryGetValue(h.Owner, out var e) &&
                  e.Kind == CoreLegalEntityKind.Firm)
      .OrderByDescending(h => h.Quantity)
      .ToList();

    foreach (var holding in sellers)
    {
      if (budget.Amount <= 0m)
        break;
      if (TryApplyPurchase(state, cohort, buyerId, price, holding, ref budget, out var purchased))
        state = purchased;
    }

    return state;
  }

  private static bool TryApplyPurchase(
    BoundedPeriodState state,
    HouseholdCohort cohort,
    LegalEntityId buyerId,
    PostedPrice price,
    ResourceHolding holding,
    ref Money budget,
    out BoundedPeriodState next)
  {
    next = state;
    var maxByCash = budget.Amount / price.UnitPrice.Amount;
    var qty = Math.Min(holding.Quantity, maxByCash);
    if (qty <= 1e-12m)
      return false;

    var cost = Money.From(qty * price.UnitPrice.Amount);
    try
    {
      var asset = state.AssetFor(price.ResourceId);
      next = state.WithEconomy(CashLedger.EnsurePosition(state, buyerId));
      next = next.WithEconomy(CashLedger.EnsurePosition(next, holding.Owner));
      next = next.WithEconomy(EconomicTransactionEngine.Apply(
        next,
        EconomicTransaction.Create(
          next,
          [
            new PositionChange(EconomicIdentity.For(holding.Owner), asset, -qty, cohort.RegionId),
            new PositionChange(EconomicIdentity.For(buyerId), asset, qty, cohort.RegionId),
            new PositionChange(
              EconomicIdentity.For(buyerId),
              next.MonetaryAssetId,
              -cost.Amount,
              Region: null),
            new PositionChange(
              EconomicIdentity.For(holding.Owner),
              next.MonetaryAssetId,
              cost.Amount,
              Region: null),
          ],
          "posted-price-purchase")));
      next = next.WithEconomy(PositionLedger.UpdateLegacyResourceProjection(
        next,
        holding.Owner,
        cohort.RegionId,
        price.ResourceId,
        holding.Quantity - qty));
      next = next.WithEconomy(PositionLedger.UpdateLegacyResourceProjection(
        next,
        buyerId,
        cohort.RegionId,
        price.ResourceId,
        PositionLedger.GetQuantity(
          next,
          EconomicIdentity.For(buyerId),
          cohort.RegionId,
          asset)));
      budget = budget - cost;
      next = next.WithFlows(next.Flows.RecordCashMoved(cost));
      return true;
    }
    catch (InvalidOperationException)
    {
      return false;
    }
  }
}