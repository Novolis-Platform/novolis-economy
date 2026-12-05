using Novolis.Economy.Abstractions;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentSpreadJobsBook
{
  public static CarrierSpreadBooks IndexOpenOrders(CarrierFirmAgentHost host, AgentContext context)
  {
    var sellsByProduct = new Dictionary<ProductId, List<HubOrder>>();
    var buysByProduct = new Dictionary<ProductId, List<HubOrder>>();
    var freight = host.Policy.FreightProducts;
    foreach (var o in context.World.HubOrders)
    {
      if (o.IsFilled || o.FirmId.Equals(host.FirmId) || !freight.Any(p => p.Equals(o.ProductId)))
        continue;

      if (o.Side == HubOrderSide.Sell)
        Add(sellsByProduct, o);
      else
        Add(buysByProduct, o);
    }

    return new CarrierSpreadBooks(sellsByProduct, buysByProduct);
  }

  private static void Add(Dictionary<ProductId, List<HubOrder>> map, HubOrder order)
  {
    if (!map.TryGetValue(order.ProductId, out var list))
    {
      list = new List<HubOrder>(16);
      map[order.ProductId] = list;
    }

    list.Add(order);
  }
}