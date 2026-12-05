using Novolis.Economy;
using Novolis.Economy.Accounting;
using Novolis.Economy.Finance;

namespace Novolis.Economy.Simulation.Phases;

internal static class ApplyDecisionsCommandsFinance
{
  public static bool TryApply(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    IEconomyCommand command)
  {
    switch (command)
    {
      case OriginateLoan originate:
        ApplyOriginateLoan(world, context, hour, originate);
        return true;
      case RepayLoan repay:
        ApplyRepayLoan(world, context, hour, repay);
        return true;
      default:
        return false;
    }
  }

  private static void ApplyOriginateLoan(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    OriginateLoan originate)
  {
    if (world.IsCreditFrozen(originate.BorrowerFirmId))
      return;

    Loan? loan = world.IsHousehold(originate.LenderFirmId)
      ? TryOriginateHouseholdLoan(world, context, hour, originate)
      : LoanEngine.TryOriginate(
        world.Ledgers,
        originate,
        hour,
        () => LoanId.From(ApplyDecisionsPhase.CreateLoanGuid(world, context.State, originate)));

    if (loan is null)
      return;

    world.Loans.Add(loan);
    CoreClaimBridge.SyncLoan(world, loan);
    context.State.AppendEvent(new LoanOriginated(
      hour, loan.Id, loan.LenderFirmId, loan.BorrowerFirmId,
      originate.Principal, loan.AnnualInterestRate, loan.DueAt));
  }

  private static Loan? TryOriginateHouseholdLoan(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    OriginateLoan originate)
  {
    var cohort = world.FindCohortByHousehold(originate.LenderFirmId);
    if (cohort is null || !world.IsAboveComfort(cohort))
      return null;

    var after = cohort.BudgetRemaining.Amount - originate.Principal.Amount;
    if (after <= world.ComfortFloor(cohort).Amount
        || !world.TryDebitHouseholdBudget(originate.LenderFirmId, originate.Principal))
      return null;

    var loan = LoanEngine.TryOriginateHouseholdLender(
      world.Ledgers,
      originate,
      hour,
      () => LoanId.From(ApplyDecisionsPhase.CreateLoanGuid(world, context.State, originate)));
    if (loan is null)
      world.CreditHouseholdBudget(originate.LenderFirmId, originate.Principal);
    return loan;
  }

  private static void ApplyRepayLoan(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    RepayLoan repay)
  {
    var loan = world.Loans.FirstOrDefault(l => l.Id.Equals(repay.LoanId));
    if (loan is null)
      return;

    CoreClaimBridge.HydrateLoan(world, loan);
    var householdLender = world.IsHousehold(loan.LenderFirmId);
    var paid = LoanEngine.TryRepay(
      loan,
      world.Ledgers,
      repay.Amount,
      hour,
      householdLender,
      householdLender ? world.CreditHouseholdBudget : null);
    if (paid.Amount <= 0m)
      return;

    CoreClaimBridge.SyncLoan(world, loan);
    context.State.AppendEvent(new LoanRepaid(hour, loan.Id, paid, loan.PrincipalRemaining));
  }
}