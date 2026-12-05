namespace Novolis.Economy.Simulation.Phases;

public sealed class TransportInventoryPhase : ISimulationPhase
{
  /// <inheritdoc />
  public SimulationPhaseOrder Order => SimulationPhaseOrder.TransportInventory;

  /// <inheritdoc />
  public ValueTask ExecuteAsync(SimulationContext context, CancellationToken cancellationToken)
  {
    TransportInventoryPhaseWork.Run(context);
    return ValueTask.CompletedTask;
  }
}