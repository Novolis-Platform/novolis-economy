namespace Novolis.Economy.Agents;

internal static class RetailFirmAgentTick
{
  public static void Run(RetailFirmAgent agent, AgentContext context)
  {
    HubOrderQuotes.CancelOpen(context, agent.FirmId);
    RetailFirmAgentTickRetail.Run(agent, context);
    RetailFirmAgentTickBunker.Run(agent, context);
  }
}