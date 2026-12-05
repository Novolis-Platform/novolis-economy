using Novolis.Economy.Accounting;
using Novolis.Economy.Core;
using Novolis.Economy.Core.Finance;

namespace Novolis.Economy.Simulation;

internal static class CoreOwnershipBridgeSync
{
  public static void SyncIssuer(EconomyWorld world, FirmId issuer) =>
    ApplyShareBook(world, issuer, EnsureClaimEntities(world, issuer));

  private static Dictionary<LegalEntityId, Core.LegalEntity> EnsureClaimEntities(
    EconomyWorld world,
    FirmId issuer)
  {
    var coreEntities = new Dictionary<LegalEntityId, Core.LegalEntity>(world.CoreState.Entities);
    CoreOwnershipBridgeEntities.Ensure(world, coreEntities, issuer);
    foreach (var claim in world.OwnershipClaims.Where(c => c.IssuerFirmId.Equals(issuer)))
      CoreOwnershipBridgeEntities.Ensure(world, coreEntities, claim.OwnerFirmId);
    return coreEntities;
  }

  private static void ApplyShareBook(
    EconomyWorld world,
    FirmId issuer,
    Dictionary<LegalEntityId, Core.LegalEntity> coreEntities)
  {
    var issuerId = issuer.AsCore();
    var claims = world.OwnershipClaims.Where(c => c.IssuerFirmId.Equals(issuer)).ToList();
    world.CoreState = world.CoreState with
    {
      Entities = coreEntities,
      ShareClasses = BuildShareClasses(world, issuerId, claims),
      ShareHoldings = BuildShareHoldings(world, issuerId, claims),
    };
  }

  private static Dictionary<string, ShareClass> BuildShareClasses(
    EconomyWorld world,
    LegalEntityId issuerId,
    IReadOnlyList<OwnershipClaim> claims)
  {
    var held = claims.Sum(c => c.Fraction);
    return new Dictionary<string, ShareClass>(world.CoreState.ShareClasses)
    {
      [ShareMath.ClassKey(issuerId, "common")] =
        new ShareClass(issuerId, "common", 1m, 1m, Math.Max(0m, 1m - held)),
    };
  }

  private static List<ShareHolding> BuildShareHoldings(
    EconomyWorld world,
    LegalEntityId issuerId,
    IReadOnlyList<OwnershipClaim> claims)
  {
    var holdings = world.CoreState.ShareHoldings
      .Where(h => !h.Issuer.Equals(issuerId) ||
                  !string.Equals(h.ShareClass, "common", StringComparison.Ordinal))
      .ToList();
    holdings.AddRange(
      claims.Select(claim => new ShareHolding(
        claim.OwnerFirmId.AsCore(),
        issuerId,
        "common",
        claim.Fraction)));
    return holdings;
  }
}