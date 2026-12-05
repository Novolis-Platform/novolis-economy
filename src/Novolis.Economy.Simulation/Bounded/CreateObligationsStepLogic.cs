using Novolis.Economy.Core;
using Novolis.Economy.Core.Finance;
using CoreLegalEntityKind = Novolis.Economy.Core.LegalEntityKind;

namespace Novolis.Economy.Simulation.Bounded;

internal static class CreateObligationsStepLogic
{
  public static BoundedPeriodState ApplyAll(BoundedPeriodState current)
  {
    var due = current.Period;
    var state = ApplyWageObligations(current, due);
    state = CreateObligationsStepLoans.Apply(state, due);
    state = ApplyInsurancePremiums(state, due);
    state = CreateObligationsStepTax.Apply(state, due);
    state = ApplyInsuranceClaims(state, due);
    return state with { PendingLosses = Array.Empty<LossEvent>() };
  }

  private static BoundedPeriodState ApplyWageObligations(BoundedPeriodState state, int due)
  {
    foreach (var (activityId, runs) in state.Scratch.ActualRuns)
    {
      if (runs <= 0m || !state.Activities.TryGetValue(activityId, out var activity))
        continue;
      var hours = runs * activity.Recipe.LaborHoursPerRun;
      if (hours <= 0m)
        continue;
      var wage = Money.From(hours * state.Policy.WagePerLaborHour.Amount);
      var creditor = FindHouseholdCreditor(state, activity.RegionId);
      if (creditor is null)
        continue;
      state = state.WithEconomy(ObligationEngine.Create(
        state, activity.Operator, creditor.Value, wage, due, ObligationKind.Wage));
      state = state.WithFlows(state.Flows.RecordWages(wage));
    }

    return state;
  }

  private static BoundedPeriodState ApplyInsurancePremiums(BoundedPeriodState state, int due)
  {
    foreach (var cover in state.Insurance)
    {
      if (cover.PremiumPerPeriod.Amount <= 0m)
        continue;
      state = state.WithEconomy(ObligationEngine.Create(
        state,
        cover.Insured,
        cover.Insurer,
        cover.PremiumPerPeriod,
        due,
        ObligationKind.InsurancePremium));
    }

    return state;
  }

  private static BoundedPeriodState ApplyInsuranceClaims(BoundedPeriodState state, int due)
  {
    foreach (var loss in state.PendingLosses)
    {
      var covers = state.Insurance
        .Where(c => c.Insured.Equals(loss.Insured) && c.Risk == loss.Risk)
        .ToList();
      foreach (var cover in covers)
      {
        var covered = Money.From(
          Math.Max(0m, (loss.GrossLoss.Amount - cover.Deductible.Amount) * cover.CoveredFraction));
        if (covered.Amount <= 0m)
          continue;
        state = state.WithEconomy(ObligationEngine.Create(
          state, cover.Insurer, cover.Insured, covered, due, ObligationKind.InsuranceClaim));
      }
    }

    return state;
  }

  private static LegalEntityId? FindHouseholdCreditor(EconomyState state, RegionId regionId)
  {
    var cohort = state.Cohorts.Values.FirstOrDefault(c =>
      c.RegionId.Equals(regionId) && c.HouseholdEntityId is not null);
    return cohort?.HouseholdEntityId;
  }
}