using Novolis.Economy;
using Novolis.Economy.Abstractions;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal static class ManufacturingFirmAgentTickPrimary
{
  public static void BuyIfLow(ManufacturingFirmAgent agent, AgentContext context, InventoryLocationId loc, IAgentRandom rng)
  {
    var primary = agent.Qty(context, loc, agent.Policy.PrimaryInput);
    if (primary >= agent.Policy.PrimaryInputFloor)
      return;

    var need = Math.Max(8m, agent.Policy.PrimaryInputFloor - primary + 10m);
    var px = agent.Policy.PrimaryInputLimitPrice * (1m + ((decimal)rng.NextDouble() * agent.Policy.PriceJitter - agent.Policy.PriceJitter * 0.5m));
    context.Enqueue(new PostHubOrder(
      agent.FirmId, loc, agent.Policy.PrimaryInput, HubOrderSide.Buy,
      Quantity.From(need), Money.From(Math.Round(px, 2))));
  }
}