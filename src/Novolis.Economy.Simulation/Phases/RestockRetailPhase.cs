namespace Novolis.Economy.Simulation.Phases;

public sealed class RestockRetailPhase : ISimulationPhase
{
  /// <inheritdoc />
  public SimulationPhaseOrder Order => SimulationPhaseOrder.RestockRetail;

  /// <inheritdoc />
  public ValueTask ExecuteAsync(SimulationContext context, CancellationToken cancellationToken)
  {
    RestockRetailPhaseWork.Run(context);
    return ValueTask.CompletedTask;
  }
}