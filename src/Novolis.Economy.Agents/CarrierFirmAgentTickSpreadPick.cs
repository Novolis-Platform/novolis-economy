using Novolis.Economy.Abstractions;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentTickSpreadPick
{
  public static CarrierSpreadJob? Best(
    CarrierFirmAgentHost host,
    AgentContext context,
    out List<CarrierSpreadJob> allJobs)
  {
    var rng = context.Rng;
    var minMargin = host.Policy.EffectiveMinMargin?.Invoke() ?? host.Policy.MinMargin;
    allJobs = CarrierFirmAgentSpreadJobs.Build(host, context);
    var candidates = CarrierFirmAgentTickSpreadFilter.Filter(host, allJobs, minMargin, rng);
    host.LastEval = string.Join(" · ", candidates.Take(3).Select(c => $"{c.Name} Δ{c.Margin:0}"));
    return candidates.FirstOrDefault();
  }
}