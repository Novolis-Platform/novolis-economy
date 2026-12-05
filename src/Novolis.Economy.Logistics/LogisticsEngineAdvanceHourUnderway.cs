using Novolis.Economy;
using Novolis.Economy.Production;

namespace Novolis.Economy.Logistics;

internal static class LogisticsEngineAdvanceHourUnderway
{
  public static void Advance(
    ActiveShipment shipment,
    InventoryStore inventory,
    IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    Func<FirmId, Money, bool>? tryPayToll,
    Money fuelUnitCost,
    Dictionary<TransportHubId, int> berthUsage,
    LogisticsAdvanceHourTickState state)
  {
    LogisticsEngineAdvanceHourAccrue.AccrueUnderwayLaborAndWear(shipment, corridors, state);
    LogisticsEngineAdvanceHourBurn.BurnUnderwayFuel(shipment, fuelUnitCost, state);

    shipment.SegmentHoursRemaining--;
    if (shipment.SegmentHoursRemaining > 0)
      return;

    OnLegSegmentComplete(shipment, inventory, hubs, corridors, tryPayToll, fuelUnitCost, berthUsage, state);
  }

  private static void OnLegSegmentComplete(
    ActiveShipment shipment,
    InventoryStore inventory,
    IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    Func<FirmId, Money, bool>? tryPayToll,
    Money fuelUnitCost,
    Dictionary<TransportHubId, int> berthUsage,
    LogisticsAdvanceHourTickState state)
  {
    var arrivedCorridor = corridors[shipment.Itinerary.CorridorIds[shipment.LegIndex]];
    shipment.CurrentHubId = arrivedCorridor.To;
    shipment.LegIndex++;
    state.HubArrivals.Add((shipment, shipment.CurrentHubId));

    if (shipment.LegIndex >= shipment.Itinerary.LegCount)
    {
      LogisticsEngine.StartFinalUnload(shipment, hubs, inventory, state.Delivered);
      return;
    }

    BeginHubUnloadOrContinue(
      shipment, inventory, hubs, corridors, tryPayToll, fuelUnitCost, berthUsage, state);
  }

  private static void BeginHubUnloadOrContinue(
    ActiveShipment shipment,
    InventoryStore inventory,
    IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    Func<FirmId, Money, bool>? tryPayToll,
    Money fuelUnitCost,
    Dictionary<TransportHubId, int> berthUsage,
    LogisticsAdvanceHourTickState state)
  {
    shipment.Phase = ShipmentPhase.Unloading;
    shipment.SegmentHoursRemaining = Math.Max(0, hubs[shipment.CurrentHubId].DwellHours);
    if (shipment.SegmentHoursRemaining > 0)
      return;

    if (!state.TryEnsureFuelForNextLeg(shipment, inventory, hubs, corridors, fuelUnitCost))
    {
      LogisticsEngine.DeferAtHubForFuelOrToll(shipment, inventory, hubs, state.Delivered);
      return;
    }

    state.BeginLegOrWaitAndAccumulateTolls(shipment, corridors, hubs, berthUsage, tryPayToll);
    LogisticsEngineAdvanceHourHubStall.ResetHubStallOrDefer(shipment, inventory, hubs, state.Delivered);
  }
}