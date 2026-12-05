using Novolis.Economy;
using Novolis.Economy.Abstractions;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentTickSitesLocal
{
  public static bool TryClearLocally(
    CarrierFirmAgentHost host,
    AgentContext context,
    AgentSite site,
    ProductId sku,
    decimal have,
    IAgentRandom rng)
  {
    if (!HasLocalBid(context, host, site, sku))
      return false;

    host.OfferLocalSale(context, site, sku, have, rng);
    host.ActiveHaul = null;
    return true;
  }

  private static bool HasLocalBid(
    AgentContext context,
    CarrierFirmAgentHost host,
    AgentSite site,
    ProductId sku) =>
    context.World.HubOrders.Any(o =>
      o.Side == HubOrderSide.Buy && !o.IsFilled
      && o.LocationId.Equals(site.LocationId)
      && o.ProductId.Equals(sku)
      && !o.FirmId.Equals(host.FirmId)
      && o.LimitPrice.Amount + 0.0001m >= host.Policy.GatePrice(sku));
}