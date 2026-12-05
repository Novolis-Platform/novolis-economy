using Novolis.Economy;

namespace Novolis.Economy.Production;

/// <summary>Converts planned production into output batches using recipe inputs.</summary>
public static class ProductionEngine
{
  /// <summary>
  /// Attempts to produce up to <paramref name="plannedUnits"/> of <paramref name="product"/>,
  /// limited by inputs, capacity, labor, and productivity.
  /// </summary>
  public static Quantity TryProduce(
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
    out Money unitCost) =>
    ProductionEngineTryProduce.Execute(
      product,
      inventory,
      firmId,
      storageLocation,
      plannedUnits,
      manufacturingCapacity,
      laborHours,
      laborHoursPerUnit,
      productivity,
      producedAt,
      out unitCost);

  /// <summary>Removes expired lots when shelf life is configured.</summary>
  public static List<(InventoryKey Key, Quantity Qty, Money Cost)> ApplySpoilage(
    InventoryStore inventory,
    IReadOnlyDictionary<ProductId, ProductDefinition> products,
    SimulationHour now)
  {
    var spoiled = new List<(InventoryKey, Quantity, Money)>();
    foreach (var key in inventory.Keys.ToList())
    {
      if (!products.TryGetValue(key.ProductId, out var def) || def.ShelfLife is null)
      {
        continue;
      }

      var life = def.ShelfLife.Value.Hours;
      var lots = inventory.GetLots(key).ToList();
      inventory.TryTake(key, inventory.GetQuantity(key), out _, out _); // clear
      foreach (var lot in lots)
      {
        var age = now.HourIndex - (long)lot.ProducedAt.DayIndex * SimulationHour.HoursPerDay;
        if (age >= life)
        {
          spoiled.Add((key, lot.Quantity, Money.From(lot.UnitCost.Amount * lot.Quantity.Value)));
        }
        else
        {
          inventory.Add(key, lot);
        }
      }
    }

    return spoiled;
  }
}
