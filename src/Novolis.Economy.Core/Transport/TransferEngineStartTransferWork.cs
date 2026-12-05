using Novolis.Economy.Core.Holdings;

namespace Novolis.Economy.Core.Transport;

internal static class TransferEngineStartTransferWork
{
    public static EconomyState Execute(
        EconomyState state,
        LegalEntityId owner,
        ResourceId resource,
        decimal quantity,
        RegionId origin,
        RegionId destination)
    {
        if (quantity <= 0m)
            return state;
        if (origin.Equals(destination))
            throw new InvalidOperationException("Origin and destination must differ.");

        if (!state.Regions.TryGetValue(origin, out var originRegion))
            throw new InvalidOperationException($"Unknown origin region {origin}.");

        var laneKey = TransferEngine.LaneKey(origin, destination);
        if (!state.Lanes.TryGetValue(laneKey, out var lane))
            throw new InvalidOperationException($"No lane {laneKey}.");

        var remainingLogistics = RegionCapacity.RemainingLogistics(state, originRegion);
        var qty = Math.Min(quantity, remainingLogistics);
        qty = Math.Min(qty, lane.CapacityPerPeriod);
        if (qty <= 0m)
            return state;

        state = HoldingLedger.Debit(state, owner, origin, resource, qty);
        return TransferEngineStartTransferWork.EnqueueTransfer(state, owner, resource, qty, origin, destination, lane);
    }

    private static EconomyState EnqueueTransfer(
        EconomyState state,
        LegalEntityId owner,
        ResourceId resource,
        decimal qty,
        RegionId origin,
        RegionId destination,
        TransportLane lane)
    {
        var transfers = new List<ResourceTransfer>(state.Transfers)
        {
            new(owner, resource, qty, origin, destination, lane.TravelPeriods)
        };
        return state with { Transfers = transfers };
    }
}