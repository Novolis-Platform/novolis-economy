using Novolis.Economy;
using Novolis.Economy.Accounting;
using Novolis.Economy.Logistics;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation.Phases;

internal static class AcquireInputsPhaseWork
{
  public static void EnqueueRecurringIfPeriodStart(EconomyWorld world, SimulationHour hour)
  {
    if (world.Policy.PeriodHours <= 0 || hour.HourIndex % world.Policy.PeriodHours != 0)
      return;

    world.PendingProcurement.AddRange(world.RecurringProcurement);
    world.PendingExports.AddRange(world.RecurringExports);
  }

  public static void ProcessProcurementOrders(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour)
  {
    foreach (var order in world.PendingProcurement.OrderBy(o => o.BuyerFirmId.Value).ThenBy(o => o.ProductId.Value))
    {
      if (!TryResolveBuyerLedger(world, order.BuyerFirmId, out var ledger, out var externalLedger))
        continue;

      if (!TryAffordableQuantity(order, ledger, out var quantity))
        continue;

      if (!TryAcceptProcurement(world, order, quantity, hour, out var accepted))
        continue;

      var spend = Money.From(order.MaxUnitPrice.Amount * accepted.Value);
      LedgerEngine.PostCashPurchase(ledger, spend, hour.Date);
      PostExternalSectorSale(world, externalLedger, spend, hour);
      RecordImport(world, order.ProductId, spend, accepted);
      context.State.AppendEvent(new ProcurementFilled(
        hour, order.BuyerFirmId, order.ProductId, accepted, order.MaxUnitPrice));
      context.State.AppendEvent(new InventoryTransferred(
        hour, order.BuyerFirmId, order.ProductId, accepted, "exogenous-procurement"));
    }

    world.PendingProcurement.Clear();
  }

  public static void ProcessExportOrders(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour)
  {
    foreach (var order in world.PendingExports.OrderBy(o => o.SellerFirmId.Value).ThenBy(o => o.ProductId.Value))
    {
      if (!TryResolveBuyerLedger(world, order.SellerFirmId, out var ledger, out var externalLedger))
        continue;

      var key = new InventoryKey(order.SellerFirmId, order.Origin, order.ProductId);
      if (!TryExportQuantity(world, externalLedger, order, key, out var quantity))
        continue;

      if (!CoreInventoryBridge.TryTake(world, key, quantity, out _, out var cogs))
        continue;

      var revenue = Money.From(order.MinUnitPrice.Amount * quantity.Value);
      LedgerEngine.PostCashSale(ledger, revenue, cogs, hour.Date);
      if (world.MonetaryClosure == MonetaryClosure.ExternalSector && externalLedger is not null)
        LedgerEngine.PostCashPurchase(externalLedger, revenue, hour.Date);
      world.ExternalTrade.ExportsReceived += revenue;
      world.ExternalTrade.ExportsByProduct[order.ProductId] =
        Quantity.From(
          world.ExternalTrade.ExportsByProduct.GetValueOrDefault(order.ProductId).Value +
          quantity.Value);
      context.State.AppendEvent(new ExportFilled(
        hour, order.SellerFirmId, order.ProductId, quantity, order.MinUnitPrice, revenue));
      context.State.AppendEvent(new InventoryTransferred(
        hour, order.SellerFirmId, order.ProductId, quantity, "exogenous-export"));
    }

    world.PendingExports.Clear();
  }

  private static bool TryResolveBuyerLedger(
    EconomyWorld world,
    FirmId firmId,
    out FirmLedger ledger,
    out FirmLedger? externalLedger)
  {
    externalLedger = world.ExternalSectorFirmId is { } externalId
      ? world.Ledgers.GetValueOrDefault(externalId)
      : null;
    if (!world.Ledgers.TryGetValue(firmId, out ledger!) || !AcquireInputsPhase.CanSettleExternalOrder(world, externalLedger))
    {
      ledger = null!;
      return false;
    }

    return true;
  }

  private static bool TryAffordableQuantity(
    PlaceProcurementOrder order,
    FirmLedger ledger,
    out Quantity quantity)
  {
    var affordable = order.MaxUnitPrice.Amount <= 0m
      ? 0m
      : Math.Floor(ledger.Cash.Amount / order.MaxUnitPrice.Amount * 10000m) / 10000m;
    var qty = Math.Min(order.Quantity.Value, affordable);
    if (qty <= 0m)
    {
      quantity = default;
      return false;
    }

    quantity = Quantity.From(qty);
    return true;
  }

  private static bool TryAcceptProcurement(
    EconomyWorld world,
    PlaceProcurementOrder order,
    Quantity quantity,
    SimulationHour hour,
    out Quantity accepted)
  {
    accepted = CoreInventoryBridge.Add(
      world,
      new InventoryKey(order.BuyerFirmId, order.Destination, order.ProductId),
      new ProductBatch(
        order.ProductId,
        quantity,
        new ProductQuality(100m),
        order.MaxUnitPrice,
        hour.Date,
        BrandId: null));
    return accepted.Value > 0m;
  }

  private static void PostExternalSectorSale(
    EconomyWorld world,
    FirmLedger? externalLedger,
    Money spend,
    SimulationHour hour)
  {
    if (world.MonetaryClosure == MonetaryClosure.ExternalSector && externalLedger is not null)
      LedgerEngine.PostCashSale(externalLedger, spend, Money.Zero, hour.Date);
  }

  private static void RecordImport(
    EconomyWorld world,
    ProductId productId,
    Money spend,
    Quantity accepted)
  {
    world.ExternalTrade.ImportsPaid += spend;
    world.ExternalTrade.ImportsByProduct[productId] =
      Quantity.From(
        world.ExternalTrade.ImportsByProduct.GetValueOrDefault(productId).Value +
        accepted.Value);
  }

  private static bool TryExportQuantity(
    EconomyWorld world,
    FirmLedger? externalLedger,
    PlaceExportOrder order,
    InventoryKey key,
    out Quantity quantity)
  {
      if (!AcquireInputsPhase.CanSettleExternalOrder(world, externalLedger))
    {
      quantity = default;
      return false;
    }

    var onHand = world.Inventory.GetQuantity(key);
    var qty = Math.Min(order.Quantity.Value, onHand.Value);
    if (externalLedger is not null && order.MinUnitPrice.Amount > 0m)
      qty = Math.Min(qty, externalLedger.Cash.Amount / order.MinUnitPrice.Amount);
    if (qty <= 0m || order.MinUnitPrice.Amount < 0m)
    {
      quantity = default;
      return false;
    }

    quantity = Quantity.From(qty);
    return true;
  }

  public static void ProcessRouteShipments(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour)
  {
    foreach (var cmd in world.PendingShipments.OrderBy(s => s.FirmId.Value).ThenBy(s => s.ProductId.Value))
    {
      if (!world.Routes.TryGetValue(cmd.RouteId, out var route))
        continue;

      var inventoryBefore = CoreInventoryBridge.Snapshot(world);
      var shipment = LogisticsEngine.TryDepart(
        world.Inventory, cmd.FirmId, route, cmd.ProductId, cmd.Quantity, hour, out _);
      CoreInventoryBridge.ReconcileChanges(world, inventoryBefore);
      if (shipment is null)
        continue;

      world.Shipments.Add(shipment);
      context.State.AppendEvent(new ShipmentDeparted(
        hour, shipment.Id.Value, cmd.FirmId, cmd.ProductId, cmd.Quantity));
    }

    world.PendingShipments.Clear();
  }

  public static void ProcessPlanShipments(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour)
  {
    foreach (var cmd in world.PendingPlanShipments.OrderBy(s => s.FirmId.Value).ThenBy(s => s.ProductId.Value))
    {
      if (!TryDepartPlannedCargo(world, context, hour, cmd, out var shipment))
        continue;

      world.Shipments.Add(shipment);
      context.State.AppendEvent(new ShipmentDeparted(
        hour, shipment.Id.Value, cmd.FirmId, cmd.ProductId, cmd.Quantity));
    }

    world.PendingPlanShipments.Clear();
  }

  public static void ProcessPlanRepositions(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour)
  {
    var emptyHold = LogisticsProductIds.EmptyHold;
    foreach (var cmd in world.PendingPlanRepositions.OrderBy(s => s.FirmId.Value))
    {
      if (!TryDepartPlannedCargo(world, context, hour, cmd, out var shipment, emptyHold, Quantity.Zero))
        continue;

      world.Shipments.Add(shipment);
      context.State.AppendEvent(new ShipmentDeparted(
        hour, shipment.Id.Value, cmd.FirmId, emptyHold, Quantity.Zero));
    }

    world.PendingPlanRepositions.Clear();
  }

  private static bool TryDepartPlannedCargo(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    PlanShipment cmd,
    out ActiveShipment shipment)
  {
    return TryDepartPlannedCargo(
      world, context, hour, cmd.FirmId, cmd.OriginHubId, cmd.DestinationHubId,
      cmd.VehicleClassId, cmd.TransitProfileCode, cmd.ProductId, cmd.Quantity, out shipment);
  }

  private static bool TryDepartPlannedCargo(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    PlanReposition cmd,
    out ActiveShipment shipment,
    ProductId productId,
    Quantity quantity)
  {
    return TryDepartPlannedCargo(
      world, context, hour, cmd.FirmId, cmd.OriginHubId, cmd.DestinationHubId,
      cmd.VehicleClassId, cmd.TransitProfileCode, productId, quantity, out shipment);
  }

  private static bool TryDepartPlannedCargo(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    FirmId firmId,
    Guid originHubId,
    Guid destinationHubId,
    Guid vehicleClassId,
    int transitProfileCode,
    ProductId productId,
    Quantity quantity,
    out ActiveShipment shipment)
  {
    shipment = null!;
    if (!TryResolvePlannedVehicle(world, context, hour, firmId, originHubId, destinationHubId, vehicleClassId, productId,
          out var origin, out var vehicle, out var originId, out var destId))
      return false;

    if (!TryPlanItinerary(world, context, hour, firmId, productId, quantity, vehicle, originId, destId, transitProfileCode,
          out var itinerary))
      return false;

    return TryDepartPlannedItinerary(
      world, context, hour, firmId, origin, vehicle, itinerary, productId, quantity, transitProfileCode, out shipment);
  }

  private static bool TryResolvePlannedVehicle(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    FirmId firmId,
    Guid originHubId,
    Guid destinationHubId,
    Guid vehicleClassId,
    ProductId productId,
    out TransportHub origin,
    out VehicleClass vehicle,
    out TransportHubId originId,
    out TransportHubId destId)
  {
    originId = TransportHubId.From(originHubId);
    destId = TransportHubId.From(destinationHubId);
    var vehicleId = VehicleClassId.From(vehicleClassId);
    origin = null!;
    vehicle = null!;
    if (world.Hubs.TryGetValue(originId, out origin!) &&
        world.Hubs.ContainsKey(destId) &&
        world.VehicleClasses.TryGetValue(vehicleId, out vehicle!))
      return true;

    world.TransportStats.FailedPlans++;
    context.State.AppendEvent(new ShipmentPlanFailed(hour, firmId, productId, "unknown-hub-or-vehicle"));
    return false;
  }

  private static bool TryPlanItinerary(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    FirmId firmId,
    ProductId productId,
    Quantity quantity,
    VehicleClass vehicle,
    TransportHubId originId,
    TransportHubId destId,
    int transitProfileCode,
    out Itinerary itinerary)
  {
    if (ItineraryPlanner.TryPlan(
          originId,
          destId,
          quantity,
          vehicle,
          world.Corridors,
          out itinerary,
          TransitProfiles.FromCode(transitProfileCode)))
      return true;

    world.TransportStats.FailedPlans++;
    context.State.AppendEvent(new ShipmentPlanFailed(hour, firmId, productId, "no-feasible-path"));
    itinerary = Itinerary.Empty;
    return false;
  }

  private static bool TryDepartPlannedItinerary(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    FirmId firmId,
    TransportHub origin,
    VehicleClass vehicle,
    Itinerary itinerary,
    ProductId productId,
    Quantity quantity,
    int transitProfileCode,
    out ActiveShipment shipment)
  {
    shipment = null!;
    var inventoryBefore = CoreInventoryBridge.Snapshot(world);
    var departed = LogisticsEngine.TryDepartItinerary(
      world.Inventory,
      firmId,
      origin,
      itinerary,
      vehicle,
      productId,
      quantity,
      world.TransportFuelProductId,
      hour,
      world.Corridors,
      out _,
      out var failReason,
      TransitProfiles.FromCode(transitProfileCode));
    CoreInventoryBridge.ReconcileChanges(world, inventoryBefore);
    if (departed is not null)
    {
      shipment = departed;
      return true;
    }

    world.TransportStats.FailedPlans++;
    context.State.AppendEvent(new ShipmentPlanFailed(
      hour, firmId, productId, failReason ?? "depart-failed"));
    return false;
  }
}