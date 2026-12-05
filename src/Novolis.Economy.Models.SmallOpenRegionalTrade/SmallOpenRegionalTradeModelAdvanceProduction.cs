using Novolis.Economy.Core;
using Novolis.Economy.Core.Production;
using Novolis.Economy.Primitives;

namespace Novolis.Economy.Models.SmallOpenRegionalTrade;

internal static class SmallOpenRegionalTradeModelAdvanceProduction
{
    private static readonly Guid FoodGuid =
        Guid.Parse("2d2e2f30-0000-4000-8000-000000000001");

    public static void Apply(
        SmallOpenRegionalTradeModel model,
        ref EconomyState authority,
        out decimal producedFood)
    {
        producedFood = 0m;
        foreach (var activity in authority.Activities.Values
                     .OrderBy(activity => activity.Id.Value))
        {
            authority = SmallOpenRegionalTradeModelAdvanceProduction.ApplyActivity(
                model,
                authority,
                activity,
                ref producedFood);
        }
    }

    private static EconomyState ApplyActivity(
        SmallOpenRegionalTradeModel model,
        EconomyState authority,
        Activity activity,
        ref decimal producedFood)
    {
        var runs = ProductionCalculator.ActualRuns(authority, activity);
        if (runs <= 0m)
            return authority;

        authority = ProductionCalculator.ApplyRuns(authority, activity, runs);
        var output = activity.Recipe.Outputs
            .Where(output => output.ResourceId.Equals(FoodResource))
            .Sum(output => output.Quantity * runs);
        producedFood += output;
        return authority with
        {
            Flows = authority.Flows.RecordProductionQuantity(FoodAsset, output)
        };
    }

    private static ResourceId FoodResource => ResourceId.From(FoodGuid);
    private static EconomicAssetId FoodAsset => EconomicAssetId.From(FoodGuid);
}