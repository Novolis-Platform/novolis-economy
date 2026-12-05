using Novolis.Economy;

namespace Novolis.Economy.Logistics;

internal static class ItineraryPlannerTryPlanSearch
{
  public static bool TryFindPath(
    TransportHubId origin,
    TransportHubId destination,
    VehicleClass vehicle,
    Dictionary<TransportHubId, List<TransportCorridor>> outgoing,
    TransitProfile profile,
    out Dictionary<TransportHubId, (TransportHubId From, TransportCorridorId Corridor)> prev,
    out Dictionary<TransportHubId, long> dist)
  {
    dist = new Dictionary<TransportHubId, long> { [origin] = 0 };
    prev = new Dictionary<TransportHubId, (TransportHubId From, TransportCorridorId Corridor)>();
    var open = new PriorityQueue<TransportHubId, long>();
    open.Enqueue(origin, 0);

    while (open.TryDequeue(out var hub, out var cost))
    {
      if (cost > dist.GetValueOrDefault(hub, long.MaxValue))
        continue;

      if (hub.Equals(destination))
        break;

      if (!outgoing.TryGetValue(hub, out var edges))
        continue;

      foreach (var edge in edges.OrderBy(e => e.Id.Value))
      {
        ItineraryPlannerTryPlanRelax.TryRelaxEdge(
          hub, edge, vehicle, profile, dist, prev, open);
      }
    }

    return dist.ContainsKey(destination);
  }
}