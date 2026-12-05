using Novolis.Economy.Core;
using Novolis.Economy.Core.Finance;
using Novolis.Economy.Core.Invariants;
using Novolis.Economy.Core.Transactions;
using Novolis.Economy.Primitives;

namespace Novolis.Economy.Models.SmallOpenRegionalTrade;

internal static class SmallOpenRegionalTradeModelAccruePeriodInterest
{
    public static EconomyState Apply(SmallOpenRegionalTradeModel model, EconomyState state)
    {
        var claims = ClaimLedger.Snapshot(state).Values
            .Where(claim =>
                claim.Debtor == EconomicIdentity.For(SmallOpenRegionalTradeModel.ProducerEntity) &&
                claim.Status is LoanStatus.Performing or LoanStatus.Delinquent &&
                claim.InterestRatePerPeriod > 0m)
            .OrderBy(claim => claim.Id.Value)
            .ToList();

        foreach (var claim in claims)
            state = SmallOpenRegionalTradeModelAccruePeriodInterest.AccrueClaim(model, state, claim);

        return state;
    }

    private static EconomyState AccrueClaim(
        SmallOpenRegionalTradeModel model,
        EconomyState state,
        FinancialClaim claim)
    {
        var interestBase =
            model.Specification.InterestConvention ==
            InterestConvention.SimplePerPeriod
                ? (claim.OriginalPrincipal?.Quantity ??
                   claim.Principal.Quantity)
                : claim.Principal.Quantity;
        var interest = interestBase * claim.InterestRatePerPeriod;
        if (interest <= 0m)
            return state;

        var nextRemainingPeriods = Math.Max(0, claim.RemainingPeriods - 1);
        var (nextStatus, nextPrincipal) = SmallOpenRegionalTradeModelAccruePeriodInterest.ResolveMaturity(
            model,
            claim,
            nextRemainingPeriods,
            claim.Principal.Quantity + interest);

        return SmallOpenRegionalTradeModel.ApplyTransaction(
            state,
            "working-capital-interest-accrual",
            [
                new CreateClaim(claim with
                {
                    Principal = new AssetAmount(
                        claim.Principal.Asset,
                        nextPrincipal),
                    AccruedInterest = claim.AccruedInterest + interest,
                    OriginalPrincipal = claim.OriginalPrincipal ??
                        claim.Principal,
                    RemainingPeriods = nextRemainingPeriods,
                    Status = nextStatus
                })
            ]);
    }

    private static (LoanStatus Status, decimal Principal) ResolveMaturity(
        SmallOpenRegionalTradeModel model,
        FinancialClaim claim,
        int nextRemainingPeriods,
        decimal accruedPrincipal)
    {
        if (nextRemainingPeriods != 0)
            return (claim.Status, accruedPrincipal);

        return model.Specification.DefaultResolution switch
        {
            DefaultResolution.MarkDefaultAtMaturity => (LoanStatus.Defaulted, accruedPrincipal),
            DefaultResolution.WriteOffAtMaturity => (LoanStatus.Defaulted, 0m),
            _ => (claim.Status, accruedPrincipal)
        };
    }
}