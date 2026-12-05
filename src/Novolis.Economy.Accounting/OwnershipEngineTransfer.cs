using Novolis.Economy;

namespace Novolis.Economy.Accounting;

internal static class OwnershipEngineTransfer
{
  public static bool TryTransfer(
    IList<OwnershipClaim> claims,
    FirmId issuer,
    FirmId fromOwner,
    FirmId toOwner,
    decimal fraction,
    Func<FirmId, bool> canIssueShares)
  {
    if (fraction <= 0m || fromOwner.Equals(toOwner) || !canIssueShares(issuer))
      return false;

    var from = claims.FirstOrDefault(c =>
      c.IssuerFirmId.Equals(issuer) && c.OwnerFirmId.Equals(fromOwner));
    if (from is null || from.Fraction + 0.0000001m < fraction)
      return false;

    DebitFromClaim(claims, from, fraction);
    CreditToClaim(claims, issuer, toOwner, fraction);
    return true;
  }

  private static void DebitFromClaim(IList<OwnershipClaim> claims, OwnershipClaim from, decimal fraction)
  {
    from.Fraction -= fraction;
    if (from.Fraction <= 0.0000001m)
      claims.Remove(from);
  }

  private static void CreditToClaim(
    IList<OwnershipClaim> claims,
    FirmId issuer,
    FirmId toOwner,
    decimal fraction)
  {
    var to = claims.FirstOrDefault(c =>
      c.IssuerFirmId.Equals(issuer) && c.OwnerFirmId.Equals(toOwner));
    if (to is null)
      claims.Add(new OwnershipClaim(issuer, toOwner, fraction));
    else
      to.Fraction += fraction;
  }
}