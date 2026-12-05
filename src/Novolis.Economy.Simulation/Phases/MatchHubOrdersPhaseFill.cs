using Novolis.Economy;
using Novolis.Economy.Accounting;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation.Phases;

internal static class MatchHubOrdersPhaseFill
{
  internal enum PrepareResult
  {
    StopMatching,
    AdvanceIndices,
    ReadyToFill,
  }

  public static PrepareResult Prepare(
    HubOrder buy,
    HubOrder sell,
    ref int bi,
    ref int si)
  {
    if (buy.FirmId.Equals(sell.FirmId))
    {
      si++;
      return PrepareResult.AdvanceIndices;
    }

    if (buy.LimitPrice.Amount + 0.0000001m < sell.LimitPrice.Amount)
      return PrepareResult.StopMatching;

    var fillQty = Math.Min(buy.Remaining.Value, sell.Remaining.Value);
    if (fillQty <= 0m)
    {
      if (buy.Remaining.Value <= 0m) bi++;
      if (sell.Remaining.Value <= 0m) si++;
      return PrepareResult.AdvanceIndices;
    }

    return PrepareResult.ReadyToFill;
  }

  public static bool TryFill(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    HubOrder buy,
    HubOrder sell,
    ref int bi,
    ref int si)
  {
    var fillQty = Math.Min(buy.Remaining.Value, sell.Remaining.Value);
    var unitPrice = sell.LimitPrice;
    var spend = Money.From(fillQty * unitPrice.Amount);
    if (!world.Ledgers.TryGetValue(buy.FirmId, out var buyerLedger)
        || !world.Ledgers.TryGetValue(sell.FirmId, out var sellerLedger)
        || buyerLedger.Cash.Amount + 0.0000001m < spend.Amount)
    {
      bi++;
      return true;
    }

    var sellerKey = new InventoryKey(sell.FirmId, sell.LocationId, sell.ProductId);
    if (!CoreInventoryBridge.TryTake(
          world,
          sellerKey,
          Quantity.From(fillQty),
          out var taken,
          out var cogs))
    {
      si++;
      return true;
    }

    PostFill(world, context, hour, buy, sell, fillQty, unitPrice, spend, buyerLedger, sellerLedger, taken, cogs, ref bi, ref si);
    return true;
  }

  private static void PostFill(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    HubOrder buy,
    HubOrder sell,
    decimal fillQty,
    Money unitPrice,
    Money spend,
    FirmLedger buyerLedger,
    FirmLedger sellerLedger,
    IReadOnlyList<InventoryLot> taken,
    Money cogs,
    ref int bi,
    ref int si)
  {
    var buyerKey = new InventoryKey(buy.FirmId, buy.LocationId, buy.ProductId);
    foreach (var lot in taken)
      CoreInventoryBridge.Add(world, buyerKey, lot with { UnitCost = unitPrice });

    LedgerEngine.PostCashSale(sellerLedger, spend, cogs, hour.Date);
    LedgerEngine.PostCashPurchase(buyerLedger, spend, hour.Date);

    buy.Remaining = Quantity.From(buy.Remaining.Value - fillQty);
    sell.Remaining = Quantity.From(sell.Remaining.Value - fillQty);

    context.State.AppendEvent(new HubOrderFilled(
      hour, buy.Id, sell.Id, buy.FirmId, sell.FirmId,
      buy.LocationId, buy.ProductId, Quantity.From(fillQty), unitPrice));
    context.State.AppendEvent(new GoodsSoldInterFirm(
      hour, sell.FirmId, buy.FirmId, buy.LocationId, buy.ProductId,
      Quantity.From(fillQty), unitPrice, spend));
    world.MarketBook.RecordTrade(buy.ProductId, Quantity.From(fillQty), unitPrice, hour);

    if (buy.IsFilled) bi++;
    if (sell.IsFilled) si++;
  }
}