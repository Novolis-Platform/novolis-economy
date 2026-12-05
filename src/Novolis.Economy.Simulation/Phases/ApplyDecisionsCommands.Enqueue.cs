using Novolis.Economy;
using Novolis.Economy.Accounting;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation.Phases;

internal static class ApplyDecisionsCommandsEnqueue
{
  public static bool TryApply(EconomyWorld world, IEconomyCommand command) =>
    command switch
    {
      PlaceProcurementOrder order => Enqueue(world.PendingProcurement, order),
      PlaceExportOrder export => Enqueue(world.PendingExports, export),
      IssueShipment shipment => Enqueue(world.PendingShipments, shipment),
      PlanShipment plan => Enqueue(world.PendingPlanShipments, plan),
      PlanReposition reposition => Enqueue(world.PendingPlanRepositions, reposition),
      SetAvailableLabor labor => SetLabor(world, labor),
      AccountingPeriodClose => true,
      _ => false
    };

  private static bool Enqueue<T>(ICollection<T> queue, T item)
  {
    queue.Add(item);
    return true;
  }

  private static bool SetLabor(EconomyWorld world, SetAvailableLabor labor)
  {
    world.AvailableLaborHours[labor.FirmId] = labor.HoursPerTick;
    return true;
  }
}