using Novolis.Economy;

namespace Novolis.Economy.Accounting;

internal static class OwnershipEngineDividend
{
  public static IReadOnlyList<(FirmId Owner, Money Amount)> TryDeclareDividend(
    IList<OwnershipClaim> claims,
    IDictionary<FirmId, FirmLedger> ledgers,
    FirmId issuer,
    Money total,
    SimulationDate date,
    Func<FirmId, bool>? isHousehold,
    Action<FirmId, Money>? creditHouseholdBudget)
  {
    var paid = new List<(FirmId, Money)>();
    if (!TryBeginPayout(claims, ledgers, issuer, total, out var issuerLedger, out var owners, out var pool))
      return paid;

    var fractionSum = owners.Sum(c => c.Fraction);
    if (fractionSum <= 0m)
      return paid;

    PayOwners(
      owners,
      issuerLedger,
      ledgers,
      date,
      isHousehold,
      creditHouseholdBudget,
      pool,
      fractionSum,
      paid);
    return paid;
  }

  private static bool TryBeginPayout(
    IList<OwnershipClaim> claims,
    IDictionary<FirmId, FirmLedger> ledgers,
    FirmId issuer,
    Money total,
    out FirmLedger issuerLedger,
    out List<OwnershipClaim> owners,
    out decimal pool)
  {
    issuerLedger = default!;
    owners = [];
    pool = 0m;
    if (total.Amount <= 0m || !ledgers.TryGetValue(issuer, out var ledger) || ledger.Cash.Amount <= 0m)
      return false;

    issuerLedger = ledger;

    owners = claims
      .Where(c => c.IssuerFirmId.Equals(issuer) && c.Fraction > 0m)
      .OrderBy(c => c.OwnerFirmId.Value)
      .ToList();
    if (owners.Count == 0)
      return false;

    pool = Math.Min(total.Amount, issuerLedger.Cash.Amount);
    return true;
  }

  private static void PayOwners(
    List<OwnershipClaim> owners,
    FirmLedger issuerLedger,
    IDictionary<FirmId, FirmLedger> ledgers,
    SimulationDate date,
    Func<FirmId, bool>? isHousehold,
    Action<FirmId, Money>? creditHouseholdBudget,
    decimal pool,
    decimal fractionSum,
    List<(FirmId, Money)> paid)
  {
    var remaining = pool;
    foreach (var claim in owners)
    {
      if (remaining <= 0.0000001m)
        break;

      if (!TryPayOwnerShare(
            claim,
            issuerLedger,
            ledgers,
            date,
            isHousehold,
            creditHouseholdBudget,
            remaining,
            fractionSum,
            out var money))
        continue;

      paid.Add((claim.OwnerFirmId, money));
      remaining -= money.Amount;
    }
  }

  private static bool TryPayOwnerShare(
    OwnershipClaim claim,
    FirmLedger issuerLedger,
    IDictionary<FirmId, FirmLedger> ledgers,
    SimulationDate date,
    Func<FirmId, bool>? isHousehold,
    Action<FirmId, Money>? creditHouseholdBudget,
    decimal pool,
    decimal fractionSum,
    out Money money)
  {
    money = Money.Zero;
    var share = Math.Min(pool * (claim.Fraction / fractionSum), issuerLedger.Cash.Amount);
    if (share <= 0.0000001m)
      return false;

    money = Money.From(Math.Round(share, 6, MidpointRounding.AwayFromZero));
    if (money.Amount <= 0m || issuerLedger.Cash.Amount + 0.0000001m < money.Amount)
      return false;

    return OwnershipEngineDividendPay.Post(
      claim.OwnerFirmId,
      issuerLedger,
      ledgers,
      money,
      date,
      isHousehold,
      creditHouseholdBudget);
  }
}