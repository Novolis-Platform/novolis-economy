using Novolis.Economy;

namespace Novolis.Economy.Logistics;

internal static class ItineraryPlannerTryPlanRelax
{
  public static void TryRelaxEdge(
    TransportHubId hub,
    TransportCorridor edge,
    VehicleClass vehicle,
    TransitProfile profile,
    Dictionary<TransportHubId, long> dist,
    Dictionary<TransportHubId, (TransportHubId From, TransportCorridorId Corridor)> prev,
    PriorityQueue<TransportHubId, long> open)
  {
    if (!CanRelax(hub, edge, vehicle, profile, dist, out var nextCost))
      return;

    ItineraryPlannerTryPlanRelaxCommit.Record(hub, edge, nextCost, dist, prev, open);
  }

  private static bool CanRelax(
    TransportHubId hub,
    TransportCorridor edge,
    VehicleClass vehicle,
    TransitProfile profile,
    Dictionary<TransportHubId, long> dist,
    out long nextCost)
  {
    nextCost = 0;
    var burn = ItineraryPlanner.FuelBurnForLeg(edge, vehicle, profile);
    if (burn.Value > vehicle.FuelTankCapacity.Value)
      return false;

    nextCost = dist[hub] + TransitProfiles.EffectiveHours(edge, profile);
    return nextCost < dist.GetValueOrDefault(edge.To, long.MaxValue);
  }
}