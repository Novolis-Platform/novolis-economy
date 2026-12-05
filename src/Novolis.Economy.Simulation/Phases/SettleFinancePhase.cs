namespace Novolis.Economy.Simulation.Phases;

public sealed class SettleFinancePhase : ISimulationPhase
{
  /// <inheritdoc />
  public SimulationPhaseOrder Order => SimulationPhaseOrder.SettleFinance;

  /// <inheritdoc />
  public ValueTask ExecuteAsync(SimulationContext context, CancellationToken cancellationToken)
  {
    SettleFinancePhaseWork.Run(context);
    return ValueTask.CompletedTask;
  }
}