using Novolis.Economy;
using Novolis.Economy.Accounting;
using Novolis.Economy.Logistics;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation.Phases;

internal static class TransportInventoryPhaseWork
{
  public static void Run(SimulationContext context)
  {
    var world = context.State.World;
    var hour = context.State.Clock;
    var berthUsage = new Dictionary<TransportHubId, int>();

    var inventoryBefore = CoreInventoryBridge.Snapshot(world);
    var result = LogisticsEngine.AdvanceHour(
      world.Shipments,
      world.Inventory,
      world.Routes,
      world.Hubs,
      world.Corridors,
      berthUsage,
      (firmId, toll) => TryPayToll(world, firmId, toll, hour),
      world.TransportFuelUnitCost);
    CoreInventoryBridge.ReconcileChanges(world, inventoryBefore);

    TransportInventoryPhaseEvents.AppendLegStarts(context, hour, result);
    TransportInventoryPhaseEvents.AppendHubArrivals(context, hour, result);
    TransportInventoryPhaseEvents.AppendFuelAndTolls(context, hour, world, result);
    TransportInventoryPhaseEvents.PostFuelBurn(world, hour, result);
    TransportInventoryPhaseStats.Apply(world, result);
    TransportInventoryPhaseEvents.AppendDelivered(context, hour, world, result);

    world.Shipments.RemoveAll(s =>
      s.Status is ShipmentStatus.Delivered or ShipmentStatus.Cancelled ||
      s.Phase is ShipmentPhase.Delivered or ShipmentPhase.Cancelled);
  }

  private static bool TryPayToll(EconomyWorld world, FirmId firmId, Money toll, SimulationHour hour)
  {
    if (!world.Ledgers.TryGetValue(firmId, out var ledger))
      return false;

    if (!LedgerEngine.TryPostToll(ledger, toll, hour.Date))
      return false;

    var beneficiary = world.Policy.TollBeneficiaryFirmId;
    if (beneficiary is { } treasuryId
        && treasuryId != firmId
        && toll.Amount > 0m
        && world.Ledgers.TryGetValue(treasuryId, out var treasury))
    {
      treasury.Post(
        AccountRole.Cash,
        AccountRole.Revenue,
        toll,
        hour.Date,
        "Corridor toll");
    }

    return true;
  }
}