using Novolis.Economy;

namespace Novolis.Economy.Simulation.Phases;

public sealed class SettleInvoicesAndWagesPhase : ISimulationPhase
{
  /// <inheritdoc />
  public SimulationPhaseOrder Order => SimulationPhaseOrder.SettleInvoicesAndWages;

  /// <inheritdoc />
  public ValueTask ExecuteAsync(SimulationContext context, CancellationToken cancellationToken)
  {
    SettleInvoicesAndWagesPhaseWork.Run(context);
    return ValueTask.CompletedTask;
  }

  /// <summary>
  /// Credits cohorts by facility area when the paying firm has area-bound facilities;
  /// otherwise population-weighted global fallback.
  /// </summary>
  public static void DistributeWageCreditsForFirm(EconomyWorld world, FirmId firmId, decimal amount) =>
    SettleInvoicesAndWagesPhaseCredits.DistributeWageCreditsForFirm(world, firmId, amount);

  /// <summary>Population-weighted split within one area; falls back globally if empty.</summary>
  internal static void DistributeWageCreditsToCohortsInArea(
    EconomyWorld world,
    GeographicAreaId area,
    decimal amount) =>
    SettleInvoicesAndWagesPhaseCredits.DistributeWageCreditsToCohortsInArea(world, area, amount);

  /// <summary>Population-weighted split; remainder to largest cohort (stable id tie-break).</summary>
  internal static void DistributeWageCreditsToCohorts(EconomyWorld world, decimal amount) =>
    SettleInvoicesAndWagesPhaseCredits.DistributeWageCreditsToCohorts(world, amount);
}