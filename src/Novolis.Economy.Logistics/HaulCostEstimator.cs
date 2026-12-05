using System.Collections.Immutable;
using Novolis.Economy;

namespace Novolis.Economy.Logistics;

/// <summary>Pure haul cost estimator for multi-leg itineraries.</summary>
public static class HaulCostEstimator
{
  /// <summary>
  /// Estimates variable cost for an itinerary given corridor table, vehicle, and unit costs.
  /// Does not mutate world state.
  /// </summary>
  public static HaulCostEstimate Estimate(
    Itinerary itinerary,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    VehicleClass vehicle,
    Money wageRatePerHour,
    Money fuelUnitCost,
    TransitProfile profile = TransitProfile.StandardCommercial) =>
    HaulCostEstimatorWork.Estimate(itinerary, corridors, vehicle, wageRatePerHour, fuelUnitCost, profile);

  /// <summary>Builds a one-leg itinerary from a corridor id.</summary>
  public static Itinerary SingleLeg(TransportCorridorId corridorId) =>
    new(ImmutableArray.Create(corridorId));
}
