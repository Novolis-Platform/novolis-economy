using Novolis.Economy.Abstractions;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentTick
{
  public static void Run(CarrierFirmAgentHost host, AgentContext context)
  {
    if (CarrierFirmAgentTickInTransit.TryHandle(host, context))
      return;

    if (CarrierFirmAgentTickGate.TryHandle(host, context))
      return;

    if (CarrierFirmAgentTickSites.TryHandle(host, context))
      return;

    CarrierFirmAgentTickSpread.Run(host, context);
  }
}