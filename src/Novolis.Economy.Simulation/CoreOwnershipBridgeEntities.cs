using Novolis.Economy.Core;
using Novolis.Economy.Core.Finance;

namespace Novolis.Economy.Simulation;

internal static class CoreOwnershipBridgeEntities
{
  public static void Ensure(
    EconomyWorld world,
    IDictionary<LegalEntityId, Core.LegalEntity> entities,
    FirmId firmId)
  {
    var id = firmId.AsCore();
    if (entities.ContainsKey(id))
      return;

    if (world.Registration != RegistrationMode.Implicit)
      throw new UnknownEconomicEntityException(id);

    var kind = world.Entities.TryGetValue(firmId, out var entity)
      ? entity.Kind switch
      {
        LegalEntityKind.Household => Core.LegalEntityKind.Household,
        LegalEntityKind.Civic => Core.LegalEntityKind.State,
        _ => Core.LegalEntityKind.Firm,
      }
      : Core.LegalEntityKind.Firm;
    entities[id] = new Core.LegalEntity(id, kind, Money.Zero);
  }
}