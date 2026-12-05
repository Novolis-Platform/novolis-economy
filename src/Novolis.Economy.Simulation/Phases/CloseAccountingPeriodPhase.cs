namespace Novolis.Economy.Simulation.Phases;

public sealed class CloseAccountingPeriodPhase : ISimulationPhase
{
  /// <inheritdoc />
  public SimulationPhaseOrder Order => SimulationPhaseOrder.CloseAccountingPeriod;

  /// <inheritdoc />
  public ValueTask ExecuteAsync(SimulationContext context, CancellationToken cancellationToken)
  {
    CloseAccountingPeriodPhaseWork.Run(context);
    return ValueTask.CompletedTask;
  }
}