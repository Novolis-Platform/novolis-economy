using Novolis.Economy;
using Novolis.Economy.Accounting;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation;

internal static class DefaultConsequenceEngineAbsorb
{
  public static void Apply(
    EconomyWorld world,
    FirmId lenderFirmId,
    FirmId borrowerFirmId,
    SimulationHour hour,
    Action<IEconomyEvent> appendEvent)
  {
    FreezeBorrowerCredit(world, borrowerFirmId, hour, appendEvent);
    RebindFacilities(world, lenderFirmId, borrowerFirmId, hour, appendEvent);
    TransferIssuerClaims(world, lenderFirmId, borrowerFirmId, hour, appendEvent);
  }

  private static void FreezeBorrowerCredit(
    EconomyWorld world,
    FirmId borrowerFirmId,
    SimulationHour hour,
    Action<IEconomyEvent> appendEvent)
  {
    if (!world.Entities.TryGetValue(borrowerFirmId, out var borrowerEntity))
    {
      borrowerEntity = new LegalEntity(borrowerFirmId);
      world.Entities[borrowerFirmId] = borrowerEntity;
    }

    if (borrowerEntity.CreditFrozen)
      return;

    borrowerEntity.CreditFrozen = true;
    appendEvent(new CreditFrozenSet(hour, borrowerFirmId));
  }

  private static void RebindFacilities(
    EconomyWorld world,
    FirmId lenderFirmId,
    FirmId borrowerFirmId,
    SimulationHour hour,
    Action<IEconomyEvent> appendEvent)
  {
    foreach (var facility in world.Facilities.Values.Where(f => f.FirmId.Equals(borrowerFirmId)))
    {
      world.Facilities[facility.Id] = new FacilityBinding(
        facility.Id,
        lenderFirmId,
        facility.StorageLocation,
        facility.RetailLocation,
        facility.Layout,
        facility.Area);
      appendEvent(new FacilityAbsorbed(hour, facility.Id, borrowerFirmId, lenderFirmId));
    }
  }

  private static void TransferIssuerClaims(
    EconomyWorld world,
    FirmId lenderFirmId,
    FirmId borrowerFirmId,
    SimulationHour hour,
    Action<IEconomyEvent> appendEvent)
  {
    var before = world.OwnershipClaims
      .Where(c => c.IssuerFirmId.Equals(borrowerFirmId))
      .Select(c => (c.OwnerFirmId, c.Fraction))
      .ToList();
    OwnershipEngine.TransferAllIssuerClaimsTo(
      world.OwnershipClaims, borrowerFirmId, lenderFirmId);
    foreach (var claim in world.OwnershipClaims.Where(c => c.IssuerFirmId.Equals(borrowerFirmId)))
      appendEvent(new OwnershipChanged(hour, borrowerFirmId, claim.OwnerFirmId, claim.Fraction));

    if (before.Count > 0
        && !world.OwnershipClaims.Any(c => c.IssuerFirmId.Equals(borrowerFirmId)))
    {
      foreach (var (owner, _) in before)
        appendEvent(new OwnershipChanged(hour, borrowerFirmId, owner, 0m));
    }
  }
}