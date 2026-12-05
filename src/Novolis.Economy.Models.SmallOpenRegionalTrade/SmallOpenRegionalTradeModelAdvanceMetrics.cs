using Novolis.Economy.Abstractions;
using Novolis.Economy.Core;
using Novolis.Economy.Core.Finance;
using Novolis.Economy.Core.Invariants;
using Novolis.Economy.Primitives;

namespace Novolis.Economy.Models.SmallOpenRegionalTrade;

internal static class SmallOpenRegionalTradeModelAdvanceMetrics
{
    public static EconomicTickResult BuildResult(
        SmallOpenRegionalTradeModel model,
        SmallOpenRegionalTradeState nextState,
        IReadOnlyList<EconomicTransitionReceipt> receipts,
        decimal producedFood,
        decimal soldFood,
        decimal unmetFoodDemand,
        decimal importedFuel,
        decimal exportedFood,
        decimal requestedFood,
        decimal foodPrice,
        EconomyState authority)
    {
        return new EconomicTickResult(
            nextState,
            receipts,
            [
                new("food-produced", producedFood, "units"),
                new("food-sold", soldFood, "units"),
                new("food-unmet-demand", unmetFoodDemand, "units"),
                new("fuel-imported", importedFuel, "units"),
                new("food-exported", exportedFood, "units"),
                new(
                    "food-market-clearing-rate",
                    requestedFood <= 0m ? 1m : soldFood / requestedFood,
                    "ratio",
                    "Quantity sold divided by quantity requested."),
                new(
                    "food-price",
                    foodPrice,
                    "unit-of-account/unit",
                    "Transaction price used for household food purchases."),
                new(
                    "producer-debt",
                    ClaimLedger.Snapshot(authority).Values
                        .Where(claim => claim.Debtor == EconomicIdentity.For(SmallOpenRegionalTradeModel.ProducerEntity))
                        .Sum(claim => claim.Principal.Quantity),
                    "unit-of-account")
            ]);
    }
}