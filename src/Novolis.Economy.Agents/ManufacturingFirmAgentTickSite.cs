using Novolis.Economy;
using Novolis.Economy.Abstractions;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal static class ManufacturingFirmAgentTickSite
{
  public static void Run(ManufacturingFirmAgent agent, AgentContext context, AgentSite site, IAgentRandom rng)
  {
    var loc = site.LocationId;
    var facility = site.FacilityId!.Value;
    ManufacturingFirmAgentTickPrimary.BuyIfLow(agent, context, loc, rng);
    foreach (var sku in agent.Policy.Outputs)
      ManufacturingFirmAgentTickOutput.Tick(agent, context, site, facility, loc, sku, rng);

    agent.SetLastDecision($"plant @ {site.Name}");
  }
}