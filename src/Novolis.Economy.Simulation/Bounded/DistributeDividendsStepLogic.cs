using Novolis.Economy.Core;
using Novolis.Economy.Core.Finance;
using Novolis.Economy.Core.Holdings;
using CoreLegalEntityKind = Novolis.Economy.Core.LegalEntityKind;

namespace Novolis.Economy.Simulation.Bounded;

internal static class DistributeDividendsStepLogic
{
  public static BoundedPeriodState Apply(BoundedPeriodState current)
  {
    var state = current;
    var retention = state.Specification.Dividends.RetainedCashFloor;

    foreach (var firm in state.Entities.Values.Where(e => e.Kind == CoreLegalEntityKind.Firm))
      state = ApplyFirmDividends(state, firm, retention);

    return state.WithEconomy(ObligationEngine.SettleDue(state));
  }

  private static BoundedPeriodState ApplyFirmDividends(
    BoundedPeriodState state,
    Core.LegalEntity firm,
    decimal retention)
  {
    var distributable = CashLedger.Balance(state, firm.Id).Amount - retention;
    if (distributable <= 0m)
      return state;

    var holdings = state.ShareHoldings.Where(h => h.Issuer.Equals(firm.Id) && h.Units > 0m).ToList();
    var totalUnits = holdings.Sum(h => h.Units);
    if (totalUnits <= 0m)
      return state;

    foreach (var holding in holdings)
      state = TryCreateDividendObligation(state, firm.Id, holding, distributable, totalUnits);

    return state;
  }

  private static BoundedPeriodState TryCreateDividendObligation(
    BoundedPeriodState state,
    LegalEntityId firmId,
    ShareHolding holding,
    decimal distributable,
    decimal totalUnits)
  {
    var share = Money.From(distributable * (holding.Units / totalUnits));
    if (share.Amount <= 0m)
      return state;

    return state.WithEconomy(ObligationEngine.Create(
      state, firmId, holding.Owner, share, state.Period, ObligationKind.Dividend));
  }
}