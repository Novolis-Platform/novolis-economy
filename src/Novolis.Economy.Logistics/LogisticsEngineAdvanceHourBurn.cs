using Novolis.Economy;
using Novolis.Economy.Production;

namespace Novolis.Economy.Logistics;

internal static class LogisticsEngineAdvanceHourBurn
{
  public static void BurnUnderwayFuel(ActiveShipment shipment, Money fuelUnitCost, LogisticsAdvanceHourTickState state)
  {
    if (shipment.FuelProductId is null || shipment.LegHoursTotal <= 0)
      return;

    var burnThisHour = ComputeHourlyBurn(shipment);
    burnThisHour = Quantity.From(Math.Min(burnThisHour.Value, shipment.OnboardFuel.Value));
    shipment.OnboardFuel = Quantity.From(Math.Max(0m, shipment.OnboardFuel.Value - burnThisHour.Value));
    AccumulateBurnValue(shipment, burnThisHour, fuelUnitCost, state);
  }

  private static Quantity ComputeHourlyBurn(ActiveShipment shipment)
  {
    var burnThisHour = Quantity.From(shipment.PlannedLegBurn.Value / shipment.LegHoursTotal);
    if (shipment.SegmentHoursRemaining > 1)
      return burnThisHour;

    var burnedSoFar = Quantity.From(
      shipment.PlannedLegBurn.Value * (shipment.LegHoursTotal - shipment.SegmentHoursRemaining) /
      shipment.LegHoursTotal);
    return Quantity.From(Math.Max(0m, shipment.PlannedLegBurn.Value - burnedSoFar.Value));
  }

  private static void AccumulateBurnValue(
    ActiveShipment shipment,
    Quantity burnThisHour,
    Money fuelUnitCost,
    LogisticsAdvanceHourTickState state)
  {
    state.FuelBurned = Quantity.From(state.FuelBurned.Value + burnThisHour.Value);
    var burnValue = Money.From(burnThisHour.Value * fuelUnitCost.Amount);
    state.FuelBurnValue = Money.From(state.FuelBurnValue.Amount + burnValue.Amount);
    if (burnValue.Amount <= 0m)
      return;

    state.FuelBurnByFirm[shipment.FirmId] =
      Money.From(state.FuelBurnByFirm.GetValueOrDefault(shipment.FirmId).Amount + burnValue.Amount);
  }
}