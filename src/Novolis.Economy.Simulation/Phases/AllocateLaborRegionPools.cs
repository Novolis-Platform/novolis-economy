using Novolis.Economy;
using Novolis.Economy.Population;

namespace Novolis.Economy.Simulation.Phases;

internal static class AllocateLaborRegionPools
{
  public static void Apply(EconomyWorld world)
  {
    var remaining = BuildCohortPools(world);
    var demandByArea = BuildManufacturingDemandByArea(world);
    var firmAvailable = AllocateLaborRegionPoolSplit.AllocatePoolToFirms(remaining, demandByArea);
    AllocateLaborRegionFirmHours.Apply(world, firmAvailable);
  }

  private static Dictionary<GeographicAreaId, decimal> BuildCohortPools(EconomyWorld world)
  {
    var pools = new Dictionary<GeographicAreaId, decimal>();
    foreach (var cohort in world.Cohorts)
    {
      var area = cohort.Definition.Area;
      if (!world.Regions.ContainsKey(area))
        continue;

      var hours = HouseholdMath.LaborHoursPerTick(
        cohort.Definition.Population,
        cohort.Definition.Productivity);
      pools[area] = pools.GetValueOrDefault(area) + hours;
    }

    return pools;
  }

  private static Dictionary<GeographicAreaId, List<(FirmId Firm, decimal Hours)>> BuildManufacturingDemandByArea(
    EconomyWorld world)
  {
    var demandByArea = new Dictionary<GeographicAreaId, List<(FirmId Firm, decimal Hours)>>();
    foreach (var plan in world.ProductionPlans.OrderBy(p => p.Key.Firm.Value).ThenBy(p => p.Key.Facility.Value))
    {
      if (!world.Facilities.TryGetValue(plan.Key.Facility, out var facility)
          || facility.Area is not { } area
          || !world.Regions.ContainsKey(area))
        continue;

      var hours = plan.Value.Value * world.Policy.LaborHoursPerOutputUnit;
      if (hours <= 0m)
        continue;

      if (!demandByArea.TryGetValue(area, out var list))
      {
        list = [];
        demandByArea[area] = list;
      }

      var idx = list.FindIndex(x => x.Firm.Equals(plan.Key.Firm));
      if (idx < 0)
        list.Add((plan.Key.Firm, hours));
      else
        list[idx] = (plan.Key.Firm, list[idx].Hours + hours);
    }

    return demandByArea;
  }

}