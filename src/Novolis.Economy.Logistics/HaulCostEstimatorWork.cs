using Novolis.Economy;

namespace Novolis.Economy.Logistics;

internal static class HaulCostEstimatorWork
{
  public static HaulCostEstimate Estimate(
    Itinerary itinerary,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    VehicleClass vehicle,
    Money wageRatePerHour,
    Money fuelUnitCost,
    TransitProfile profile)
  {
    var totals = SumLegTotals(itinerary, corridors, vehicle, profile);
    var crewCost = Money.From(totals.CrewHours * wageRatePerHour.Amount);
    var fuelCost = Money.From(totals.Fuel * fuelUnitCost.Amount);
    var tollMoney = Money.From(totals.Tolls);
    var wear = totals.Hours * TransitProfiles.Factors(profile).WearPerUnderwayHour;
    return new HaulCostEstimate(
      totals.Hours,
      totals.Fuel,
      tollMoney,
      totals.CrewHours,
      fuelCost,
      crewCost,
      Money.From(fuelCost.Amount + tollMoney.Amount + crewCost.Amount),
      wear);
  }

  private static (long Hours, decimal Fuel, decimal Tolls, decimal CrewHours) SumLegTotals(
    Itinerary itinerary,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    VehicleClass vehicle,
    TransitProfile profile)
  {
    long hours = 0;
    decimal fuel = 0m;
    var tolls = 0m;
    foreach (var legId in itinerary.CorridorIds)
    {
      if (!corridors.TryGetValue(legId, out var leg))
        continue;

      var legHours = TransitProfiles.EffectiveHours(leg, profile);
      hours += legHours;
      fuel += ItineraryPlanner.FuelBurnForLeg(leg, vehicle, profile).Value;
      tolls += leg.Toll.Amount;
    }

    var crewHours = hours * vehicle.CrewLaborPerUnderwayHour;
    return (hours, fuel, tolls, crewHours);
  }
}