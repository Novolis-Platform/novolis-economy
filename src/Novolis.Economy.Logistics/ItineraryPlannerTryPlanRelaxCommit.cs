using Novolis.Economy;

namespace Novolis.Economy.Logistics;

internal static class ItineraryPlannerTryPlanRelaxCommit
{
  public static void Record(
    TransportHubId hub,
    TransportCorridor edge,
    long nextCost,
    Dictionary<TransportHubId, long> dist,
    Dictionary<TransportHubId, (TransportHubId From, TransportCorridorId Corridor)> prev,
    PriorityQueue<TransportHubId, long> open)
  {
    SetDistance(dist, edge.To, nextCost);
    SetPredecessor(prev, edge.To, hub, edge.Id);
    Enqueue(open, edge.To, nextCost);
  }

  private static void SetDistance(Dictionary<TransportHubId, long> dist, TransportHubId to, long nextCost) =>
    dist[to] = nextCost;

  private static void SetPredecessor(
    Dictionary<TransportHubId, (TransportHubId From, TransportCorridorId Corridor)> prev,
    TransportHubId to,
    TransportHubId hub,
    TransportCorridorId corridorId) =>
    prev[to] = (hub, corridorId);

  private static void Enqueue(PriorityQueue<TransportHubId, long> open, TransportHubId to, long nextCost) =>
    open.Enqueue(to, nextCost);
}