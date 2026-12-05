using Novolis.Economy.Abstractions;
using Novolis.Economy.Markets;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentTickSpreadPrepare
{
  public static void Prepare(CarrierFirmAgentHost host, AgentContext context)
  {
    host.TopUpFuelAt(context, host.HomeSite());
    HubOrderQuotes.CancelOpen(context, host.FirmId, side: HubOrderSide.Buy);
  }
}