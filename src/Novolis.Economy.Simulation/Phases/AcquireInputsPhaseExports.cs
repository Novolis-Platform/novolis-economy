using Novolis.Economy;
using Novolis.Economy.Accounting;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation.Phases;

internal static class AcquireInputsPhaseExports
{
  public static void ProcessAll(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour)
  {
    foreach (var order in world.PendingExports.OrderBy(o => o.SellerFirmId.Value).ThenBy(o => o.ProductId.Value))
      TrySettleOne(world, context, hour, order);

    world.PendingExports.Clear();
  }

  private static bool TrySettleOne(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    PlaceExportOrder order)
  {
    if (!AcquireInputsPhaseWork.TryResolveBuyerLedger(world, order.SellerFirmId, out var ledger, out var externalLedger))
      return false;

    var key = new InventoryKey(order.SellerFirmId, order.Origin, order.ProductId);
    if (!AcquireInputsPhaseWork.TryExportQuantity(world, externalLedger, order, key, out var quantity))
      return false;

    if (!CoreInventoryBridge.TryTake(world, key, quantity, out _, out var cogs))
      return false;

    PostExportSettlement(world, context, hour, order, ledger, externalLedger, quantity, cogs);
    return true;
  }

  private static void PostExportSettlement(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    PlaceExportOrder order,
    FirmLedger ledger,
    FirmLedger? externalLedger,
    Quantity quantity,
    Money cogs)
  {
    var revenue = Money.From(order.MinUnitPrice.Amount * quantity.Value);
    LedgerEngine.PostCashSale(ledger, revenue, cogs, hour.Date);
    if (world.MonetaryClosure == MonetaryClosure.ExternalSector && externalLedger is not null)
      LedgerEngine.PostCashPurchase(externalLedger, revenue, hour.Date);
    RecordExportTrade(world, order.ProductId, revenue, quantity);
    context.State.AppendEvent(new ExportFilled(
      hour, order.SellerFirmId, order.ProductId, quantity, order.MinUnitPrice, revenue));
    context.State.AppendEvent(new InventoryTransferred(
      hour, order.SellerFirmId, order.ProductId, quantity, "exogenous-export"));
  }

  private static void RecordExportTrade(
    EconomyWorld world,
    ProductId productId,
    Money revenue,
    Quantity quantity)
  {
    world.ExternalTrade.ExportsReceived += revenue;
    world.ExternalTrade.ExportsByProduct[productId] =
      Quantity.From(
        world.ExternalTrade.ExportsByProduct.GetValueOrDefault(productId).Value +
        quantity.Value);
  }
}