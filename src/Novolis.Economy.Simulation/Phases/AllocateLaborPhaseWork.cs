using Novolis.Economy;
using Novolis.Economy.Accounting;
using Novolis.Economy.Logistics;

namespace Novolis.Economy.Simulation.Phases;

internal static class AllocateLaborPhaseWork
{
  public static void Run(SimulationContext context)
  {
    var world = context.State.World;
    world.AllocatedLaborHours.Clear();
    var crewDemand = BuildCrewDemand(world);

    if (world.RegionLaborPoolsActive)
      AllocateLaborRegionPools.Apply(world);

    AllocateFirmLabor(world, context, crewDemand);
  }

  private static Dictionary<FirmId, decimal> BuildCrewDemand(EconomyWorld world)
  {
    var crewDemand = new Dictionary<FirmId, decimal>();
    foreach (var shipment in world.Shipments.Where(s =>
               !s.IsLegacy && s.Phase == ShipmentPhase.Underway && s.Vehicle is not null))
    {
      var hours = shipment.Vehicle!.CrewLaborPerUnderwayHour;
      crewDemand[shipment.FirmId] = crewDemand.GetValueOrDefault(shipment.FirmId) + hours;
    }

    return crewDemand;
  }

  private static void AllocateFirmLabor(
    EconomyWorld world,
    SimulationContext context,
    Dictionary<FirmId, decimal> crewDemand)
  {
    foreach (var (firmId, available) in world.AvailableLaborHours.OrderBy(kv => kv.Key.Value))
    {
      if (world.IsHousehold(firmId))
        continue;

      AllocateLaborPhaseFirmPay.AllocateOneFirm(
        world,
        context,
        firmId,
        available,
        crewDemand.GetValueOrDefault(firmId));
    }
  }
}