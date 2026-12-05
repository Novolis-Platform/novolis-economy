namespace Novolis.Economy.Agents;

internal static class ManufacturingFirmAgentTick
{
  public static void Run(ManufacturingFirmAgent agent, AgentContext context)
  {
    HubOrderQuotes.CancelOpen(context, agent.FirmId);
    var rng = context.Rng;
    foreach (var site in agent.Policy.Sites.Where(s => s.FacilityId is not null))
      ManufacturingFirmAgentTickSite.Run(agent, context, site, rng);
  }
}