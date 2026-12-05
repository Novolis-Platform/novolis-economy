using Novolis.Economy.Core.Finance;
using Novolis.Economy.Core.Holdings;

namespace Novolis.Economy.Core.Invariants;

internal static class InvariantCheckerHoldings
{
    public static void Check(EconomyState state, List<InvariantViolation> list)
    {
        InvariantCheckerHoldings.CheckCompatibilityHoldings(state, list);
        InvariantCheckerHoldings.CheckPositions(state, list);
        InvariantCheckerHoldings.CheckPositionMirrors(state, list);
        InvariantCheckerHoldings.CheckTransfers(state, list);
    }

    private static void CheckCompatibilityHoldings(EconomyState state, List<InvariantViolation> list)
    {
        foreach (var holding in state.Holdings.Values)
        {
            if (holding.Quantity < -1e-9m)
            {
                list.Add(
                    new(
                        "HOLD_NEG",
                        $"Holding {holding.Owner}/{holding.RegionId}/{holding.ResourceId} negative."));
            }
        }
    }

    private static void CheckPositions(EconomyState state, List<InvariantViolation> list)
    {
        foreach (var position in PositionLedger.Snapshot(state).Values)
        {
            if (position.Quantity < -1e-9m)
                list.Add(new("POSITION_NEG", $"Position {position.Owner}/{position.Region}/{position.Asset} negative."));

            var owner = EconomicIdentity.ToLegalEntityId(position.Owner);
            if (!state.Entities.ContainsKey(owner))
                list.Add(new("POSITION_OWNER", $"Position owner {position.Owner} missing."));

            if (position.Region is { } region && !state.Regions.ContainsKey(region))
                list.Add(new("POSITION_REGION", $"Position region {region} missing."));
        }
    }

    private static void CheckPositionMirrors(EconomyState state, List<InvariantViolation> list)
    {
        var resourcePositions = PositionLedger.ResourceView(state)
            .GroupBy(holding => HoldingLedger.Key(
                holding.Owner,
                holding.RegionId,
                holding.ResourceId))
            .ToDictionary(group => group.Key, group => group.Sum(holding => holding.Quantity));
        foreach (var (key, holding) in state.Holdings)
        {
            var positionQuantity = resourcePositions.GetValueOrDefault(key);
            if (Math.Abs(positionQuantity - holding.Quantity) > 1e-9m)
            {
                list.Add(new(
                    "POSITION_MIRROR",
                    $"Resource position {key} quantity {positionQuantity} ≠ compatibility holding {holding.Quantity}."));
            }
        }
    }

    private static void CheckTransfers(EconomyState state, List<InvariantViolation> list)
    {
        foreach (var t in state.Transfers)
        {
            if (t.Quantity < -1e-9m)
                list.Add(new("XFER_NEG", $"Transfer quantity negative for {t.Owner}."));
            if (!state.Entities.ContainsKey(t.Owner))
                list.Add(new("XFER_OWNER", $"Transfer owner {t.Owner} missing."));
        }
    }
}