using Novolis.Economy.Population;

namespace Novolis.Economy.Agents;

internal static class HouseholdFirmAgentTickIdle
{
  public static string Label(IAgentWorldView world, CohortState cohort) =>
    world.IsAboveComfort(cohort) ? "above comfort idle" : "comfort hold";
}