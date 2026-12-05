using Novolis.Economy;

namespace Novolis.Economy.Accounting;

/// <summary>Pure ownership + dividend helpers (claim DTO lives in Primitives).</summary>
public static class OwnershipEngine
{
  /// <summary>Upserts an absolute fraction for one owner; fails if totals would exceed 1.</summary>
  public static bool TryAssign(
    IList<OwnershipClaim> claims,
    FirmId issuer,
    FirmId owner,
    decimal fraction,
    Func<FirmId, bool> canIssueShares) =>
    OwnershipEngineAssign.TryAssign(claims, issuer, owner, fraction, canIssueShares);

  /// <summary>Moves <paramref name="fraction"/> from one owner to another on the same issuer.</summary>
  public static bool TryTransfer(
    IList<OwnershipClaim> claims,
    FirmId issuer,
    FirmId fromOwner,
    FirmId toOwner,
    decimal fraction,
    Func<FirmId, bool> canIssueShares) =>
    OwnershipEngineTransfer.TryTransfer(claims, issuer, fromOwner, toOwner, fraction, canIssueShares);

  /// <summary>
  /// Moves all claims issued by <paramref name="issuer"/> to <paramref name="newOwner"/> (merge).
  /// </summary>
  public static void TransferAllIssuerClaimsTo(
    IList<OwnershipClaim> claims,
    FirmId issuer,
    FirmId newOwner) =>
    OwnershipEngineTransferAll.TransferAllIssuerClaimsTo(claims, issuer, newOwner);

  /// <summary>
  /// Pays dividend from issuer cash to owners pro-rata. Conserves liquid.
  /// Short-pays in owner-id order when cash is insufficient for the full total.
  /// Household owners credit <paramref name="creditHouseholdBudget"/> instead of ledger cash.
  /// </summary>
  public static IReadOnlyList<(FirmId Owner, Money Amount)> TryDeclareDividend(
    IList<OwnershipClaim> claims,
    IDictionary<FirmId, FirmLedger> ledgers,
    FirmId issuer,
    Money total,
    SimulationDate date,
    Func<FirmId, bool>? isHousehold = null,
    Action<FirmId, Money>? creditHouseholdBudget = null) =>
    OwnershipEngineDividend.TryDeclareDividend(
      claims,
      ledgers,
      issuer,
      total,
      date,
      isHousehold,
      creditHouseholdBudget);

  /// <summary>Adds an ownership fraction for a buyer when totals stay ≤ 1.</summary>
  public static bool TryAddClaim(
    IList<OwnershipClaim> claims,
    FirmId issuer,
    FirmId buyer,
    decimal fraction,
    Func<FirmId, bool> canIssueShares)
  {
    if (fraction <= 0m || !canIssueShares(issuer))
    {
      return false;
    }

    var existing = claims.Where(c => c.IssuerFirmId.Equals(issuer)).Sum(c => c.Fraction);
    if (existing + fraction > 1m + 0.0000001m)
    {
      return false;
    }

    var mine = claims.FirstOrDefault(c =>
      c.IssuerFirmId.Equals(issuer) && c.OwnerFirmId.Equals(buyer));
    if (mine is null)
    {
      claims.Add(new OwnershipClaim(issuer, buyer, fraction));
    }
    else
    {
      mine.Fraction += fraction;
    }

    return true;
  }

  /// <summary>Issuer receives cash for ownership sale (equity ↑ / cash ↑).</summary>
  public static void PostOwnershipSaleProceeds(FirmLedger issuer, Money price, SimulationDate date)
  {
    if (price.Amount <= 0m)
    {
      return;
    }

    issuer.Post(AccountRole.Cash, AccountRole.Equity, price, date, "Ownership sale proceeds");
  }

  /// <summary>Issuer equity↓/cash↓; owner cash↑/equity↑.</summary>
  public static void PostDividend(
    FirmLedger issuer,
    FirmLedger owner,
    Money amount,
    SimulationDate date)
  {
    issuer.Post(AccountRole.Equity, AccountRole.Cash, amount, date, "Dividend paid");
    owner.Post(AccountRole.Cash, AccountRole.Equity, amount, date, "Dividend received");
  }

  /// <summary>Spends cash on capacity investment (burns firm liquid into equity reduction).</summary>
  public static bool TryPostCapacityInvestment(FirmLedger owner, Money cost, SimulationDate date)
  {
    if (cost.Amount <= 0m)
    {
      return true;
    }

    if (owner.Cash.Amount + 0.0000001m < cost.Amount)
    {
      return false;
    }

    owner.Post(AccountRole.Equity, AccountRole.Cash, cost, date, "Capacity investment");
    return true;
  }
}
