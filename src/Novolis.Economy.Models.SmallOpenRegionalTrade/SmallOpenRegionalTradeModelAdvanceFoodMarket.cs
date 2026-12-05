using Novolis.Economy.Abstractions;
using Novolis.Economy.Core;

namespace Novolis.Economy.Models.SmallOpenRegionalTrade;

internal static class SmallOpenRegionalTradeModelAdvanceFoodMarket
{
    public static FoodMarketTick Apply(
        SmallOpenRegionalTradeModel model,
        SmallOpenRegionalTradeState state,
        EconomicTickContext context,
        EconomyState authority)
    {
        var requestedFood = model.RequestedFood(state, context);
        var foodPrice = model.FoodPrice(authority, requestedFood);
        (authority, var soldFood) = model.SellFood(authority, requestedFood, foodPrice);
        var unmetFoodDemand = Math.Max(0m, requestedFood - soldFood);
        return new FoodMarketTick(requestedFood, foodPrice, soldFood, unmetFoodDemand, authority);
    }
}