namespace Novolis.Economy.Simulation.Phases;

public sealed class MatchHubOrdersPhase : ISimulationPhase
{
  /// <inheritdoc />
  public SimulationPhaseOrder Order => SimulationPhaseOrder.MatchHubOrders;

  /// <inheritdoc />
  public ValueTask ExecuteAsync(SimulationContext context, CancellationToken cancellationToken)
  {
    MatchHubOrdersPhaseWork.MatchAll(context);
    return ValueTask.CompletedTask;
  }
}