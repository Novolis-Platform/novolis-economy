namespace Novolis.Economy.Agents;

internal static class ExtractiveFirmAgentTick
{
  public static void Run(ExtractiveFirmAgent agent, AgentContext context)
  {
    HubOrderQuotes.CancelOpen(context, agent.FirmId);
    var rng = context.Rng;
    foreach (var site in agent.Policy.Sites.Where(s => s.FacilityId is not null))
      ExtractiveFirmAgentTickSite.Run(agent, context, site, rng);
  }
}