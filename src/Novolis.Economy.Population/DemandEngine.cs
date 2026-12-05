using Novolis.Economy;
using Novolis.Economy.Accounting;
using Novolis.Economy.Production;

namespace Novolis.Economy.Population;

/// <summary>Posted-price retail demand clearing.</summary>
public static class DemandEngine
{
  /// <summary>
  /// Each cohort spends remaining budget on preferred products available at retail
  /// locations with posted prices, stock-constrained.
  /// When a facility has a non-null <c>Area</c>, only cohorts in that area may buy there;
  /// facilities with null area remain globally visible.
  /// When <paramref name="priceElasticity"/> &gt; 0, buy qty is scaled by
  /// (cheapestPrice/offerPrice)^elasticity (clamped).
  /// </summary>
  public static void ResolvePurchases(
    IReadOnlyList<CohortState> cohorts,
    IReadOnlyDictionary<(FirmId Firm, FacilityId Facility, ProductId Product), Money> retailPrices,
    IReadOnlyDictionary<FacilityId, (FirmId Firm, InventoryLocationId RetailLocation, GeographicAreaId? Area)> retailFacilities,
    IReadOnlyDictionary<ProductId, ProductDefinition> products,
    InventoryStore inventory,
    IReadOnlyDictionary<FirmId, FirmLedger> ledgers,
    SimulationHour hour,
    Action<IEconomyEvent> emit,
    decimal priceElasticity = 0m) =>
    DemandEngineResolvePurchases.Execute(
      cohorts,
      retailPrices,
      retailFacilities,
      products,
      inventory,
      ledgers,
      hour,
      emit,
      priceElasticity);
}
