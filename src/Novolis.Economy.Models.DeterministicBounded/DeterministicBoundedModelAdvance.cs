using Novolis.Economy.Abstractions;
using Novolis.Economy.Core;
using Novolis.Economy.Core.Finance;
using Novolis.Economy.Core.Holdings;
using Novolis.Economy.Core.Production;
using Novolis.Economy.Core.Transactions;
using Novolis.Economy.Primitives;

namespace Novolis.Economy.Models.DeterministicBounded;

internal static class DeterministicBoundedModelAdvance
{
    private static readonly Guid RegionGuid =
        Guid.Parse("b1000000-0000-4000-8000-000000000001");
    private static readonly Guid ProducerGuid =
        Guid.Parse("b2000000-0000-4000-8000-000000000001");
    private static readonly Guid HouseholdGuid =
        Guid.Parse("b2000000-0000-4000-8000-000000000002");
    private static readonly Guid FoodGuid =
        Guid.Parse("b3000000-0000-4000-8000-000000000001");

    public static EconomicTickResult Run(
        DeterministicBoundedModel model,
        DeterministicBoundedState state,
        EconomicTickContext context)
    {
        var authority = state.Authority with { SimulationSeed = context.Seed };
        var journalStart = authority.Journal.Count;
        var activity = authority.Activities.Values.Single();
        var runs = DeterministicBoundedModelAdvance.ApplyProduction(
            model,
            ref authority,
            activity);
        var sold = DeterministicBoundedModelAdvance.ApplyFoodSale(
            model,
            ref authority,
            out var requested);
        if (context.IsPeriodBoundary)
            authority = authority with { Period = checked(authority.Period + 1) };

        var unmet = Math.Max(0m, requested - sold);
        var next = state with
        {
            Tick = context.Tick,
            Authority = authority,
            Produced = state.Produced + runs,
            Sold = state.Sold + sold,
            UnmetDemand = state.UnmetDemand + unmet
        };

        return new EconomicTickResult(
            next,
            DeterministicBoundedModelAdvance.CreateReceipts(authority, journalStart, context.Tick),
            [
                new("food-produced", runs, "units"),
                new("food-sold", sold, "units"),
                new("food-unmet-demand", unmet, "units"),
                new(
                    "food-market-clearing-rate",
                    requested <= 0m ? 1m : sold / requested,
                    "ratio")
            ]);
    }

    private static decimal ApplyProduction(
        DeterministicBoundedModel model,
        ref EconomyState authority,
        Activity activity)
    {
        var runs = Math.Min(
            model.Specification.ProductionPerTick,
            ProductionCalculator.ActualRuns(authority, activity));
        if (runs <= 0m)
            return 0m;

        authority = ProductionCalculator.ApplyRuns(authority, activity, runs);
        authority = authority with
        {
            Flows = authority.Flows.RecordProductionQuantity(FoodAsset, runs)
        };
        return runs;
    }

    private static decimal ApplyFoodSale(
        DeterministicBoundedModel model,
        ref EconomyState authority,
        out decimal requested)
    {
        requested = model.Specification.HouseholdCount *
            model.Specification.DemandPerHouseholdPerTick;
        var available = HoldingLedger.GetQuantity(
            authority,
            Producer,
            Region,
            Food);
        var cash = CashLedger.Balance(authority, Household).Amount;
        var affordable = cash / model.Specification.FoodPrice;
        var sold = Math.Min(requested, Math.Min(available, affordable));
        if (sold <= 0m)
            return 0m;

        var amount = sold * model.Specification.FoodPrice;
        authority = EconomicTransactionEngine.Apply(
            authority,
            EconomicTransaction.Create(
                authority,
                [
                    new PositionChange(
                        EconomicIdentity.For(Producer),
                        FoodAsset,
                        -sold,
                        Region),
                    new PositionChange(
                        EconomicIdentity.For(Household),
                        FoodAsset,
                        sold,
                        Region),
                    new PositionChange(
                        EconomicIdentity.For(Household),
                        authority.MonetaryAssetId,
                        -amount,
                        null),
                    new PositionChange(
                        EconomicIdentity.For(Producer),
                        authority.MonetaryAssetId,
                        amount,
                        null)
                ],
                "bounded-food-purchase",
                "model-tick"));
        authority = authority with
        {
            Flows = authority.Flows.RecordConsumedQuantity(FoodAsset, sold)
        };
        return sold;
    }

    private static IReadOnlyList<EconomicTransitionReceipt> CreateReceipts(
        EconomyState state,
        int journalStart,
        long tick)
    {
        return state.Journal
            .Skip(journalStart)
            .Select(transaction => new EconomicTransitionReceipt(
                transaction.Id,
                transaction.Reason ?? "unspecified",
                transaction.Period ?? state.Period,
                tick,
                transaction.Effects
                    .Select(effect => effect switch
                    {
                        PositionChange change => new EconomicEffectRequest(
                            null,
                            "position-change",
                            change.Owner,
                            change.Asset,
                            change.Delta,
                            change.Region),
                        CreateClaim create => new EconomicEffectRequest(
                            create.Claim.Creditor,
                            "claim-created",
                            create.Claim.Debtor,
                            create.Claim.Principal.Asset,
                            create.Claim.Principal.Quantity),
                        SettleClaim settle => new EconomicEffectRequest(
                            null,
                            "claim-settled",
                            Asset: settle.Amount.Asset,
                            Quantity: -settle.Amount.Quantity),
                        _ => new EconomicEffectRequest(null, effect.GetType().Name)
                    })
                    .ToList()))
            .ToList();
    }

    private static RegionId Region => RegionId.From(RegionGuid);
    private static ResourceId Food => ResourceId.From(FoodGuid);
    private static EconomicAssetId FoodAsset => EconomicAssetId.From(FoodGuid);
    private static LegalEntityId Producer => LegalEntityId.From(ProducerGuid);
    private static LegalEntityId Household => LegalEntityId.From(HouseholdGuid);
}