using Novolis.Economy.Core;
using Novolis.Economy.Core.Finance;

namespace Novolis.Economy.Simulation;

internal static class CoreMonetaryBridgeEnsure
{
  public static void EnsureEntity(
    EconomyWorld world,
    FirmId firmId,
    Core.LegalEntityKind kind,
    Money openingCash)
  {
    EnsureRegistered(world, firmId, kind);
    if (openingCash.Amount != 0m)
      world.CoreState = CashLedger.SetCash(world.CoreState, firmId.AsCore(), openingCash);
  }

  private static void EnsureRegistered(
    EconomyWorld world,
    FirmId firmId,
    Core.LegalEntityKind kind)
  {
    var id = firmId.AsCore();
    if (!world.CoreState.Entities.TryGetValue(id, out var existing))
    {
      var entities = new Dictionary<LegalEntityId, Core.LegalEntity>(world.CoreState.Entities)
      {
        [id] = new Core.LegalEntity(id, kind, Money.Zero),
      };
      world.CoreState = world.CoreState with { Entities = entities };
      return;
    }

    if (existing.Kind == kind)
      return;

    var updated = new Dictionary<LegalEntityId, Core.LegalEntity>(world.CoreState.Entities)
    {
      [id] = existing with { Kind = kind },
    };
    world.CoreState = world.CoreState with { Entities = updated };
  }
}