using Novolis.Economy;
using Novolis.Economy.Abstractions;
using Novolis.Economy.Logistics;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentTickInTransit
{
  public static bool TryHandle(CarrierFirmAgentHost host, AgentContext context)
  {
    var world = context.World;
    var ship = world.Shipments.FirstOrDefault(s =>
      !s.IsLegacy && s.FirmId.Equals(host.FirmId) && s.Status == ShipmentStatus.InTransit);
    if (ship is null)
      return false;

    host.CurrentHub = ship.CurrentHubId;
    if (CarrierFirmAgentTickInTransitStall.TryHandleStall(host, context, ship))
      return true;

    host.LastDecision = $"underway @ {HubName(context, host.CurrentHub)}";
    return true;
  }

  private static string HubName(AgentContext context, TransportHubId id) =>
    context.World.Hubs.TryGetValue(id, out var h) ? h.Name : "?";
}