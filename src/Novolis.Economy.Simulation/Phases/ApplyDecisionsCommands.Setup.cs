using Novolis.Economy;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation.Phases;

internal static class ApplyDecisionsCommandsSetup
{
  public static bool TryApply(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    IEconomyCommand command)
  {
    switch (command)
    {
      case RegisterFirm register:
        ApplyRegisterFirm(world, register);
        return true;
      case SetRetailPrice price:
        ApplySetRetailPrice(world, context, hour, price);
        return true;
      case SetProductionPlan plan:
        ApplySetProductionPlan(world, context, hour, plan);
        return true;
      case TransferGoodsForCash xfer:
        ApplyDecisionsPhase.TryTransferGoodsForCash(world, context, hour, xfer);
        return true;
      case PostHubOrder post:
        ApplyDecisionsPhase.PostOrder(world, context, hour, post);
        return true;
      case CancelHubOrder cancel:
        ApplyCancelHubOrder(world, cancel);
        return true;
      case UpgradeFacility upgrade:
        ApplyUpgradeFacility(world, context, hour, upgrade);
        return true;
      default:
        return false;
    }
  }

  private static void ApplyRegisterFirm(EconomyWorld world, RegisterFirm register)
  {
    if (register.FirmId != default && !string.IsNullOrWhiteSpace(register.Name))
      world.EnsureFirm(register.FirmId, register.Name);
  }

  private static void ApplySetRetailPrice(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    SetRetailPrice price)
  {
    var key = (price.FirmId, price.FacilityId, price.ProductId);
    var previous = world.RetailPrices.GetValueOrDefault(key, Money.Zero);
    world.RetailPrices[key] = price.Price;
    context.State.AppendEvent(new RetailPriceChanged(
      hour.Date, price.FirmId, price.FacilityId, price.ProductId, previous, price.Price));
  }

  private static void ApplySetProductionPlan(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    SetProductionPlan plan)
  {
    world.ProductionPlans[(plan.FirmId, plan.FacilityId, plan.ProductId)] = plan.RatePerHour;
    context.State.AppendEvent(new ProductionPlanSet(
      hour, plan.FirmId, plan.FacilityId, plan.ProductId, plan.RatePerHour));
  }

  private static void ApplyCancelHubOrder(EconomyWorld world, CancelHubOrder cancel)
  {
    var order = world.HubOrders.FirstOrDefault(o => o.Id == cancel.OrderId);
    if (order is not null)
      world.HubOrders.Remove(order);
  }

  private static void ApplyUpgradeFacility(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    UpgradeFacility upgrade)
  {
    var upgraded = DefaultConsequenceEngine.TryUpgradeFacility(
      world, upgrade, hour, out var failReason);
    if (upgraded is null)
    {
      context.State.AppendEvent(new FacilityUpgradeFailed(
        hour, upgrade.FacilityId, failReason ?? "failed"));
      return;
    }

    context.State.AppendEvent(new FacilityUpgraded(
      hour,
      upgraded.Id,
      upgraded.FirmId,
      upgrade.Cost,
      upgrade.CapacityFactor,
      upgraded.ManufacturingCapacity));
  }
}