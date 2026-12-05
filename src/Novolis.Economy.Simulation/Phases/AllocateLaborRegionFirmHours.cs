using Novolis.Economy;
using Novolis.Economy.Population;

namespace Novolis.Economy.Simulation.Phases;

internal static class AllocateLaborRegionFirmHours
{
  public static void Apply(EconomyWorld world, Dictionary<FirmId, decimal> firmAvailable)
  {
    foreach (var firmId in world.Firms.Keys.OrderBy(f => f.Value))
      ApplyOneFirm(world, firmAvailable, firmId);
  }

  private static void ApplyOneFirm(
    EconomyWorld world,
    Dictionary<FirmId, decimal> firmAvailable,
    FirmId firmId)
  {
    if (world.IsHousehold(firmId))
    {
      world.AvailableLaborHours[firmId] = 0m;
      return;
    }

    if (firmAvailable.TryGetValue(firmId, out var fromPool))
    {
      world.AvailableLaborHours[firmId] = fromPool;
      return;
    }

    if (HasRegionManufacturing(world, firmId))
      world.AvailableLaborHours[firmId] = 0m;
  }

  private static bool HasRegionManufacturing(EconomyWorld world, FirmId firmId)
  {
    foreach (var facility in world.Facilities.Values)
    {
      if (!facility.FirmId.Equals(firmId))
        continue;
      if (facility.Area is not { } area || !world.Regions.ContainsKey(area))
        continue;
      if (EconomicRegion.ConsumesProductionSlot(facility.Layout))
        return true;
    }

    return false;
  }
}