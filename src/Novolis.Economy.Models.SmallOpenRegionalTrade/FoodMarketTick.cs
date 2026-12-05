using Novolis.Economy.Core;

namespace Novolis.Economy.Models.SmallOpenRegionalTrade;

internal readonly record struct FoodMarketTick(
    decimal RequestedFood,
    decimal FoodPrice,
    decimal SoldFood,
    decimal UnmetFoodDemand,
    EconomyState Authority);