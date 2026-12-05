using Novolis.Economy.Abstractions;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentTickSites
{
  public static bool TryHandle(CarrierFirmAgentHost host, AgentContext context)
  {
    var rng = context.Rng;
    foreach (var site in host.Policy.Sites.Where(s => s.HubId is not null))
    {
      foreach (var sku in host.Policy.FreightProducts)
      {
        if (CarrierFirmAgentTickSiteSku.TryHandle(host, context, site, sku, rng))
          return true;
      }
    }

    return false;
  }
}