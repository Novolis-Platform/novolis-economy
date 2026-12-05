using Novolis.Economy;
using Novolis.Economy.Accounting;
using Novolis.Economy.Production;

namespace Novolis.Economy.Population;

internal static class DemandEngineResolvePurchases
{
    public static void Execute(
        IReadOnlyList<CohortState> cohorts,
        IReadOnlyDictionary<(FirmId Firm, FacilityId Facility, ProductId Product), Money> retailPrices,
        IReadOnlyDictionary<FacilityId, (FirmId Firm, InventoryLocationId RetailLocation, GeographicAreaId? Area)> retailFacilities,
        IReadOnlyDictionary<ProductId, ProductDefinition> products,
        InventoryStore inventory,
        IReadOnlyDictionary<FirmId, FirmLedger> ledgers,
        SimulationHour hour,
        Action<IEconomyEvent> emit,
        decimal priceElasticity)
    {
        foreach (var cohort in cohorts.OrderBy(c => c.Definition.Id.Value))
            DemandEngineResolvePurchases.ResolveCohort(
                cohort,
                retailPrices,
                retailFacilities,
                products,
                inventory,
                ledgers,
                hour,
                emit,
                priceElasticity);
    }

    private static void ResolveCohort(
        CohortState cohort,
        IReadOnlyDictionary<(FirmId Firm, FacilityId Facility, ProductId Product), Money> retailPrices,
        IReadOnlyDictionary<FacilityId, (FirmId Firm, InventoryLocationId RetailLocation, GeographicAreaId? Area)> retailFacilities,
        IReadOnlyDictionary<ProductId, ProductDefinition> products,
        InventoryStore inventory,
        IReadOnlyDictionary<FirmId, FirmLedger> ledgers,
        SimulationHour hour,
        Action<IEconomyEvent> emit,
        decimal priceElasticity)
    {
        if (cohort.BudgetRemaining.Amount <= 0m)
            return;

        var prefs = cohort.Definition.Preferences.CategoryPreferences;
        if (prefs.IsDefaultOrEmpty || prefs.Length == 0)
            return;

        var weightSum = prefs.Sum(p => p.Weight);
        if (weightSum <= 0m)
            return;

        foreach (var pref in prefs.OrderByDescending(p => p.Weight).ThenBy(p => p.CategoryId.Value))
        {
            var share = pref.Weight / weightSum;
            var budgetForCategory = Money.From(cohort.BudgetRemaining.Amount * share);
            if (budgetForCategory.Amount <= 0m)
                continue;

            DemandEngineResolvePurchases.ResolveCategory(
                cohort,
                pref,
                budgetForCategory,
                retailPrices,
                retailFacilities,
                products,
                inventory,
                ledgers,
                hour,
                emit,
                priceElasticity);
        }
    }

    private static void ResolveCategory(
        CohortState cohort,
        CategoryPreference pref,
        Money budgetForCategory,
        IReadOnlyDictionary<(FirmId Firm, FacilityId Facility, ProductId Product), Money> retailPrices,
        IReadOnlyDictionary<FacilityId, (FirmId Firm, InventoryLocationId RetailLocation, GeographicAreaId? Area)> retailFacilities,
        IReadOnlyDictionary<ProductId, ProductDefinition> products,
        InventoryStore inventory,
        IReadOnlyDictionary<FirmId, FirmLedger> ledgers,
        SimulationHour hour,
        Action<IEconomyEvent> emit,
        decimal priceElasticity)
    {
        var offers = DemandEngineResolvePurchases.ListOffers(
            cohort,
            pref,
            retailPrices,
            retailFacilities,
            products,
            inventory);
        if (offers.Count == 0)
            return;

        var refPrice = offers[0].Price.Amount;
        foreach (var offer in offers)
        {
            if (budgetForCategory.Amount <= 0m || cohort.BudgetRemaining.Amount <= 0m)
                break;

            DemandEngineResolvePurchases.TryBuyOffer(
                cohort,
                offer,
                ref budgetForCategory,
                refPrice,
                inventory,
                ledgers,
                hour,
                emit,
                priceElasticity);
        }
    }

    private static List<RetailOffer> ListOffers(
        CohortState cohort,
        CategoryPreference pref,
        IReadOnlyDictionary<(FirmId Firm, FacilityId Facility, ProductId Product), Money> retailPrices,
        IReadOnlyDictionary<FacilityId, (FirmId Firm, InventoryLocationId RetailLocation, GeographicAreaId? Area)> retailFacilities,
        IReadOnlyDictionary<ProductId, ProductDefinition> products,
        InventoryStore inventory)
    {
        return (
            from price in retailPrices
            let productId = price.Key.Product
            where products.TryGetValue(productId, out var def) && def.Category.Equals(pref.CategoryId)
            let facility = price.Key.Facility
            where retailFacilities.ContainsKey(facility)
            let retail = retailFacilities[facility]
            where retail.Area is null || retail.Area.Equals(cohort.Definition.Area)
            let key = new InventoryKey(retail.Firm, retail.RetailLocation, productId)
            let stock = inventory.GetQuantity(key)
            where stock.Value > 0m && price.Value.Amount > 0m
            orderby price.Value.Amount, productId.Value
            select new RetailOffer(price.Key.Firm, facility, productId, price.Value, key, stock)
        ).ToList();
    }

    private static void TryBuyOffer(
        CohortState cohort,
        RetailOffer offer,
        ref Money budgetForCategory,
        decimal refPrice,
        InventoryStore inventory,
        IReadOnlyDictionary<FirmId, FirmLedger> ledgers,
        SimulationHour hour,
        Action<IEconomyEvent> emit,
        decimal priceElasticity)
    {
        var unit = offer.Price.Amount;
        var buyQty = DemandEngineResolvePurchases.BuyQuantity(budgetForCategory, offer.Stock, unit, refPrice, priceElasticity);
        if (buyQty <= 0m)
            return;

        var qty = Quantity.From(buyQty);
        if (!inventory.TryTake(offer.Key, qty, out _, out var cogs))
            return;

        var revenue = Money.From(unit * buyQty);
        cohort.BudgetRemaining -= revenue;
        budgetForCategory -= revenue;

        if (ledgers.TryGetValue(offer.Firm, out var ledger))
            LedgerEngine.PostCashSale(ledger, revenue, cogs, hour.Date);

        emit(new GoodsSold(hour, offer.Firm, offer.Facility, cohort.Definition.Id, offer.ProductId, qty, offer.Price, revenue));
        emit(new MarketTradeObserved(hour, offer.ProductId, qty, offer.Price));
    }

    private static decimal BuyQuantity(
        Money budgetForCategory,
        Quantity stock,
        decimal unitPrice,
        decimal refPrice,
        decimal priceElasticity)
    {
        var maxAffordable = Math.Floor(budgetForCategory.Amount / unitPrice * 10000m) / 10000m;
        var buyQty = Math.Min(maxAffordable, stock.Value);
        if (priceElasticity <= 0m || unitPrice <= 0m)
            return buyQty;

        var factor = (decimal)Math.Pow((double)(refPrice / unitPrice), (double)priceElasticity);
        factor = Math.Clamp(factor, 0.25m, 4m);
        return Math.Floor(buyQty * factor * 10000m) / 10000m;
    }

    private readonly record struct RetailOffer(
        FirmId Firm,
        FacilityId Facility,
        ProductId ProductId,
        Money Price,
        InventoryKey Key,
        Quantity Stock);
}