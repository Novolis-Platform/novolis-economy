using Novolis.Economy;

namespace Novolis.Economy.Logistics;

internal static class LogisticsEngineAdvanceHourAccrue
{
  public static void AccrueUnderwayLaborAndWear(
    ActiveShipment shipment,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    LogisticsAdvanceHourTickState state)
  {
    LogisticsEngineAdvanceHourAccrueCrew.Apply(shipment, state);
    LogisticsEngineAdvanceHourAccrueWear.Apply(shipment, corridors, state);
  }
}