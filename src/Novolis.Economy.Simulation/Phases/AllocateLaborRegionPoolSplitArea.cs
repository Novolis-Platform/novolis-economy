using Novolis.Economy;
using Novolis.Economy.Population;

namespace Novolis.Economy.Simulation.Phases;

internal static class AllocateLaborRegionPoolSplitArea
{
  public static Dictionary<FirmId, decimal> DrainAll(
    Dictionary<GeographicAreaId, decimal> remaining,
    Dictionary<GeographicAreaId, List<(FirmId Firm, decimal Hours)>> demandByArea)
  {
    var firmAvailable = new Dictionary<FirmId, decimal>();
    foreach (var area in demandByArea.Keys.OrderBy(a => a.Value))
      Drain(remaining, demandByArea, firmAvailable, area);
    return firmAvailable;
  }

  public static void Drain(
    Dictionary<GeographicAreaId, decimal> remaining,
    Dictionary<GeographicAreaId, List<(FirmId Firm, decimal Hours)>> demandByArea,
    Dictionary<FirmId, decimal> firmAvailable,
    GeographicAreaId area)
  {
    var poolLeft = remaining.GetValueOrDefault(area);
    foreach (var (firm, hours) in demandByArea[area].OrderBy(x => x.Firm.Value))
      AllocateLaborRegionPoolTake.TryTakeForFirm(ref poolLeft, firm, hours, firmAvailable);
    remaining[area] = poolLeft;
  }
}