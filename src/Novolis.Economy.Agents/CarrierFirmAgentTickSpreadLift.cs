using Novolis.Economy;
using Novolis.Economy.Abstractions;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentTickSpreadLift
{
  public static void PostBuy(
    CarrierFirmAgentHost host,
    AgentContext context,
    CarrierSpreadJob best,
    string? awaitingBunker)
  {
    context.Enqueue(new PostHubOrder(
      host.FirmId, best.OriginLoc, best.Product, HubOrderSide.Buy,
      Quantity.From(best.Quantity), Money.From(best.LiftLimit)));
    host.LastDecision = awaitingBunker is null
      ? $"lift {best.Name}"
      : $"lift {best.Name} {awaitingBunker}";
    host.LastEval = best.Summary;
  }

  public static void PostShipment(CarrierFirmAgentHost host, AgentContext context, CarrierSpreadJob best)
  {
    var profile = host.ProfileFor(best.Product);
    context.Enqueue(new PlanShipment(
      host.FirmId, best.OriginHub.Value, best.DestHub.Value,
      best.Product, Quantity.From(best.Quantity), host.Policy.VehicleClassId.Value, (int)profile));
    host.LastDecision = $"lift+haul {best.Name} qty {best.Quantity:0} [{profile}]";
    host.LastEval = best.Summary;
  }
}