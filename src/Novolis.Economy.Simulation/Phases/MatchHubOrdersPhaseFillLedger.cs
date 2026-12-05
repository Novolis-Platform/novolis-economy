using Novolis.Economy;
using Novolis.Economy.Accounting;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation.Phases;

internal static class MatchHubOrdersPhaseFillLedger
{
  public static void TransferInventory(
    EconomyWorld world,
    HubOrder buy,
    List<ProductBatch> taken,
    Money unitPrice)
  {
    var buyerKey = new InventoryKey(buy.FirmId, buy.LocationId, buy.ProductId);
    foreach (var lot in taken)
      CoreInventoryBridge.Add(world, buyerKey, lot with { UnitCost = unitPrice });
  }

  public static void PostCash(
    FirmLedger buyerLedger,
    FirmLedger sellerLedger,
    Money spend,
    Money cogs,
    SimulationDate date)
  {
    LedgerEngine.PostCashSale(sellerLedger, spend, cogs, date);
    LedgerEngine.PostCashPurchase(buyerLedger, spend, date);
  }

  public static void RecordFill(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    HubOrder buy,
    HubOrder sell,
    decimal fillQty,
    Money unitPrice,
    Money spend)
  {
    context.State.AppendEvent(new HubOrderFilled(
      hour, buy.Id, sell.Id, buy.FirmId, sell.FirmId,
      buy.LocationId, buy.ProductId, Quantity.From(fillQty), unitPrice));
    context.State.AppendEvent(new GoodsSoldInterFirm(
      hour, sell.FirmId, buy.FirmId, buy.LocationId, buy.ProductId,
      Quantity.From(fillQty), unitPrice, spend));
    world.MarketBook.RecordTrade(buy.ProductId, Quantity.From(fillQty), unitPrice, hour);
  }

  public static void AdvanceIndices(HubOrder buy, HubOrder sell, ref int bi, ref int si)
  {
    if (buy.IsFilled) bi++;
    if (sell.IsFilled) si++;
  }
}