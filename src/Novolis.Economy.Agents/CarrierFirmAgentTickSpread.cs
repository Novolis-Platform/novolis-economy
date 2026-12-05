using Novolis.Economy.Abstractions;
using Novolis.Economy.Markets;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentTickSpread
{
  public static void Run(CarrierFirmAgentHost host, AgentContext context)
  {
    CarrierFirmAgentTickSpreadPrepare.Prepare(host, context);
    var best = CarrierFirmAgentTickSpreadPick.Best(host, context, out var allJobs);
    if (best is null)
    {
      CarrierFirmAgentTickSpreadIdle.Apply(host, allJobs);
      return;
    }

    CarrierFirmAgentTickSpreadEnqueue.Run(host, context, best);
  }
}