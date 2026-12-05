using Novolis.Economy;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation;

/// <summary>Default absorb: freeze credit, rebind facilities, transfer issuer ownership.</summary>
public static class DefaultConsequenceEngine
{
  /// <summary>Applies absorb side-effects for a defaulted loan.</summary>
  public static void ApplyAbsorb(
    EconomyWorld world,
    FirmId lenderFirmId,
    FirmId borrowerFirmId,
    SimulationHour hour,
    Action<IEconomyEvent> appendEvent) =>
    DefaultConsequenceEngineAbsorb.Apply(world, lenderFirmId, borrowerFirmId, hour, appendEvent);

  /// <summary>Scales manufacturing/assembly unit capacities; returns new binding or null.</summary>
  public static FacilityBinding? TryUpgradeFacility(
    EconomyWorld world,
    UpgradeFacility cmd,
    SimulationHour hour,
    out string? failReason) =>
    DefaultConsequenceEngineUpgrade.TryUpgrade(world, cmd, hour, out failReason);
}