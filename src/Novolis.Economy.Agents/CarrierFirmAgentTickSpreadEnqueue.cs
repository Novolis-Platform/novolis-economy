using Novolis.Economy;
using Novolis.Economy.Abstractions;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentTickSpreadEnqueue
{
  public static void Run(CarrierFirmAgentHost host, AgentContext context, CarrierSpreadJob best)
  {
    host.ActiveHaul = best;
    var originSite = host.SiteByLoc[best.OriginLoc];
    var fuelNeed = host.FirstLegFuelNeed(context, best.OriginHub, best.DestHub, best.Product);
    if (!host.EnsureBunker(context, originSite, fuelNeed))
    {
      CarrierFirmAgentTickSpreadLift.PostBuy(host, context, best, "(await bunker)");
      return;
    }

    CarrierFirmAgentTickSpreadLift.PostBuy(host, context, best, awaitingBunker: null);
    CarrierFirmAgentTickSpreadLift.PostShipment(host, context, best);
  }
}