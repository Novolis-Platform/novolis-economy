using Novolis.Economy;
using Novolis.Economy.Production;

namespace Novolis.Economy.Logistics;

internal sealed class LogisticsAdvanceHourTickState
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