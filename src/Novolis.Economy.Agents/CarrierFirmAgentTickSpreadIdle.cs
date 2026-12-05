namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentTickSpreadIdle
{
  public static void Apply(CarrierFirmAgentHost host, List<CarrierSpreadJob> allJobs)
  {
    host.ActiveHaul = null;
    host.LastDecision = "idle — no book spreads";
    if (allJobs.Count == 0)
      return;

    host.LastEval = "below min " + string.Join(" · ", allJobs.OrderByDescending(j => j.Margin).Take(3)
      .Select(c => $"{c.Name} Δ{c.Margin:0}"));
  }
}