using Novolis.Economy.Core;
using Novolis.Economy.Core.Finance;

namespace Novolis.Economy.Simulation;

/// <summary>Registers Core monetary positions for operational firm identities.</summary>
public static class CoreMonetaryBridge
{
  /// <summary>Ensure a Core entity and seed its authoritative monetary position.</summary>
  public static void EnsureEntity(
    EconomyWorld world,
    FirmId firmId,
    Core.LegalEntityKind kind,
    Money openingCash = default) =>
    CoreMonetaryBridgeEnsure.EnsureEntity(world, firmId, kind, openingCash);
}