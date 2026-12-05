using Novolis.Economy;
using Novolis.Economy.Agents;
using Novolis.Economy.Accounting;
using Novolis.Economy.Finance;
using Novolis.Economy.Logistics;
using Novolis.Economy.Markets;
using Novolis.Economy.Population;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation.Phases;

public sealed class AcquireInputsPhase : ISimulationPhase
{
  /// <inheritdoc />
  public SimulationPhaseOrder Order => SimulationPhaseOrder.AcquireInputs;

  /// <inheritdoc />
  public ValueTask ExecuteAsync(SimulationContext context, CancellationToken cancellationToken)
  {
    var world = context.State.World;
    var hour = context.State.Clock;
    AcquireInputsPhaseWork.EnqueueRecurringIfPeriodStart(world, hour);
    AcquireInputsPhaseWork.ProcessProcurementOrders(world, context, hour);
    AcquireInputsPhaseWork.ProcessExportOrders(world, context, hour);
    AcquireInputsPhaseWork.ProcessRouteShipments(world, context, hour);
    AcquireInputsPhaseWork.ProcessPlanShipments(world, context, hour);
    AcquireInputsPhaseWork.ProcessPlanRepositions(world, context, hour);
    return ValueTask.CompletedTask;
  }

  internal static bool CanSettleExternalOrder(
    EconomyWorld world,
    FirmLedger? externalLedger) =>
    world.MonetaryClosure switch
    {
      MonetaryClosure.Open => true,
      MonetaryClosure.ExternalSector => externalLedger is not null,
      MonetaryClosure.Closed => false,
      _ => false
    };
}
