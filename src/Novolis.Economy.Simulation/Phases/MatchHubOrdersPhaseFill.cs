using Novolis.Economy;
using Novolis.Economy.Markets;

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
    if (!MatchHubOrdersPhaseFillLedgers.TryGet(world, buy, sell, spend, out var ledgers))
    {
      bi++;
      return true;
    }

    if (!MatchHubOrdersPhaseFillStock.TryTakeSellerLots(world, sell, fillQty, out var taken, out var cogs))
    {
      si++;
      return true;
    }

    MatchHubOrdersPhaseFillApplyInventory.TransferAndPostCash(
      world, buy, unitPrice, spend, ledgers.Buyer, ledgers.Seller, taken, cogs, hour.Date);
    MatchHubOrdersPhaseFillReduceBuy.Apply(buy, fillQty);
    MatchHubOrdersPhaseFillReduceSell.Apply(sell, fillQty);
    MatchHubOrdersPhaseFillLedger.RecordFill(
      world, context, hour, buy, sell, fillQty, unitPrice, spend);
    MatchHubOrdersPhaseFillLedger.AdvanceIndices(buy, sell, ref bi, ref si);
    return true;
  }
}