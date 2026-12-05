using Novolis.Economy;
using Novolis.Economy.Population;

namespace Novolis.Economy.Simulation.Phases;

internal static class AllocateLaborRegionPoolTake
{
  public static void TryTakeForFirm(
    ref decimal poolLeft,
    FirmId firm,
    decimal hours,
    Dictionary<FirmId, decimal> firmAvailable)
  {
    var take = Math.Min(hours, poolLeft);
    if (take <= 0m)
      return;

    firmAvailable[firm] = firmAvailable.GetValueOrDefault(firm) + take;
    poolLeft -= take;
  }
}