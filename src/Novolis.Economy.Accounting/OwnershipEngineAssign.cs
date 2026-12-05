using Novolis.Economy;

namespace Novolis.Economy.Accounting;

internal static class OwnershipEngineAssign
{
  public static bool TryAssign(
    IList<OwnershipClaim> claims,
    FirmId issuer,
    FirmId owner,
    decimal fraction,
    Func<FirmId, bool> canIssueShares)
  {
    if (!OwnershipEngineValidate.FractionInRange(fraction) || !canIssueShares(issuer))
      return false;

    var existing = claims.Where(c => c.IssuerFirmId.Equals(issuer)).ToList();
    var others = existing.Where(c => !c.OwnerFirmId.Equals(owner)).Sum(c => c.Fraction);
    if (others + fraction > 1m + 0.0000001m)
      return false;

    return UpsertOwnerFraction(claims, issuer, owner, fraction, existing);
  }

  private static bool UpsertOwnerFraction(
    IList<OwnershipClaim> claims,
    FirmId issuer,
    FirmId owner,
    decimal fraction,
    List<OwnershipClaim> existing)
  {
    var mine = existing.FirstOrDefault(c => c.OwnerFirmId.Equals(owner));
    if (fraction <= 0.0000001m)
    {
      if (mine is not null)
        claims.Remove(mine);
      return true;
    }

    if (mine is null)
      claims.Add(new OwnershipClaim(issuer, owner, fraction));
    else
      mine.Fraction = fraction;

    return true;
  }
}