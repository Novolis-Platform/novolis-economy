using Novolis.Economy.Abstractions;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentTickGate
{
  public static bool TryHandle(CarrierFirmAgentHost host, AgentContext context)
  {
    if (host.Policy.CanOperate is { } gate && !gate())
    {
      host.LastDecision = "registry hold — cannot operate";
      return true;
    }

    if (context.World.PendingPlanShipments.Any(p => p.FirmId.Equals(host.FirmId)))
    {
      host.LastDecision = "awaiting departure";
      return true;
    }

    return false;
  }
}