using Novolis.Economy.Abstractions;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentTickSpreadFilter
{
  public static List<CarrierSpreadJob> Filter(
    CarrierFirmAgentHost host,
    List<CarrierSpreadJob> allJobs,
    decimal minMargin,
    IAgentRandom rng) =>
    allJobs
      .Where(j => j.Margin >= minMargin)
      .Where(j =>
      {
        var profile = host.ProfileFor(j.Product);
        return host.Policy.RefuseHaul?.Invoke(j.Product, j.OriginHub, j.DestHub, profile) != true;
      })
      .OrderByDescending(j => j.Margin)
      .ThenBy(_ => rng.NextDouble())
      .ToList();
}