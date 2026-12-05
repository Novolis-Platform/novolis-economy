using Novolis.Economy;
using Novolis.Economy.Production;

namespace Novolis.Economy.Logistics;

internal static class LogisticsEngineBeginLeg
{
  public static void Begin(
    ActiveShipment shipment,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    Func<FirmId, Money, bool>? tryPayToll,
    ref Money tollsPaid,
    List<(ActiveShipment Shipment, TransportCorridorId CorridorId)>? legStarts)
  {
    var corridorId = shipment.Itinerary.CorridorIds[shipment.LegIndex];
    var corridor = corridors[corridorId];
    var burn = ItineraryPlanner.FuelBurnForLeg(corridor, shipment.Vehicle!, shipment.TransitProfile);
    if (TryDeferForFuel(shipment, burn))
      return;

    if (!TryPayToll(shipment, corridor, tryPayToll, ref tollsPaid))
      return;

    StartUnderway(shipment, corridor, burn, corridorId, legStarts);
  }

  private static bool TryDeferForFuel(ActiveShipment shipment, Quantity burn)
  {
    if (shipment.FuelProductId is null || shipment.OnboardFuel.Value + 0.0000001m >= burn.Value)
      return false;

    shipment.Phase = ShipmentPhase.Loading;
    shipment.SegmentHoursRemaining = 1;
    return true;
  }

  private static bool TryPayToll(
    ActiveShipment shipment,
    TransportCorridor corridor,
    Func<FirmId, Money, bool>? tryPayToll,
    ref Money tollsPaid)
  {
    if (corridor.Toll.Amount <= 0m)
      return true;

    if (tryPayToll is null || !tryPayToll(shipment.FirmId, corridor.Toll))
    {
      shipment.Phase = ShipmentPhase.Loading;
      shipment.SegmentHoursRemaining = 1;
      return false;
    }

    tollsPaid = Money.From(tollsPaid.Amount + corridor.Toll.Amount);
    return true;
  }

  private static void StartUnderway(
    ActiveShipment shipment,
    TransportCorridor corridor,
    Quantity burn,
    TransportCorridorId corridorId,
    List<(ActiveShipment Shipment, TransportCorridorId CorridorId)>? legStarts)
  {
    shipment.Phase = ShipmentPhase.Underway;
    shipment.LegHoursTotal = TransitProfiles.EffectiveHours(corridor, shipment.TransitProfile);
    shipment.SegmentHoursRemaining = shipment.LegHoursTotal;
    shipment.PlannedLegBurn = burn;
    legStarts?.Add((shipment, corridorId));
  }
}