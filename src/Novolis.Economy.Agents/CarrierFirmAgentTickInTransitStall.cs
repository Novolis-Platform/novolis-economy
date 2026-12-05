using Novolis.Economy;
using Novolis.Economy.Abstractions;
using Novolis.Economy.Logistics;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentTickInTransitStall
{
  public static bool TryHandleStall(CarrierFirmAgentHost host, AgentContext context, ActiveShipment ship)
  {
    if (ship.Phase is not (ShipmentPhase.Loading or ShipmentPhase.WaitingBerth))
      return false;

    var site = host.Policy.Sites.FirstOrDefault(s => s.HubId.Equals(ship.CurrentHubId));
    if (site is null)
      return false;

    host.EnsureBunker(context, site);
    host.LastDecision = ship.Phase == ShipmentPhase.WaitingBerth
      ? $"await berth @ {site.Name}"
      : $"bunker mid-route @ {site.Name} (stall {ship.HubStallHours}h)";
    host.LastEval = host.ActiveHaul?.Summary ?? "";
    return true;
  }
}