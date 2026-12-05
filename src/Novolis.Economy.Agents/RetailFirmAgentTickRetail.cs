using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal static class RetailFirmAgentTickRetail
{
  public static void Run(RetailFirmAgent agent, AgentContext context)
  {
    var rng = context.Rng;
    foreach (var site in agent.Policy.RetailSites.Where(s => s.FacilityId is not null))
    {
      foreach (var sku in agent.Policy.RetailSkus)
        RetailFirmAgentTickRetailSku.Tick(agent, context, site, sku, rng);
    }
  }
}