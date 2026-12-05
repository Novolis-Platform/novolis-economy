using Novolis.Economy;
using Novolis.Economy.Production;

namespace Novolis.Economy.Logistics;

internal static class LogisticsEngineAdvanceHour
{
  private sealed class HourTickState
  {
    public List<ActiveShipment> Delivered { get; } = [];
    public Dictionary<FirmId, decimal> CrewByFirm { get; } = new();
    public Quantity FuelBurned { get; set; } = Quantity.Zero;
    public Money FuelBurnValue { get; set; } = Money.Zero;
    public Dictionary<FirmId, Money> FuelBurnByFirm { get; } = new();
    public Money TollsPaid { get; set; } = Money.Zero;
    public Quantity FuelBunkered { get; set; } = Quantity.Zero;
    public decimal DriveWear { get; set; }
    public List<(ActiveShipment Shipment, TransportCorridorId CorridorId)> LegStarts { get; } = [];
    public List<(ActiveShipment Shipment, TransportHubId HubId)> HubArrivals { get; } = [];

    public LogisticsTickResult ToResult() =>
      new(
        Delivered,
        CrewByFirm,
        FuelBurned,
        FuelBurnValue,
        FuelBurnByFirm,
        TollsPaid,
        FuelBunkered,
        LegStarts,
        HubArrivals,
        DriveWear);

    public bool TryEnsureFuelForNextLeg(
      ActiveShipment shipment,
      InventoryStore inventory,
      IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
      IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
      Money fuelUnitCost)
    {
      var bunker = FuelBunkered;
      var ok = LogisticsEngine.EnsureFuelForNextLeg(shipment, inventory, hubs, corridors, fuelUnitCost, ref bunker);
      FuelBunkered = bunker;
      return ok;
    }

    public void BeginLegAndAccumulateTolls(
      ActiveShipment shipment,
      IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
      Func<FirmId, Money, bool>? tryPayToll)
    {
      var tolls = TollsPaid;
      LogisticsEngine.BeginLeg(shipment, corridors, tryPayToll, ref tolls, LegStarts);
      TollsPaid = tolls;
    }

    public void BeginLegOrWaitAndAccumulateTolls(
      ActiveShipment shipment,
      IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
      IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
      Dictionary<TransportHubId, int> berthUsage,
      Func<FirmId, Money, bool>? tryPayToll)
    {
      var tolls = TollsPaid;
      LogisticsEngine.BeginLegOrWait(shipment, corridors, hubs, berthUsage, tryPayToll, ref tolls, LegStarts);
      TollsPaid = tolls;
    }
  }

  /// <summary>Ticks all shipments one hour.</summary>
  public static LogisticsTickResult AdvanceHour(
    IList<ActiveShipment> shipments,
    InventoryStore inventory,
    IReadOnlyDictionary<FreightRouteId, FreightRoute> routes,
    IReadOnlyDictionary<TransportHubId, TransportHub>? hubs = null,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor>? corridors = null,
    Dictionary<TransportHubId, int>? berthUsage = null,
    Func<FirmId, Money, bool>? tryPayToll = null,
    Money fuelUnitCost = default)
  {
    hubs ??= new Dictionary<TransportHubId, TransportHub>();
    corridors ??= new Dictionary<TransportCorridorId, TransportCorridor>();
    berthUsage ??= new Dictionary<TransportHubId, int>();
    if (fuelUnitCost.Amount <= 0m)
      fuelUnitCost = Money.From(1m);

    var state = new HourTickState();
    foreach (var shipment in shipments
               .Where(s => s.Status == ShipmentStatus.InTransit)
               .OrderBy(s => s.Id.Value))
    {
      AdvanceOneInTransitShipment(
        shipment,
        inventory,
        routes,
        hubs,
        corridors,
        berthUsage,
        tryPayToll,
        fuelUnitCost,
        state);
    }

    return state.ToResult();
  }

  private static void AdvanceOneInTransitShipment(
    ActiveShipment shipment,
    InventoryStore inventory,
    IReadOnlyDictionary<FreightRouteId, FreightRoute> routes,
    IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    Dictionary<TransportHubId, int> berthUsage,
    Func<FirmId, Money, bool>? tryPayToll,
    Money fuelUnitCost,
    HourTickState state)
  {
    shipment.CrewLaborThisTick = 0m;

    if (shipment.IsLegacy)
    {
      LogisticsEngine.AdvanceLegacy(shipment, inventory, routes, state.Delivered);
      return;
    }

    if (shipment.Vehicle is null || corridors.Count == 0 || hubs.Count == 0)
    {
      shipment.Phase = ShipmentPhase.Cancelled;
      shipment.Status = ShipmentStatus.Cancelled;
      return;
    }

    switch (shipment.Phase)
    {
      case ShipmentPhase.WaitingBerth:
        AdvanceWaitingBerth(shipment, inventory, hubs, corridors, tryPayToll, fuelUnitCost, berthUsage, state);
        break;
      case ShipmentPhase.Loading:
      case ShipmentPhase.Unloading:
        AdvanceLoadingOrUnloading(shipment, inventory, hubs, corridors, tryPayToll, fuelUnitCost, berthUsage, state);
        break;
      case ShipmentPhase.Underway:
        AdvanceUnderway(shipment, inventory, hubs, corridors, tryPayToll, fuelUnitCost, berthUsage, state);
        break;
    }
  }

  private static void AdvanceWaitingBerth(
    ActiveShipment shipment,
    InventoryStore inventory,
    IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    Func<FirmId, Money, bool>? tryPayToll,
    Money fuelUnitCost,
    Dictionary<TransportHubId, int> berthUsage,
    HourTickState state)
  {
    if (!LogisticsEngine.TryClaimBerth(shipment.CurrentHubId, hubs, berthUsage))
      return;

    if (shipment.LegIndex >= shipment.Itinerary.LegCount)
    {
      LogisticsEngine.StartFinalUnload(shipment, hubs, inventory, state.Delivered);
      return;
    }

    if (!state.TryEnsureFuelForNextLeg(shipment, inventory, hubs, corridors, fuelUnitCost))
    {
      LogisticsEngine.DeferAtHubForFuelOrToll(shipment, inventory, hubs, state.Delivered);
      return;
    }

    state.BeginLegAndAccumulateTolls(shipment, corridors, tryPayToll);
    ResetHubStallOrDefer(shipment, inventory, hubs, state.Delivered);
  }

  private static void AdvanceLoadingOrUnloading(
    ActiveShipment shipment,
    InventoryStore inventory,
    IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    Func<FirmId, Money, bool>? tryPayToll,
    Money fuelUnitCost,
    Dictionary<TransportHubId, int> berthUsage,
    HourTickState state)
  {
    if (shipment.SegmentHoursRemaining > 0)
      shipment.SegmentHoursRemaining--;

    if (shipment.SegmentHoursRemaining > 0)
      return;

    if (shipment.Phase == ShipmentPhase.Unloading && shipment.LegIndex >= shipment.Itinerary.LegCount)
    {
      LogisticsEngine.CompleteDelivery(shipment, inventory, hubs, state.Delivered);
      return;
    }

    if (shipment.LegIndex >= shipment.Itinerary.LegCount)
      return;

    if (!state.TryEnsureFuelForNextLeg(shipment, inventory, hubs, corridors, fuelUnitCost))
    {
      LogisticsEngine.DeferAtHubForFuelOrToll(shipment, inventory, hubs, state.Delivered);
      return;
    }

    state.BeginLegOrWaitAndAccumulateTolls(shipment, corridors, hubs, berthUsage, tryPayToll);
    if (shipment.Phase == ShipmentPhase.Underway)
      shipment.HubStallHours = 0;
    else if (shipment.Phase == ShipmentPhase.Loading)
      LogisticsEngine.DeferAtHubForFuelOrToll(shipment, inventory, hubs, state.Delivered);
  }

  private static void AdvanceUnderway(
    ActiveShipment shipment,
    InventoryStore inventory,
    IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    Func<FirmId, Money, bool>? tryPayToll,
    Money fuelUnitCost,
    Dictionary<TransportHubId, int> berthUsage,
    HourTickState state)
  {
    AccrueUnderwayLaborAndWear(shipment, corridors, state);
    BurnUnderwayFuel(shipment, fuelUnitCost, state);

    shipment.SegmentHoursRemaining--;
    if (shipment.SegmentHoursRemaining > 0)
      return;

    var arrivedCorridor = corridors[shipment.Itinerary.CorridorIds[shipment.LegIndex]];
    shipment.CurrentHubId = arrivedCorridor.To;
    shipment.LegIndex++;
    state.HubArrivals.Add((shipment, shipment.CurrentHubId));

    if (shipment.LegIndex >= shipment.Itinerary.LegCount)
    {
      LogisticsEngine.StartFinalUnload(shipment, hubs, inventory, state.Delivered);
      return;
    }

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
    ResetHubStallOrDefer(shipment, inventory, hubs, state.Delivered);
  }

  private static void AccrueUnderwayLaborAndWear(
    ActiveShipment shipment,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    HourTickState state)
  {
    var crew = shipment.Vehicle!.CrewLaborPerUnderwayHour;
    shipment.CrewLaborThisTick = crew;
    state.CrewByFirm[shipment.FirmId] = state.CrewByFirm.GetValueOrDefault(shipment.FirmId) + crew;

    var loadFrac = shipment.Vehicle.CargoCapacity.Value <= 0m
      ? 1m
      : shipment.Quantity.Value / shipment.Vehicle.CargoCapacity.Value;
    var legDifficulty = ResolveLegDifficulty(shipment, corridors);
    var wearTick = TransitProfiles.WearForUnderwayHour(
      shipment.TransitProfile, loadFrac, legDifficulty);
    shipment.DriveWearAccrued += wearTick;
    state.DriveWear += wearTick;
  }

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

  private static void BurnUnderwayFuel(ActiveShipment shipment, Money fuelUnitCost, HourTickState state)
  {
    if (shipment.FuelProductId is null || shipment.LegHoursTotal <= 0)
      return;

    var burnThisHour = Quantity.From(shipment.PlannedLegBurn.Value / shipment.LegHoursTotal);
    if (shipment.SegmentHoursRemaining <= 1)
    {
      var burnedSoFar = Quantity.From(
        shipment.PlannedLegBurn.Value * (shipment.LegHoursTotal - shipment.SegmentHoursRemaining) /
        shipment.LegHoursTotal);
      burnThisHour = Quantity.From(Math.Max(0m, shipment.PlannedLegBurn.Value - burnedSoFar.Value));
    }

    burnThisHour = Quantity.From(Math.Min(burnThisHour.Value, shipment.OnboardFuel.Value));
    shipment.OnboardFuel = Quantity.From(Math.Max(0m, shipment.OnboardFuel.Value - burnThisHour.Value));
    state.FuelBurned = Quantity.From(state.FuelBurned.Value + burnThisHour.Value);
    var burnValue = Money.From(burnThisHour.Value * fuelUnitCost.Amount);
    state.FuelBurnValue = Money.From(state.FuelBurnValue.Amount + burnValue.Amount);
    if (burnValue.Amount <= 0m)
      return;

    state.FuelBurnByFirm[shipment.FirmId] =
      Money.From(state.FuelBurnByFirm.GetValueOrDefault(shipment.FirmId).Amount + burnValue.Amount);
  }

  private static void ResetHubStallOrDefer(
    ActiveShipment shipment,
    InventoryStore inventory,
    IReadOnlyDictionary<TransportHubId, TransportHub> hubs,
    List<ActiveShipment> delivered)
  {
    if (shipment.Phase == ShipmentPhase.Underway)
      shipment.HubStallHours = 0;
    else if (shipment.Phase == ShipmentPhase.Loading)
      LogisticsEngine.DeferAtHubForFuelOrToll(shipment, inventory, hubs, delivered);
  }
}