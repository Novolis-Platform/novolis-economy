using Novolis.Economy.Abstractions;
using Novolis.Economy.Core;
using Novolis.Economy.Core.Invariants;
using Novolis.Economy.Core.Production;
using Novolis.Economy.Primitives;

namespace Novolis.Economy.Models.SmallOpenRegionalTrade;

internal static class SmallOpenRegionalTradeModelAdvance
{
    public static void ValidateCommands(EconomicTickContext context)
    {
        if (context.Commands.Any(command =>
                command is PurchaseFoodCommand purchase && purchase.Quantity < 0m ||
                command is DrawWorkingCapitalCommand draw && draw.Amount < 0m))
        {
            throw new ArgumentOutOfRangeException(
                nameof(context),
                "Model commands cannot request negative quantities or balances.");
        }
    }

    public static EconomicTickResult Run(
        SmallOpenRegionalTradeModel model,
        SmallOpenRegionalTradeState state,
        EconomicTickContext context)
    {
        var authority = state.Authority with { SimulationSeed = context.Seed };
        var journalStart = authority.Journal.Count;
        SmallOpenRegionalTradeModelAdvanceProduction.Apply(model, ref authority, out var producedFood);
        var (importedFuel, exportedFood) = SmallOpenRegionalTradeModelAdvanceTrade.Apply(model, ref authority, context);
        var requestedFood = model.RequestedFood(state, context);
        var foodPrice = model.FoodPrice(authority, requestedFood);
        (authority, var soldFood) = model.SellFood(authority, requestedFood, foodPrice);
        var unmetFoodDemand = Math.Max(0m, requestedFood - soldFood);
        authority = SmallOpenRegionalTradeModelAdvancePeriod.AdvanceIfBoundary(
            model,
            authority,
            context.IsPeriodBoundary);
        var nextState = SmallOpenRegionalTradeModelAdvanceNextState.Build(
            state,
            context,
            authority,
            importedFuel,
            exportedFood,
            producedFood,
            soldFood,
            unmetFoodDemand);

        var receipts = model.CreateAdvanceReceipts(authority, journalStart, context.Tick);
        return SmallOpenRegionalTradeModelAdvanceMetrics.BuildResult(
            model,
            nextState,
            receipts,
            producedFood,
            soldFood,
            unmetFoodDemand,
            importedFuel,
            exportedFood,
            requestedFood,
            foodPrice,
            authority);
    }
}