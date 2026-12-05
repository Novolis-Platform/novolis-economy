namespace Novolis.Economy.Core.Extensions;

internal readonly record struct RegionCapacityMetrics(
    int Households,
    int RemainingLiving,
    decimal Installed,
    decimal RemainingProd,
    decimal LogisticsLoad,
    decimal RemainingLog,
    decimal Labor,
    int Activities,
    decimal Holdings);