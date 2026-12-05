namespace Novolis.Economy.Simulation.Phases;

public sealed class RunProductionPhase : ISimulationPhase
{
  /// <inheritdoc />
  public SimulationPhaseOrder Order => SimulationPhaseOrder.RunProduction;

  /// <inheritdoc />
  public ValueTask ExecuteAsync(SimulationContext context, CancellationToken cancellationToken)
  {
    RunProductionPhaseWork.Run(context);
    return ValueTask.CompletedTask;
  }
}