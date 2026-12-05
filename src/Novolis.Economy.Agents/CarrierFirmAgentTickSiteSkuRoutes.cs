using Novolis.Economy.Abstractions;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentTickSiteSkuRoutes
{
  public static bool TryRoute(
    CarrierFirmAgentHost host,
    AgentContext context,
    AgentSite site,
    ProductId sku,
    decimal have,
    IAgentRandom rng)
  {
    if (CarrierFirmAgentTickSitesResume.TryResumeActiveHaul(host, context, site, sku, have))
      return true;

    if (CarrierFirmAgentTickSitesLocal.TryClearLocally(host, context, site, sku, have, rng))
      return true;

    if (CarrierFirmAgentTickSitesOutbound.TryOutbound(host, context, site, sku, have, rng))
      return true;

    host.OfferLocalSale(context, site, sku, have, rng);
    host.ActiveHaul = null;
    return true;
  }
}