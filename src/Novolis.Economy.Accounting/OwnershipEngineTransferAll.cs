using Novolis.Economy;

namespace Novolis.Economy.Accounting;

internal static class OwnershipEngineTransferAll
{
  public static void TransferAllIssuerClaimsTo(
    IList<OwnershipClaim> claims,
    FirmId issuer,
    FirmId newOwner)
  {
    var issued = claims.Where(c => c.IssuerFirmId.Equals(issuer)).ToList();
    if (issued.Count == 0)
      return;

    var total = issued.Sum(c => c.Fraction);
    foreach (var c in issued)
      claims.Remove(c);

    if (total <= 0.0000001m)
      return;

    MergeIntoOwner(claims, issuer, newOwner, total);
  }

  private static void MergeIntoOwner(
    IList<OwnershipClaim> claims,
    FirmId issuer,
    FirmId newOwner,
    decimal total)
  {
    var existing = claims.FirstOrDefault(c =>
      c.IssuerFirmId.Equals(issuer) && c.OwnerFirmId.Equals(newOwner));
    if (existing is null)
      claims.Add(new OwnershipClaim(issuer, newOwner, total));
    else
      existing.Fraction = Math.Min(1m, existing.Fraction + total);
  }
}