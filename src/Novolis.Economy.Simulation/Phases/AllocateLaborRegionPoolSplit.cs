using Novolis.Economy;
using Novolis.Economy.Population;

namespace Novolis.Economy.Simulation.Phases;

internal static class AllocateLaborRegionPoolSplit
{
  public static Dictionary<FirmId, decimal> AllocatePoolToFirms(
    Dictionary<GeographicAreaId, decimal> remaining,
    Dictionary<GeographicAreaId, List<(FirmId Firm, decimal Hours)>> demandByArea)
  {
    return AllocateLaborRegionPoolSplitArea.DrainAll(remaining, demandByArea);
  }
}