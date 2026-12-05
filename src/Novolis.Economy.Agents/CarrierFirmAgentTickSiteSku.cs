using Novolis.Economy.Abstractions;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentTickSiteSku
{
  public static bool TryHandle(
    CarrierFirmAgentHost host,
    AgentContext context,
    AgentSite site,
    ProductId sku,
    IAgentRandom rng)
  {
    var have = host.Qty(context, site.LocationId, sku);
    if (have < 1m)
      return false;

    host.CurrentHub = site.HubId!.Value;
    return CarrierFirmAgentTickSiteSkuRoutes.TryRoute(host, context, site, sku, have, rng);
  }
}