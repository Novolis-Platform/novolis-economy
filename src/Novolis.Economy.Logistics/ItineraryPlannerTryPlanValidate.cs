using Novolis.Economy;

namespace Novolis.Economy.Logistics;

internal static class ItineraryPlannerTryPlanValidate
{
  public static bool Passes(
    TransportHubId origin,
    TransportHubId destination,
    Quantity cargoQuantity,
    VehicleClass vehicle) =>
    !origin.Equals(destination)
    && cargoQuantity.Value <= vehicle.CargoCapacity.Value;
}