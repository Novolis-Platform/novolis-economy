using System.Collections.Immutable;
using Novolis.Economy;

namespace Novolis.Economy.Logistics;

/// <summary>Finds a feasible corridor path between hubs (Dijkstra on profile-scaled transit hours).</summary>
public static class ItineraryPlanner
{
  /// <summary>
  /// Plans an itinerary from <paramref name="origin"/> to <paramref name="destination"/>.
  /// Considers cargo capacity and optional fuel range (max burn that can be bunkered per hub stop).
  /// </summary>
  public static bool TryPlan(
    TransportHubId origin,
    TransportHubId destination,
    Quantity cargoQuantity,
    VehicleClass vehicle,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    out Itinerary itinerary,
    TransitProfile profile = TransitProfile.StandardCommercial) =>
    ItineraryPlannerTryPlan.TryPlan(
      origin, destination, cargoQuantity, vehicle, corridors, out itinerary, profile);

  /// <summary>Fuel quantity required to traverse a corridor under a transit profile.</summary>
  public static Quantity FuelBurnForLeg(
    TransportCorridor corridor,
    VehicleClass vehicle,
    TransitProfile profile = TransitProfile.StandardCommercial)
  {
    var hours = Math.Max(1m, corridor.TransitHours);
    var difficulty = corridor.Difficulty <= 0m ? 1m : corridor.Difficulty;
    var factors = TransitProfiles.Factors(profile);
    var burn = hours * difficulty * vehicle.FuelBurnPerDifficultyHour * factors.FuelFactor;
    return Quantity.From(Math.Round(burn, 6, MidpointRounding.AwayFromZero));
  }
}
