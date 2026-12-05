using Novolis.Economy.Core;
using Novolis.Economy.Core.Finance;
using CoreLegalEntityKind = Novolis.Economy.Core.LegalEntityKind;

namespace Novolis.Economy.Simulation.Bounded;

internal static class CreateObligationsStepTax
{
  public static BoundedPeriodState Apply(BoundedPeriodState state, int due)
  {
    var treasury = state.Entities.Values.FirstOrDefault(e => e.Kind == CoreLegalEntityKind.State);
    if (treasury is null)
      return state;

    var rates = ResolveTaxRates(state);
    foreach (var entity in state.Entities.Values)
      state = TryCreateEntityTax(state, treasury.Id, entity, rates, due);

    return state;
  }

  private static (decimal Household, decimal Firm) ResolveTaxRates(BoundedPeriodState state)
  {
    var fiscal = state.Specification.Fiscal;
    var householdTaxRate = fiscal.HouseholdTaxRate > 0m
      ? fiscal.HouseholdTaxRate
      : state.Policy.HouseholdTaxRate;
    var firmTaxRate = fiscal.FirmTaxRate > 0m
      ? fiscal.FirmTaxRate
      : state.Policy.FirmTaxRate;
    return (householdTaxRate, firmTaxRate);
  }

  private static BoundedPeriodState TryCreateEntityTax(
    BoundedPeriodState state,
    LegalEntityId treasuryId,
    Core.LegalEntity entity,
    (decimal Household, decimal Firm) rates,
    int due)
  {
    var rate = TaxRateFor(entity.Kind, rates.Household, rates.Firm);
    var entityCash = CashLedger.Balance(state, entity.Id);
    if (rate <= 0m || entityCash.Amount <= 0m)
      return state;

    var tax = Money.From(entityCash.Amount * rate);
    state = state.WithEconomy(ObligationEngine.Create(
      state, entity.Id, treasuryId, tax, due, ObligationKind.Tax));
    return state.WithFlows(state.Flows.RecordTax(tax));
  }

  private static decimal TaxRateFor(
    CoreLegalEntityKind kind,
    decimal householdTaxRate,
    decimal firmTaxRate) =>
    kind switch
    {
      CoreLegalEntityKind.Household => householdTaxRate,
      CoreLegalEntityKind.Firm => firmTaxRate,
      _ => 0m,
    };
}