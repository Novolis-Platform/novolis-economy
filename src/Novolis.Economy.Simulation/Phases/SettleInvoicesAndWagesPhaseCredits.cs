using Novolis.Economy;
using Novolis.Economy.Population;

namespace Novolis.Economy.Simulation.Phases;

internal static class SettleInvoicesAndWagesPhaseCredits
{
  public static void DistributeWageCreditsForFirm(EconomyWorld world, FirmId firmId, decimal amount)
  {
    if (amount <= 0m || world.Cohorts.Count == 0)
      return;

    SettleInvoicesAndWagesPhaseShareSplit.DistributeByFacilityAreas(world, firmId, amount);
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

    SettleInvoicesAndWagesPhaseShareSplit.CreditCohortsPopulationWeighted(local, amount);
  }

  internal static void DistributeWageCreditsToCohorts(EconomyWorld world, decimal amount)
  {
    if (amount <= 0m || world.Cohorts.Count == 0)
      return;

    SettleInvoicesAndWagesPhaseShareSplit.CreditCohortsPopulationWeighted(world.Cohorts, amount);
  }
}