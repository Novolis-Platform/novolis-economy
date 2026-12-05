using Novolis.Economy.Core.Holdings;
using Novolis.Economy.Core.Labor;

namespace Novolis.Economy.Core.Extensions;

internal static class EconomyStateInsightForRegionWork
{
    public static RegionInsight Build(EconomyState state, RegionId regionId)
    {
        if (!state.Regions.TryGetValue(regionId, out var region))
            throw new InvalidOperationException($"Unknown region {regionId}.");

        var metrics = EconomyStateInsightForRegionWork.Gather(state, regionId, region);
        return EconomyStateInsightForRegionWork.Assemble(regionId, region, metrics);
    }

    private static RegionCapacityMetrics Gather(EconomyState state, RegionId regionId, Region region) =>
        new(
            Households: RegionCapacity.OccupiedLiving(state, regionId),
            RemainingLiving: RegionCapacity.RemainingLiving(state, region),
            Installed: RegionCapacity.InstalledProductionSpace(state, regionId),
            RemainingProd: RegionCapacity.RemainingProduction(state, region),
            LogisticsLoad: RegionCapacity.LogisticsLoad(state, regionId),
            RemainingLog: RegionCapacity.RemainingLogistics(state, region),
            Labor: LaborSupply.Calculate(state, regionId),
            Activities: state.Activities.Values.Count(a => a.RegionId.Equals(regionId)),
            Holdings: PositionLedger.ResourceView(state)
                .Where(h => h.RegionId.Equals(regionId))
                .Sum(h => h.Quantity));

    private static RegionInsight Assemble(RegionId regionId, Region region, RegionCapacityMetrics metrics) =>
        new(
            Id: regionId,
            LivingCapacity: region.LivingCapacity,
            Households: metrics.Households,
            RemainingLiving: metrics.RemainingLiving,
            LivingUtilization: EconomyStateExtensions.Utilization(metrics.Households, region.LivingCapacity),
            ProductionCapacity: region.ProductionCapacity,
            InstalledProductionSpace: metrics.Installed,
            RemainingProduction: metrics.RemainingProd,
            ProductionUtilization: EconomyStateExtensions.Utilization(metrics.Installed, region.ProductionCapacity),
            LogisticsCapacity: region.LogisticsCapacity,
            LogisticsLoad: metrics.LogisticsLoad,
            RemainingLogistics: metrics.RemainingLog,
            LogisticsUtilization: EconomyStateExtensions.Utilization(metrics.LogisticsLoad, region.LogisticsCapacity),
            LaborSupplyHours: metrics.Labor,
            ActivityCount: metrics.Activities,
            HoldingQuantity: metrics.Holdings);

}