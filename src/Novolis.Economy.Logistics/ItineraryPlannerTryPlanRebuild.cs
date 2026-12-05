using System.Collections.Immutable;
using Novolis.Economy;

namespace Novolis.Economy.Logistics;

internal static class ItineraryPlannerTryPlanRebuild
{
  public static bool TryBuild(
    TransportHubId origin,
    TransportHubId destination,
    Dictionary<TransportHubId, (TransportHubId From, TransportCorridorId Corridor)> prev,
    Dictionary<TransportHubId, long> dist,
    out Itinerary itinerary)
  {
    itinerary = Itinerary.Empty;
    if (!dist.ContainsKey(destination))
      return false;

    if (!prev.ContainsKey(destination) && !origin.Equals(destination))
      return false;

    var stack = new Stack<TransportCorridorId>();
    var cursor = destination;
    while (!cursor.Equals(origin))
    {
      if (!prev.TryGetValue(cursor, out var step))
        return false;

      stack.Push(step.Corridor);
      cursor = step.From;
    }

    itinerary = new Itinerary(stack.ToImmutableArray());
    return itinerary.LegCount > 0;
  }
}