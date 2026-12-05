using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal readonly struct CarrierSpreadBooks(
  Dictionary<ProductId, List<HubOrder>> sellsByProduct,
  Dictionary<ProductId, List<HubOrder>> buysByProduct)
{
  public Dictionary<ProductId, List<HubOrder>> SellsByProduct { get; } = sellsByProduct;
  public Dictionary<ProductId, List<HubOrder>> BuysByProduct { get; } = buysByProduct;
}