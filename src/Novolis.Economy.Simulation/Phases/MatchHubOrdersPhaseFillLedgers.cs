using Novolis.Economy;
using Novolis.Economy.Accounting;
using Novolis.Economy.Markets;

namespace Novolis.Economy.Simulation.Phases;

internal static class MatchHubOrdersPhaseFillLedgers
{
  public static bool TryGet(
    EconomyWorld world,
    HubOrder buy,
    HubOrder sell,
    Money spend,
    out HubOrderFillLedgers ledgers)
  {
    ledgers = default;
    if (!world.Ledgers.TryGetValue(buy.FirmId, out var buyer))
      return false;
    if (!world.Ledgers.TryGetValue(sell.FirmId, out var seller))
      return false;
    if (buyer.Cash.Amount + 0.0000001m < spend.Amount)
      return false;

    ledgers = new HubOrderFillLedgers(buyer, seller);
    return true;
  }
}