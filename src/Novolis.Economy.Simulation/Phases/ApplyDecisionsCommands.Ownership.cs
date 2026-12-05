using Novolis.Economy;
using Novolis.Economy.Accounting;

namespace Novolis.Economy.Simulation.Phases;

internal static class ApplyDecisionsCommandsOwnership
{
  public static bool TryApply(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    IEconomyCommand command)
  {
    switch (command)
    {
      case AssignOwnership assign:
        ApplyAssignOwnership(world, context, hour, assign);
        return true;
      case TransferOwnership transfer:
        ApplyTransferOwnership(world, context, hour, transfer);
        return true;
      case DeclareDividend div:
        ApplyDeclareDividend(world, context, hour, div);
        return true;
      case PurchaseOwnership purchase:
        ApplyDecisionsPhase.TryPurchaseOwnership(world, context, hour, purchase);
        return true;
      default:
        return false;
    }
  }

  private static void ApplyAssignOwnership(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    AssignOwnership assign)
  {
    if (!OwnershipEngine.TryAssign(
          world.OwnershipClaims,
          assign.IssuerFirmId,
          assign.OwnerFirmId,
          assign.Fraction,
          world.CanIssueShares))
      return;

    CoreOwnershipBridge.SyncIssuer(world, assign.IssuerFirmId);
    context.State.AppendEvent(new OwnershipChanged(
      hour, assign.IssuerFirmId, assign.OwnerFirmId, assign.Fraction));
  }

  private static void ApplyTransferOwnership(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    TransferOwnership transfer)
  {
    if (!OwnershipEngine.TryTransfer(
          world.OwnershipClaims,
          transfer.IssuerFirmId,
          transfer.FromOwnerFirmId,
          transfer.ToOwnerFirmId,
          transfer.Fraction,
          world.CanIssueShares))
      return;

    CoreOwnershipBridge.SyncIssuer(world, transfer.IssuerFirmId);
    var fromFrac = world.OwnershipClaims
      .FirstOrDefault(c =>
        c.IssuerFirmId.Equals(transfer.IssuerFirmId)
        && c.OwnerFirmId.Equals(transfer.FromOwnerFirmId))
      ?.Fraction ?? 0m;
    var toFrac = world.OwnershipClaims
      .FirstOrDefault(c =>
        c.IssuerFirmId.Equals(transfer.IssuerFirmId)
        && c.OwnerFirmId.Equals(transfer.ToOwnerFirmId))
      ?.Fraction ?? 0m;
    context.State.AppendEvent(new OwnershipChanged(
      hour, transfer.IssuerFirmId, transfer.FromOwnerFirmId, fromFrac));
    context.State.AppendEvent(new OwnershipChanged(
      hour, transfer.IssuerFirmId, transfer.ToOwnerFirmId, toFrac));
  }

  private static void ApplyDeclareDividend(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    DeclareDividend div)
  {
    foreach (var (owner, amount) in OwnershipEngine.TryDeclareDividend(
               CoreOwnershipBridge.ClaimsFor(world, div.IssuerFirmId).ToList(),
               world.Ledgers,
               div.IssuerFirmId,
               div.Total,
               hour.Date,
               world.IsHousehold,
               world.CreditHouseholdBudget))
      context.State.AppendEvent(new DividendPaid(hour, div.IssuerFirmId, owner, amount));
  }
}