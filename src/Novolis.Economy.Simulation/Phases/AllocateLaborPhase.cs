namespace Novolis.Economy.Simulation.Phases;

public sealed class AllocateLaborPhase : ISimulationPhase
{
  /// <inheritdoc />
  public SimulationPhaseOrder Order => SimulationPhaseOrder.AllocateLabor;

  /// <inheritdoc />
  public ValueTask ExecuteAsync(SimulationContext context, CancellationToken cancellationToken)
  {
    AllocateLaborPhaseWork.Run(context);
    return ValueTask.CompletedTask;
  }

  /// <summary>
  /// Sets firm <see cref="EconomyWorld.AvailableLaborHours"/> from per-area household pools.
  /// </summary>
  public static void ApplyRegionLaborPools(EconomyWorld world) =>
    AllocateLaborRegionPools.Apply(world);
}