using Novolis.Economy;
using Novolis.Economy.Abstractions;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;
using FacilityId = Novolis.Economy.Production.FacilityId;

namespace Novolis.Economy.Agents;

internal static class ManufacturingFirmAgentTickOutput
{
  public static void Tick(
    ManufacturingFirmAgent agent,
    AgentContext context,
    AgentSite site,
    FacilityId facility,
    InventoryLocationId loc,
    ManufacturedSkuPolicy sku,
    IAgentRandom rng)
  {
    var onHand = agent.Qty(context, loc, sku.ProductId);
    var inputOk = sku.RequiredInput is null
      || agent.Qty(context, loc, sku.RequiredInput.Value) >= sku.MinInputOnHand;
    var rate = ProductionThrottle.Rate(inputOk ? sku.BaseRate : 0m, onHand, sku.StockTarget);
    context.Enqueue(new SetProductionPlan(agent.FirmId, facility, sku.ProductId, Quantity.From(rate)));

    if (onHand <= sku.SellAboveStock)
      return;

    var q = Math.Min(sku.SellMaxQty, onHand - sku.SellKeepFloor);
    var px = sku.GatePrice * (1m + ((decimal)rng.NextDouble() * agent.Policy.PriceJitter - agent.Policy.PriceJitter * 0.5m));
    context.Enqueue(new PostHubOrder(
      agent.FirmId, loc, sku.ProductId, HubOrderSide.Sell,
      Quantity.From(q), Money.From(Math.Round(px, 2))));
  }
}