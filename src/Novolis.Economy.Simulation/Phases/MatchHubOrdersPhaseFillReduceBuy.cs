using Novolis.Economy.Markets;

namespace Novolis.Economy.Simulation.Phases;

internal static class MatchHubOrdersPhaseFillReduceBuy
{
  public static void Apply(HubOrder buy, decimal fillQty) =>
    buy.Remaining = Quantity.From(buy.Remaining.Value - fillQty);
}