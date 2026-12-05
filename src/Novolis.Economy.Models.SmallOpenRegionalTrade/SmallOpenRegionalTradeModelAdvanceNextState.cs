using Novolis.Economy.Abstractions;
using Novolis.Economy.Core;

namespace Novolis.Economy.Models.SmallOpenRegionalTrade;

internal static class SmallOpenRegionalTradeModelAdvanceNextState
{
    public static SmallOpenRegionalTradeState Build(
        SmallOpenRegionalTradeState state,
        EconomicTickContext context,
        EconomyState authority,
        decimal importedFuel,
        decimal exportedFood,
        decimal producedFood,
        decimal soldFood,
        decimal unmetFoodDemand) =>
        state with
        {
            Tick = context.Tick,
            Authority = authority,
            ImportedFuel = state.ImportedFuel + importedFuel,
            ExportedFood = state.ExportedFood + exportedFood,
            ProducedFood = state.ProducedFood + producedFood,
            SoldFood = state.SoldFood + soldFood,
            UnmetFoodDemand = state.UnmetFoodDemand + unmetFoodDemand
        };
}