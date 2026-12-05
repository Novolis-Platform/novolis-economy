using Novolis.Economy;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal static class RetailFirmAgentTickBunker
{
  public static void Run(RetailFirmAgent agent, AgentContext context)
  {
    if (agent.Policy.Bunker is not { } bunker)
      return;

    foreach (var site in agent.Policy.BunkerSites)
      TickSite(agent, context, site, bunker);
  }

  private static void TickSite(
    RetailFirmAgent agent,
    AgentContext context,
    AgentSite site,
    BunkerSkuPolicy bunker)
  {
    var loc = site.LocationId;
    var fuel = agent.Qty(context, loc, bunker.ProductId);
    if (fuel < bunker.MinStock)
      BuyFuel(agent, context, site, bunker, loc, fuel);
    else if (fuel > bunker.MinStock + 6m)
      SellFuel(agent, context, loc, bunker, fuel);
  }

  private static void BuyFuel(
    RetailFirmAgent agent,
    AgentContext context,
    AgentSite site,
    BunkerSkuPolicy bunker,
    InventoryLocationId loc,
    decimal fuel)
  {
    var need = bunker.MinStock - fuel + 4m;
    context.Enqueue(new PostHubOrder(
      agent.FirmId, loc, bunker.ProductId, HubOrderSide.Buy,
      Quantity.From(need), Money.From(bunker.BuyLimitPrice)));
    if (!bunker.AllowProcurement)
      return;

    if (context.World.Ledgers[agent.FirmId].Cash.Amount <= bunker.BuyLimitPrice * 10m)
      return;

    context.Enqueue(new PlaceProcurementOrder(
      agent.FirmId, loc, bunker.ProductId, Quantity.From(Math.Max(8m, need)),
      Money.From(bunker.BuyLimitPrice)));
    agent.SetLastDecision($"import bunker @ {site.Name}");
  }

  private static void SellFuel(
    RetailFirmAgent agent,
    AgentContext context,
    InventoryLocationId loc,
    BunkerSkuPolicy bunker,
    decimal fuel)
  {
    var q = Math.Min(12m, fuel - bunker.MinStock);
    context.Enqueue(new PostHubOrder(
      agent.FirmId, loc, bunker.ProductId, HubOrderSide.Sell,
      Quantity.From(q), Money.From(bunker.SellPrice)));
  }
}