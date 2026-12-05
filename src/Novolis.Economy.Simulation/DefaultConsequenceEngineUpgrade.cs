using System.Collections.Immutable;
using Novolis.Economy;
using Novolis.Economy.Accounting;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation;

internal static class DefaultConsequenceEngineUpgrade
{
  public static FacilityBinding? TryUpgrade(
    EconomyWorld world,
    UpgradeFacility cmd,
    SimulationHour hour,
    out string? failReason)
  {
    failReason = null;
    if (cmd.CapacityFactor <= 1m)
    {
      failReason = "factor";
      return null;
    }

    if (!world.Facilities.TryGetValue(cmd.FacilityId, out var facility))
    {
      failReason = "facility";
      return null;
    }

    if (!world.Ledgers.TryGetValue(facility.FirmId, out var ledger))
    {
      failReason = "ledger";
      return null;
    }

    if (!OwnershipEngine.TryPostCapacityInvestment(ledger, cmd.Cost, hour.Date))
    {
      failReason = "cash";
      return null;
    }

    return StoreUpgradedBinding(world, facility, cmd.CapacityFactor);
  }

  private static FacilityBinding StoreUpgradedBinding(
    EconomyWorld world,
    FacilityBinding facility,
    decimal capacityFactor)
  {
    var units = ScaleManufacturingUnits(facility.Layout.Units, capacityFactor);
    var upgraded = new FacilityBinding(
      facility.Id,
      facility.FirmId,
      facility.StorageLocation,
      facility.RetailLocation,
      facility.Layout with { Units = units },
      facility.Area);
    world.Facilities[facility.Id] = upgraded;
    return upgraded;
  }

  private static ImmutableDictionary<OperatingUnitId, OperatingUnit> ScaleManufacturingUnits(
    IReadOnlyDictionary<OperatingUnitId, OperatingUnit> source,
    decimal capacityFactor) =>
    source.ToImmutableDictionary(
      kv => kv.Key,
      kv => ScaleUnit(kv.Value, capacityFactor));

  private static OperatingUnit ScaleUnit(OperatingUnit unit, decimal capacityFactor)
  {
    if (unit.Kind is not (OperatingUnitKind.Manufacturing or OperatingUnitKind.Assembly))
      return unit;

    return unit with
    {
      Capacity = Quantity.From(
        Math.Round(unit.Capacity.Value * capacityFactor, 6, MidpointRounding.AwayFromZero)),
    };
  }
}