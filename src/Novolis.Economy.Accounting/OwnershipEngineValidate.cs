namespace Novolis.Economy.Accounting;

internal static class OwnershipEngineValidate
{
  internal static bool FractionInRange(decimal fraction) =>
    fraction >= 0m && fraction <= 1m + 0.0000001m;
}