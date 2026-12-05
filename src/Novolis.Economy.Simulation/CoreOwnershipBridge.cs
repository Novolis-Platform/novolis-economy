using Novolis.Economy.Accounting;
using Novolis.Economy.Core;
using Novolis.Economy.Core.Finance;

namespace Novolis.Economy.Simulation;

/// <summary>
/// Projects operational ownership claims into Core share holdings. Core is
/// authoritative for the economic ownership representation.
/// </summary>
public static class CoreOwnershipBridge
{
  /// <summary>Rebuild Core's common share class for one issuer.</summary>
  public static void SyncIssuer(EconomyWorld world, FirmId issuer) =>
    CoreOwnershipBridgeSync.SyncIssuer(world, issuer);

  /// <summary>
  /// Reads the Core share book as the ownership input for operational
  /// behaviors that still accept Accounting compatibility DTOs.
  /// </summary>
  public static IReadOnlyList<OwnershipClaim> ClaimsFor(
    EconomyWorld world,
    FirmId issuer)
  {
    var issuerId = issuer.AsCore();
    var shareClass = world.CoreState.ShareClasses.Values.FirstOrDefault(
      share => share.Issuer.Equals(issuerId) &&
               string.Equals(share.Name, "common", StringComparison.Ordinal));
    if (shareClass is null || shareClass.IssuedUnits <= 0m)
      return Array.Empty<OwnershipClaim>();

    return world.CoreState.ShareHoldings
      .Where(holding => holding.Issuer.Equals(issuerId) &&
                       string.Equals(holding.ShareClass, "common", StringComparison.Ordinal) &&
                       holding.Units > 0m)
      .Select(holding => new OwnershipClaim(
        issuer,
        FirmId.From(holding.Owner.Value),
        holding.Units / shareClass.IssuedUnits))
      .ToList();
  }

}
