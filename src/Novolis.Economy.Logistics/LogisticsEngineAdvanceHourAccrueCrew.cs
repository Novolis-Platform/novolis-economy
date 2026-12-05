namespace Novolis.Economy.Logistics;

internal static class LogisticsEngineAdvanceHourAccrueCrew
{
  public static void Apply(ActiveShipment shipment, LogisticsAdvanceHourTickState state)
  {
    var crew = shipment.Vehicle!.CrewLaborPerUnderwayHour;
    SetCrewLaborThisTick(shipment, crew);
    AddCrewHours(state, shipment.FirmId, crew);
  }

  private static void SetCrewLaborThisTick(ActiveShipment shipment, decimal crew) =>
    shipment.CrewLaborThisTick = crew;

  private static void AddCrewHours(LogisticsAdvanceHourTickState state, FirmId firmId, decimal crew) =>
    state.CrewByFirm[firmId] = state.CrewByFirm.GetValueOrDefault(firmId) + crew;
}