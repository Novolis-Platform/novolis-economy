using Novolis.Economy;
using Novolis.Economy.Abstractions;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal static class ExtractiveFirmAgentTickSite
{
  public static void Run(ExtractiveFirmAgent agent, AgentContext context, AgentSite site, IAgentRandom rng)
  {
    var loc = site.LocationId;
    var facility = site.FacilityId!.Value;
    var output = agent.Qty(context, loc, agent.Policy.OutputProduct);
    var input = agent.Qty(context, loc, agent.Policy.InputProduct);
    var rate = ComputeRate(agent, output, input);
    context.Enqueue(new SetProductionPlan(agent.FirmId, facility, agent.Policy.OutputProduct, Quantity.From(rate)));

    if (output > agent.Policy.SellAboveStock)
      PostSell(agent, context, site, loc, output, rng);

    if (input < agent.Policy.InputFloor)
      PostInputBid(agent, context, site, loc, input, rng);

    if (rate <= 0m)
      agent.SetLastDecision(IdleLabel(agent, site, input));
  }

  private static decimal ComputeRate(ExtractiveFirmAgent agent, decimal output, decimal input) =>
    input < agent.Policy.InputPerOutput
      ? 0m
      : ProductionThrottle.Rate(agent.Policy.BaseOutputRate, output, agent.Policy.OutputCap);

  private static void PostSell(
    ExtractiveFirmAgent agent,
    AgentContext context,
    AgentSite site,
    InventoryLocationId loc,
    decimal output,
    IAgentRandom rng)
  {
    var sellQty = Math.Min(agent.Policy.SellMaxQty, output - agent.Policy.SellKeepFloor);
    var px = agent.Policy.OutputGatePrice * (1m + ((decimal)rng.NextDouble() * agent.Policy.PriceJitter * 2m - agent.Policy.PriceJitter));
    context.Enqueue(new PostHubOrder(
      agent.FirmId, loc, agent.Policy.OutputProduct, HubOrderSide.Sell,
      Quantity.From(sellQty), Money.From(Math.Round(px, 2))));
    agent.SetLastDecision($"sell ×{sellQty:0} @ {site.Name}");
  }

  private static void PostInputBid(
    ExtractiveFirmAgent agent,
    AgentContext context,
    AgentSite site,
    InventoryLocationId loc,
    decimal input,
    IAgentRandom rng)
  {
    var need = agent.Policy.InputFloor - input + 4m;
    var px = agent.Policy.InputLimitPrice * (1m + ((decimal)rng.NextDouble() * agent.Policy.PriceJitter));
    context.Enqueue(new PostHubOrder(
      agent.FirmId, loc, agent.Policy.InputProduct, HubOrderSide.Buy,
      Quantity.From(need), Money.From(Math.Round(px, 2))));
    agent.SetLastDecision($"bid input ×{need:0} @ {site.Name}");
  }

  private static string IdleLabel(ExtractiveFirmAgent agent, AgentSite site, decimal input) =>
    input < agent.Policy.InputPerOutput ? $"starved @ {site.Name}" : $"idle (cap) @ {site.Name}";
}