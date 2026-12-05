using Novolis.Economy;

namespace Novolis.Economy.Simulation.Phases;

internal static class ApplyDecisionsCommands
{
  public static void ApplyQueuedCommand(
    SimulationContext context,
    EconomyWorld world,
    SimulationHour hour,
    IEconomyCommand command)
  {
    if (ApplyDecisionsCommandsEnqueue.TryApply(world, command))
      return;
    if (ApplyDecisionsCommandsSetup.TryApply(world, context, hour, command))
      return;
    if (ApplyDecisionsCommandsFinance.TryApply(world, context, hour, command))
      return;
    ApplyDecisionsCommandsOwnership.TryApply(world, context, hour, command);
  }
}