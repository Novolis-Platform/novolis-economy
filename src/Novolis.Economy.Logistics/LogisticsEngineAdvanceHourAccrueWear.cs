namespace Novolis.Economy.Logistics;

internal static class LogisticsEngineAdvanceHourAccrueWear
{
  public static void Apply(
    ActiveShipment shipment,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    LogisticsAdvanceHourTickState state) =>
    AddDriveWear(shipment, state, ComputeWearTick(shipment, corridors));

  private static void AddDriveWear(ActiveShipment shipment, LogisticsAdvanceHourTickState state, decimal wearTick)
  {
    AddShipmentWear(shipment, wearTick);
    AddStateWear(state, wearTick);
  }

  private static void AddShipmentWear(ActiveShipment shipment, decimal wearTick) =>
    shipment.DriveWearAccrued += wearTick;

  private static void AddStateWear(LogisticsAdvanceHourTickState state, decimal wearTick) =>
    state.DriveWear += wearTick;

  private static decimal ComputeWearTick(
    ActiveShipment shipment,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors)
  {
    var loadFrac = ComputeLoadFraction(shipment);
    var legDifficulty = ResolveLegDifficulty(shipment, corridors);
    return TransitProfiles.WearForUnderwayHour(shipment.TransitProfile, loadFrac, legDifficulty);
  }

  private static decimal ComputeLoadFraction(ActiveShipment shipment) =>
    shipment.Vehicle!.CargoCapacity.Value <= 0m
      ? 1m
      : shipment.Quantity.Value / shipment.Vehicle.CargoCapacity.Value;

  private static decimal ResolveLegDifficulty(
    ActiveShipment shipment,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors)
  {
    if (shipment.Itinerary.LegCount > 0
        && shipment.LegIndex < shipment.Itinerary.LegCount
        && corridors.TryGetValue(shipment.Itinerary.CorridorIds[shipment.LegIndex], out var wearCor))
      return wearCor.Difficulty;
    return 1m;
  }
}