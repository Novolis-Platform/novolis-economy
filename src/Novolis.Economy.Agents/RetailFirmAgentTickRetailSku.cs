using Novolis.Economy;
using Novolis.Economy.Abstractions;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal static class RetailFirmAgentTickRetailSku
{
  public static void Tick(
    RetailFirmAgent agent,
    AgentContext context,
    AgentSite site,
    RetailSkuPolicy sku,
    IAgentRandom rng)
  {
    var loc = site.LocationId;
    var stock = agent.Qty(context, loc, sku.ProductId);
    if (sku.PostRetailPrice)
      PostPrice(agent, context, site, sku, stock);

    if (stock < sku.StockTarget)
      PostReplenishBid(agent, context, site, sku, stock, rng);
  }

  private static void PostPrice(
    RetailFirmAgent agent,
    AgentContext context,
    AgentSite site,
    RetailSkuPolicy sku,
    decimal stock)
  {
    var price = InventoryPressurePricing.Adjust(
      Money.From(sku.BaseRetailPrice), stock, sku.StockTarget);
    context.Enqueue(new SetRetailPrice(agent.FirmId, site.FacilityId!.Value, sku.ProductId, price));
  }

  private static void PostReplenishBid(
    RetailFirmAgent agent,
    AgentContext context,
    AgentSite site,
    RetailSkuPolicy sku,
    decimal stock,
    IAgentRandom rng)
  {
    var need = sku.StockTarget - stock + 5m;
    var px = sku.DeliveredLimitPrice * (1m + ((decimal)rng.NextDouble() * agent.Policy.PriceJitter - agent.Policy.PriceJitter * 0.5m));
    context.Enqueue(new PostHubOrder(
      agent.FirmId, site.LocationId, sku.ProductId, HubOrderSide.Buy,
      Quantity.From(need), Money.From(Math.Round(px, 2))));
    agent.SetLastDecision($"bid ×{need:0} @ {site.Name}");
  }
}