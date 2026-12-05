using Novolis.Economy.Core;

namespace Novolis.Economy.Models.SmallOpenRegionalTrade;

internal static class SmallOpenRegionalTradeModelAdvancePeriod
{
    public static EconomyState AdvanceIfBoundary(
        SmallOpenRegionalTradeModel model,
        EconomyState authority,
        bool isPeriodBoundary)
    {
        if (!isPeriodBoundary)
            return authority;

        authority = model.AccruePeriodInterest(authority);
        return authority with { Period = checked(authority.Period + 1) };
    }
}