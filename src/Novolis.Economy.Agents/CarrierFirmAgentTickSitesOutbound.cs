using Novolis.Economy;
using Novolis.Economy.Abstractions;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentTickSitesOutbound
{
  public static bool TryOutbound(
    CarrierFirmAgentHost host,
    AgentContext context,
    AgentSite site,
    ProductId sku,
    decimal have,
    IAgentRandom rng)
  {
    var outbound = CarrierFirmAgentSpreadOutbound.Best(host, context, site, sku, have, rng);
    if (outbound is null)
      return false;

    if (!host.EnsureBunker(context, site, host.FirstLegFuelNeed(context, outbound.OriginHub, outbound.DestHub, sku)))
    {
      host.ActiveHaul = outbound;
      host.LastDecision = $"bunkering @ {site.Name}";
      host.LastEval = outbound.Summary;
      return true;
    }

    CarrierFirmAgentTickSitesDepart.Enqueue(host, context, site, sku, outbound);
    return true;
  }
}