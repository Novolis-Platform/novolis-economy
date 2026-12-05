using Novolis.Economy.Markets;

namespace Novolis.Economy.Simulation.Phases;

internal static class MatchHubOrdersPhaseFillReduceSell
{
  public static void Apply(HubOrder sell, decimal fillQty) =>
    sell.Remaining = Quantity.From(sell.Remaining.Value - fillQty);
}