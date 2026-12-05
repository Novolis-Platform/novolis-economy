using System.Collections.Immutable;
using Novolis.Economy;

namespace Novolis.Economy.Logistics;

internal static class ItineraryPlannerTryPlan
{
  public static bool TryPlan(
    TransportHubId origin,
    TransportHubId destination,
    Quantity cargoQuantity,
    VehicleClass vehicle,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    out Itinerary itinerary,
    TransitProfile profile)
  {
    itinerary = Itinerary.Empty;
    if (!ItineraryPlannerTryPlanValidate.Passes(origin, destination, cargoQuantity, vehicle))
      return false;

    var outgoing = BuildOutgoing(cargoQuantity, corridors);
    if (!ItineraryPlannerTryPlanSearch.TryFindPath(
          origin, destination, vehicle, outgoing, profile, out var prev, out var dist))
      return false;

    return ItineraryPlannerTryPlanRebuild.TryBuild(origin, destination, prev, dist, out itinerary);
  }

  private static Dictionary<TransportHubId, List<TransportCorridor>> BuildOutgoing(
    Quantity cargoQuantity,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors) =>
    corridors.Values
      .Where(c => c.MaxCargo.Value >= cargoQuantity.Value)
      .GroupBy(c => c.From)
      .ToDictionary(g => g.Key, g => g.ToList());
}