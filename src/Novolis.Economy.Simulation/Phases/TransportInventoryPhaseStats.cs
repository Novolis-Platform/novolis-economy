using Novolis.Economy;
using Novolis.Economy.Logistics;

namespace Novolis.Economy.Simulation.Phases;

internal static class TransportInventoryPhaseStats
{
  public static void Apply(EconomyWorld world, LogisticsTickResult result)
  {
    ApplyFuel(world, result);
    ApplyOperations(world, result);
  }

  private static void ApplyFuel(EconomyWorld world, LogisticsTickResult result)
  {
    world.TransportStats.FuelBurned = Quantity.From(
      world.TransportStats.FuelBurned.Value + result.FuelBurned.Value);
    world.TransportStats.FuelBurnValue = Money.From(
      world.TransportStats.FuelBurnValue.Amount + result.FuelBurnValue.Amount);
    world.TransportStats.FuelBunkered = Quantity.From(
      world.TransportStats.FuelBunkered.Value + result.FuelBunkered.Value);
    world.TransportStats.TollsPaid = Money.From(
      world.TransportStats.TollsPaid.Amount + result.TollsPaid.Amount);
  }

  private static void ApplyOperations(EconomyWorld world, LogisticsTickResult result)
  {
    world.TransportStats.CrewLaborHours += result.CrewLaborByFirm.Values.Sum();
    world.TransportStats.DriveWearAccumulated += result.DriveWear;
  }
}