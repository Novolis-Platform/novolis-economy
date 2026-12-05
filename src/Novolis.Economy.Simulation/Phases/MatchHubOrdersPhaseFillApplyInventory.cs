using Novolis.Economy;
using Novolis.Economy.Accounting;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation.Phases;

internal static class MatchHubOrdersPhaseFillApplyInventory
{
  public static void TransferAndPostCash(
    EconomyWorld world,
    HubOrder buy,
    Money unitPrice,
    Money spend,
    FirmLedger buyerLedger,
    FirmLedger sellerLedger,
    List<ProductBatch> taken,
    Money cogs,
    SimulationDate date)
  {
    MatchHubOrdersPhaseFillLedger.TransferInventory(world, buy, taken, unitPrice);
    MatchHubOrdersPhaseFillLedger.PostCash(buyerLedger, sellerLedger, spend, cogs, date);
  }

}