using Novolis.Economy;
using Novolis.Economy.Accounting;
using Novolis.Economy.Logistics;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation.Phases;

internal static class TransportInventoryPhaseEvents
{
  public static void AppendLegStarts(
    SimulationContext context,
    SimulationHour hour,
    LogisticsTickResult result)
  {
    foreach (var (shipment, corridorId) in result.LegStarts)
    {
      context.State.AppendEvent(new ShipmentLegStarted(
        hour, shipment.Id.Value, shipment.FirmId, corridorId.Value));
    }
  }

  public static void AppendHubArrivals(
    SimulationContext context,
    SimulationHour hour,
    LogisticsTickResult result)
  {
    foreach (var (shipment, hubId) in result.HubArrivals)
    {
      context.State.AppendEvent(new ShipmentHubArrived(
        hour, shipment.Id.Value, shipment.FirmId, hubId.Value));
    }
  }

  public static void AppendFuelAndTolls(
    SimulationContext context,
    SimulationHour hour,
    EconomyWorld world,
    LogisticsTickResult result)
  {
    if (result.FuelBunkered.Value > 0m && world.TransportFuelProductId is { } fuelId)
    {
      var sample = result.HubArrivals.FirstOrDefault().Shipment
        ?? result.LegStarts.FirstOrDefault().Shipment
        ?? result.Delivered.FirstOrDefault();
      context.State.AppendEvent(new FuelBunkered(
        hour,
        sample?.Id.Value ?? Guid.Empty,
        sample?.FirmId ?? FirmId.From(Guid.Empty),
        fuelId,
        result.FuelBunkered));
    }

    if (result.TollsPaid.Amount > 0m)
    {
      var sample = result.LegStarts.FirstOrDefault().Shipment;
      context.State.AppendEvent(new TransportTollPaid(
        hour,
        sample?.Id.Value ?? Guid.Empty,
        sample?.FirmId ?? FirmId.From(Guid.Empty),
        result.TollsPaid));
    }
  }

  public static void PostFuelBurn(EconomyWorld world, SimulationHour hour, LogisticsTickResult result)
  {
    foreach (var (firmId, burnValue) in result.FuelBurnValueByFirm.OrderBy(kv => kv.Key.Value))
    {
      if (burnValue.Amount > 0m && world.Ledgers.TryGetValue(firmId, out var ledger))
        LedgerEngine.PostFuelBurn(ledger, burnValue, hour.Date);
    }
  }

  public static void AppendDelivered(
    SimulationContext context,
    SimulationHour hour,
    EconomyWorld world,
    LogisticsTickResult result)
  {
    foreach (var shipment in result.Delivered)
    {
      context.State.AppendEvent(new ShipmentDelivered(
        hour, shipment.Id.Value, shipment.FirmId, shipment.ProductId, shipment.Quantity));
      context.State.AppendEvent(new InventoryTransferred(
        hour, shipment.FirmId, shipment.ProductId, shipment.Quantity, "shipment-delivery"));

      if (!shipment.IsLegacy)
      {
        world.TransportStats.CargoDelivered = Quantity.From(
          world.TransportStats.CargoDelivered.Value + shipment.Quantity.Value);
        var transit = hour.HourIndex - shipment.DepartedAt.HourIndex + 1;
        world.TransportStats.TransitHoursSum += transit;
        world.TransportStats.TransitSampleCount++;
      }
    }
  }
}