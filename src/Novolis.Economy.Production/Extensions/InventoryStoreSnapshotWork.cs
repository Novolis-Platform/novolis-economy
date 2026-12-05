using Novolis.Economy;

namespace Novolis.Economy.Production.Extensions;

internal static class InventoryStoreSnapshotWork
{
    public static InventorySnapshot Build(InventoryStore store)
    {
        var byFirm = new Dictionary<FirmId, decimal>();
        var byProduct = new Dictionary<ProductId, decimal>();
        var totalQty = 0m;
        var totalCost = 0m;
        var slots = 0;

        foreach (var key in store.Keys)
        {
            slots++;
            InventoryStoreSnapshotWork.AccumulateKey(store, key, byFirm, byProduct, ref totalQty, ref totalCost);
        }

        return new InventorySnapshot(
            SlotCount: slots,
            TotalQuantity: totalQty,
            TotalBookCost: Money.From(totalCost),
            QuantityByFirm: byFirm,
            QuantityByProduct: byProduct);
    }

    private static void AccumulateKey(
        InventoryStore store,
        InventoryKey key,
        Dictionary<FirmId, decimal> byFirm,
        Dictionary<ProductId, decimal> byProduct,
        ref decimal totalQty,
        ref decimal totalCost)
    {
        var (qty, cost) = InventoryStoreSnapshotWork.SumLots(store.GetLots(key));
        totalQty += qty;
        totalCost += cost;
        byFirm[key.FirmId] = byFirm.GetValueOrDefault(key.FirmId) + qty;
        byProduct[key.ProductId] = byProduct.GetValueOrDefault(key.ProductId) + qty;
    }

    private static (decimal Qty, decimal Cost) SumLots(IReadOnlyList<ProductBatch> lots)
    {
        var qty = 0m;
        var cost = 0m;
        foreach (var lot in lots)
        {
            qty += lot.Quantity.Value;
            cost += lot.UnitCost.Amount * lot.Quantity.Value;
        }

        return (qty, cost);
    }
}