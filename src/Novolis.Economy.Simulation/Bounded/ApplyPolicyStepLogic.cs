using Novolis.Economy.Core;
using Novolis.Economy.Core.Finance;
using CoreLegalEntityKind = Novolis.Economy.Core.LegalEntityKind;

namespace Novolis.Economy.Simulation.Bounded;

internal static class ApplyPolicyStepLogic
{
  public static BoundedPeriodState Apply(BoundedPeriodState current)
  {
    var state = current with
    {
      Period = checked(current.Period + 1),
      Flows = PeriodFlowLedger.Empty,
      Scratch = BoundedPeriodScratch.Empty,
    };

    if (!NeedsPolicyWork(state))
      return state;

    var stateEntity = state.Entities.Values.FirstOrDefault(e => e.Kind == CoreLegalEntityKind.State);
    if (stateEntity is null)
      return state;

    return ApplyHouseholdTransfers(state, stateEntity.Id);
  }

  private static bool NeedsPolicyWork(BoundedPeriodState state)
  {
    var policy = state.Policy;
    var fiscal = state.Specification.Fiscal;
    var householdTaxRate = fiscal.HouseholdTaxRate > 0m
      ? fiscal.HouseholdTaxRate
      : policy.HouseholdTaxRate;
    var firmTaxRate = fiscal.FirmTaxRate > 0m
      ? fiscal.FirmTaxRate
      : policy.FirmTaxRate;
    return policy.TransferPerHousehold.Amount > 0m ||
           householdTaxRate > 0m ||
           firmTaxRate > 0m;
  }

  private static BoundedPeriodState ApplyHouseholdTransfers(
    BoundedPeriodState state,
    LegalEntityId stateEntityId)
  {
    var policy = state.Policy;
    if (policy.TransferPerHousehold.Amount <= 0m)
      return state;

    foreach (var cohort in state.Cohorts.Values)
    {
      var total = Money.From(policy.TransferPerHousehold.Amount * cohort.HouseholdCount);
      if (total.Amount <= 0m)
        continue;

      if (!TryTransferToCohort(
            state,
            stateEntityId,
            cohort,
            total,
            policy.TransferPerHousehold,
            out state))
        break;
    }

    return state;
  }

  private static bool TryTransferToCohort(
    BoundedPeriodState state,
    LegalEntityId stateEntityId,
    HouseholdCohort cohort,
    Money total,
    Money transferPerHousehold,
    out BoundedPeriodState next)
  {
    if (cohort.HouseholdEntityId is { } hid && state.Entities.ContainsKey(hid))
    {
      if (CashLedger.Balance(state, stateEntityId).Amount + 1e-12m < total.Amount)
      {
        next = state;
        return false;
      }

      next = state.WithEconomy(CashLedger.Transfer(state, stateEntityId, hid, total));
      next = next.WithFlows(next.Flows.RecordTransfer(total));
      return true;
    }

    if (CashLedger.Balance(state, stateEntityId).Amount + 1e-12m < total.Amount)
    {
      next = state;
      return false;
    }

    next = state.WithEconomy(CashLedger.Debit(state, stateEntityId, total));
    var cohorts = new Dictionary<CohortId, HouseholdCohort>(next.Cohorts)
    {
      [cohort.Id] = cohort with
      {
        CashPerHousehold = cohort.CashPerHousehold + policy.TransferPerHousehold,
      },
    };
    next = next with { Cohorts = cohorts };
    next = next.WithFlows(next.Flows.RecordTransfer(total));
    return true;
  }
}