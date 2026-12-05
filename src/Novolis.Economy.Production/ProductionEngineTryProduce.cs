using Novolis.Economy;

namespace Novolis.Economy.Production;

internal static class ProductionEngineTryProduce
{
    public static Quantity Execute(
        ProductDefinition product,
        InventoryStore inventory,
        FirmId firmId,
        InventoryLocationId storageLocation,
        Quantity plannedUnits,
        Quantity manufacturingCapacity,
        decimal laborHours,
        decimal laborHoursPerUnit,
        decimal productivity,
        SimulationDate producedAt,
        out Money unitCost)
    {
        unitCost = Money.Zero;
        if (plannedUnits.Value <= 0m)
            return Quantity.Zero;

        var producible = ProductionEngineTryProduce.CapAfterPlanAndInputs(
            product,
            inventory,
            firmId,
            storageLocation,
            plannedUnits,
            manufacturingCapacity,
            laborHours,
            laborHoursPerUnit,
            productivity);
        if (producible <= 0m)
            return Quantity.Zero;

        if (!ProductionEngineTryProduce.TryConsumeInputs(
                product,
                inventory,
                firmId,
                storageLocation,
                producible,
                out var totalInputCost))
            return Quantity.Zero;

        unitCost = Money.From(totalInputCost / producible);
        var outputQty = Quantity.From(producible);
        inventory.Add(
            new InventoryKey(firmId, storageLocation, product.Id),
            new ProductBatch(
                product.Id,
                outputQty,
                new ProductQuality(100m),
                unitCost,
                producedAt,
                BrandId: null));
        return outputQty;
    }

    private static decimal CapAfterPlanAndInputs(
        ProductDefinition product,
        InventoryStore inventory,
        FirmId firmId,
        InventoryLocationId storageLocation,
        Quantity plannedUnits,
        Quantity manufacturingCapacity,
        decimal laborHours,
        decimal laborHoursPerUnit,
        decimal productivity)
    {
        var maxByPlan = ProductionEngineTryProduce.CapAfterPlan(
            plannedUnits,
            manufacturingCapacity,
            laborHours,
            laborHoursPerUnit,
            productivity);
        if (maxByPlan <= 0m)
            return 0m;

        return ProductionEngineTryProduce.CapByInputs(
            product,
            inventory,
            firmId,
            storageLocation,
            maxByPlan);
    }

    private static decimal CapAfterPlan(
        Quantity plannedUnits,
        Quantity manufacturingCapacity,
        decimal laborHours,
        decimal laborHoursPerUnit,
        decimal productivity)
    {
        var capacityLimit = manufacturingCapacity.Value;
        var laborLimit = laborHoursPerUnit <= 0m
            ? plannedUnits.Value
            : laborHours / laborHoursPerUnit;
        var maxByPlan = Math.Min(plannedUnits.Value, capacityLimit);
        maxByPlan = Math.Min(maxByPlan, laborLimit) * Math.Max(0.01m, productivity);
        return Math.Floor(maxByPlan * 10000m) / 10000m;
    }

    private static decimal CapByInputs(
        ProductDefinition product,
        InventoryStore inventory,
        FirmId firmId,
        InventoryLocationId storageLocation,
        decimal maxByPlan)
    {
        var producible = maxByPlan;
        foreach (var input in product.Inputs)
        {
            var available = inventory.GetQuantity(new InventoryKey(firmId, storageLocation, input.ProductId));
            var neededPer = input.QuantityPerOutput.Value;
            if (neededPer <= 0m)
                continue;

            producible = Math.Min(producible, available.Value / neededPer);
        }

        return Math.Floor(producible * 10000m) / 10000m;
    }

    private static bool TryConsumeInputs(
        ProductDefinition product,
        InventoryStore inventory,
        FirmId firmId,
        InventoryLocationId storageLocation,
        decimal producible,
        out decimal totalInputCost)
    {
        totalInputCost = 0m;
        foreach (var input in product.Inputs)
        {
            var need = Quantity.From(input.QuantityPerOutput.Value * producible);
            var key = new InventoryKey(firmId, storageLocation, input.ProductId);
            if (!inventory.TryTake(key, need, out _, out var cost))
                return false;

            totalInputCost += cost.Amount;
        }

        return true;
    }
}