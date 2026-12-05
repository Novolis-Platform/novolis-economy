using Novolis.Economy;
using Novolis.Economy.Population;

namespace Novolis.Economy.Simulation.Phases;

internal static class SettleInvoicesAndWagesPhaseShareSplit
{
  public static void CreditCohortsPopulationWeighted(IReadOnlyList<CohortState> cohorts, decimal amount)
  {
    var popTotal = (long)cohorts.Sum(c => Math.Max(1, c.Definition.Population.Value));
    if (popTotal <= 0 || amount <= 0m)
      return;

    var allocated = 0m;
    var ordered = cohorts
      .OrderByDescending(c => c.Definition.Population.Value)
      .ThenBy(c => c.Definition.Id.Value)
      .ToList();

    for (var i = 0; i < ordered.Count; i++)
      CreditOne(ordered, i, amount, popTotal, ref allocated);
  }

  private static void CreditOne(
    List<CohortState> ordered,
    int index,
    decimal amount,
    long popTotal,
    ref decimal allocated)
  {
    var c = ordered[index];
    decimal share;
    if (index == ordered.Count - 1)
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

  public static void DistributeByFacilityAreas(EconomyWorld world, FirmId firmId, decimal amount)
  {
    var facilities = world.Facilities.Values.Where(f => f.FirmId.Equals(firmId)).ToList();
    var areaWeights = facilities
      .Where(f => f.Area is not null)
      .GroupBy(f => f.Area!.Value)
      .Select(g => (Area: g.Key, Weight: Math.Max(1m, g.Sum(f => f.ManufacturingCapacity.Value))))
      .ToList();

    if (areaWeights.Count == 0)
    {
      SettleInvoicesAndWagesPhaseCredits.DistributeWageCreditsToCohorts(world, amount);
      return;
    }

    DistributeWeightedAreas(world, areaWeights, amount);
  }

  private static void DistributeWeightedAreas(
    EconomyWorld world,
    List<(GeographicAreaId Area, decimal Weight)> areaWeights,
    decimal amount)
  {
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
        SettleInvoicesAndWagesPhaseCredits.DistributeWageCreditsToCohortsInArea(world, area, share);
    }
  }
}