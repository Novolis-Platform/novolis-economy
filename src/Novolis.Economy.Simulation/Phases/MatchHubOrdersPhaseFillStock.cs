using Novolis.Economy;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation.Phases;

internal static class MatchHubOrdersPhaseFillStock
{
  public static bool TryTakeSellerLots(
    EconomyWorld world,
    HubOrder sell,
    decimal fillQty,
    out List<ProductBatch> taken,
    out Money cogs)
  {
    var sellerKey = new InventoryKey(sell.FirmId, sell.LocationId, sell.ProductId);
    return CoreInventoryBridge.TryTake(
      world,
      sellerKey,
      Quantity.From(fillQty),
      out taken,
      out cogs);
  }
}