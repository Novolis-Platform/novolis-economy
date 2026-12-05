using Novolis.Economy;
using Novolis.Economy.Finance;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation.Phases;

internal static class SettleFinancePhaseWork
{
  public static void Run(SimulationContext context)
  {
    var world = context.State.World;
    var hour = context.State.Clock;
    foreach (var loan in world.Loans.Where(l => l.Status == LoanStatus.Active).OrderBy(l => l.Id.Value))
      SettleActiveLoan(context, world, hour, loan);
  }

  private static void SettleActiveLoan(
    SimulationContext context,
    EconomyWorld world,
    SimulationHour hour,
    Loan loan)
  {
    CoreClaimBridge.HydrateLoan(world, loan);
    AccrueLoanInterest(context, world, hour, loan);
    CoreClaimBridge.SyncLoan(world, loan);

    if (hour.HourIndex < loan.DueAt.HourIndex)
      return;

    TryRepayLoan(context, world, hour, loan);
    TryDefaultLoan(context, world, hour, loan);
    CoreClaimBridge.SyncLoan(world, loan);
  }

  private static void AccrueLoanInterest(
    SimulationContext context,
    EconomyWorld world,
    SimulationHour hour,
    Loan loan)
  {
    var interest = LoanEngine.AccrueHour(loan, world.Ledgers, hour);
    if (interest.Amount > 0m)
      context.State.AppendEvent(new InterestAccrued(hour, loan.Id, interest));
  }

  private static void TryRepayLoan(
    SimulationContext context,
    EconomyWorld world,
    SimulationHour hour,
    Loan loan)
  {
    var householdLender = world.IsHousehold(loan.LenderFirmId);
    var paid = LoanEngine.TryRepay(
      loan,
      world.Ledgers,
      loan.PrincipalRemaining,
      hour,
      householdLender,
      householdLender ? world.CreditHouseholdBudget : null);
    if (paid.Amount > 0m)
      context.State.AppendEvent(new LoanRepaid(hour, loan.Id, paid, loan.PrincipalRemaining));
  }

  private static void TryDefaultLoan(
    SimulationContext context,
    EconomyWorld world,
    SimulationHour hour,
    Loan loan)
  {
    if (loan.Status != LoanStatus.Active || loan.PrincipalRemaining.Amount <= 0.0000001m)
      return;

    loan.Status = LoanStatus.Defaulted;
    context.State.AppendEvent(new LoanDefaulted(
      hour, loan.Id, loan.BorrowerFirmId, loan.PrincipalRemaining));
    DefaultConsequenceEngine.ApplyAbsorb(
      world,
      loan.LenderFirmId,
      loan.BorrowerFirmId,
      hour,
      context.State.AppendEvent);
  }
}