using Novolis.Economy;
using Novolis.Economy.Accounting;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation.Phases;

internal static class SettleInvoicesAndWagesPhaseWork
{
  public static void Run(SimulationContext context)
  {
    var world = context.State.World;
    var hour = context.State.Clock;
  SettleAccruedWages(context, world, hour);
    SettleOpenInvoices(context, world, hour);
  }

  private static void SettleAccruedWages(
    SimulationContext context,
    EconomyWorld world,
    SimulationHour hour)
  {
    foreach (var (firmId, accrued) in world.AccruedWages.OrderBy(kv => kv.Key.Value))
    {
      if (accrued.Amount <= 0m || !world.Ledgers.TryGetValue(firmId, out var ledger))
        continue;

      var pay = Money.From(Math.Min(accrued.Amount, ledger.Cash.Amount));
      if (pay.Amount <= 0m)
        continue;

      LedgerEngine.PayWages(ledger, pay, hour.Date);
      world.AccruedWages[firmId] = accrued - pay;
      context.State.AppendEvent(new WagesPaid(hour, firmId, pay));

      if (world.Policy.HouseholdCreditFromWages && pay.Amount > 0m)
      {
        SettleInvoicesAndWagesPhaseCredits.DistributeWageCreditsForFirm(world, firmId, pay.Amount);
        context.State.AppendEvent(new HouseholdCreditsIssued(hour, firmId, pay));
      }
    }
  }

  private static void SettleOpenInvoices(
    SimulationContext context,
    EconomyWorld world,
    SimulationHour hour)
  {
    foreach (var invoice in world.Invoices.Where(i => !i.IsSettled).OrderBy(i => i.Id))
    {
      if (invoice.BuyerFirmId is not { } buyer || !world.Ledgers.TryGetValue(buyer, out var buyerLedger))
        continue;

      if (!world.Ledgers.TryGetValue(invoice.SellerFirmId, out var sellerLedger))
        continue;

      var pay = Money.From(Math.Min(invoice.Remaining.Amount, buyerLedger.Cash.Amount));
      if (pay.Amount <= 0m)
        continue;

      buyerLedger.Post(AccountRole.AccountsPayable, AccountRole.Cash, pay, hour.Date, "Invoice payment");
      sellerLedger.Post(AccountRole.Cash, AccountRole.AccountsReceivable, pay, hour.Date, "Invoice receipt");
      invoice.Remaining -= pay;
      context.State.AppendEvent(new InvoiceSettled(hour, invoice.Id, pay));
    }
  }
}