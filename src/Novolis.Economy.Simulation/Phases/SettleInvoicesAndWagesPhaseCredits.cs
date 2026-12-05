using Novolis.Economy;
using Novolis.Economy.Population;

namespace Novolis.Economy.Simulation.Phases;

internal static class SettleInvoicesAndWagesPhaseCredits
{
  public static void DistributeWageCreditsForFirm(EconomyWorld world, FirmId firmId, decimal amount)
  {
    if (amount <= 0m || world.Cohorts.Count == 0)
      return;

    var facilities = world.Facilities.Values.Where(f => f.FirmId.Equals(firmId)).ToList();
    var areaWeights = facilities
      .Where(f => f.Area is not null)
      .GroupBy(f => f.Area!.Value)
      .Select(g => (Area: g.Key, Weight: Math.Max(1m, g.Sum(f => f.ManufacturingCapacity.Value))))
      .ToList();

    if (areaWeights.Count == 0)
    {
      DistributeWageCreditsToCohorts(world, amount);
      return;
    }

    var totalWeight = areaWeights.Sum(a => a.Weight);
    var allocated = 0m;
    for (var i = 0; i < areaWeights.Count; i++)
    {
      var (area, weight) = areaWeights[i];
      decimal share;
      if (i == areaWeights.Count - 1)
        share = amount - allocated;
      else
      {
        share = Math.Round(amount * weight / totalWeight, 4, MidpointRounding.AwayFromZero);
        allocated += share;
      }

      if (share > 0m)
        DistributeWageCreditsToCohortsInArea(world, area, share);
    }
  }

  internal static void DistributeWageCreditsToCohortsInArea(
    EconomyWorld world,
    GeographicAreaId area,
    decimal amount)
  {
    var local = world.Cohorts.Where(c => c.Definition.Area.Equals(area)).ToList();
    if (local.Count == 0)
    {
      DistributeWageCreditsToCohorts(world, amount);
      return;
    }

    CreditCohortsPopulationWeighted(local, amount);
  }

  internal static void DistributeWageCreditsToCohorts(EconomyWorld world, decimal amount)
  {
    if (amount <= 0m || world.Cohorts.Count == 0)
      return;

    CreditCohortsPopulationWeighted(world.Cohorts, amount);
  }

  private static void CreditCohortsPopulationWeighted(IReadOnlyList<CohortState> cohorts, decimal amount)
  {
    var popTotal = cohorts.Sum(c => Math.Max(1, c.Definition.Population.Value));
    if (popTotal <= 0 || amount <= 0m)
      return;

    var allocated = 0m;
    var ordered = cohorts
      .OrderByDescending(c => c.Definition.Population.Value)
      .ThenBy(c => c.Definition.Id.Value)
      .ToList();

    for (var i = 0; i < ordered.Count; i++)
    {
      var c = ordered[i];
      decimal share;
      if (i == ordered.Count - 1)
        share = amount - allocated;
      else
      {
        share = Math.Round(
          amount * c.Definition.Population.Value / popTotal,
          4,
          MidpointRounding.AwayFromZero);
        allocated += share;
      }

      if (share > 0m)
        c.BudgetRemaining = Money.From(c.BudgetRemaining.Amount + share);
    }
  }
}