using Novolis.Economy;

namespace Novolis.Economy.Accounting.Extensions;

internal static class FirmLedgerBalanceSheetWork
{
  public static BalanceSheet Build(FirmLedger ledger)
  {
    var assets = SumAssets(ledger, out var cash, out var inventory, out var ar, out var notesR);
    var liabilities = SumLiabilities(ledger, out var ap, out var wagesPay, out var notesP);
    var equityAndRetained = EquityWithRetained(ledger);
    var liabAndEquity = Money.From(liabilities.Amount + equityAndRetained.Amount);

    return new BalanceSheet(
      cash, inventory, ar, notesR, assets,
      ap, wagesPay, notesP, liabilities,
      equityAndRetained, liabAndEquity);
  }

  private static Money SumAssets(
    FirmLedger ledger,
    out Money cash,
    out Money inventory,
    out Money ar,
    out Money notesR)
  {
    cash = ledger.Balance(AccountRole.Cash);
    inventory = ledger.Balance(AccountRole.Inventory);
    ar = ledger.Balance(AccountRole.AccountsReceivable);
    notesR = ledger.Balance(AccountRole.NotesReceivable);
    return Money.From(cash.Amount + inventory.Amount + ar.Amount + notesR.Amount);
  }

  private static Money SumLiabilities(
    FirmLedger ledger,
    out Money ap,
    out Money wagesPay,
    out Money notesP)
  {
    ap = FirmLedgerExtensions.PresentCredit(ledger.Balance(AccountRole.AccountsPayable));
    wagesPay = FirmLedgerExtensions.PresentCredit(ledger.Balance(AccountRole.WagesPayable));
    notesP = FirmLedgerExtensions.PresentCredit(ledger.Balance(AccountRole.NotesPayable));
    return Money.From(ap.Amount + wagesPay.Amount + notesP.Amount);
  }

  private static Money EquityWithRetained(FirmLedger ledger)
  {
    var equity = FirmLedgerExtensions.PresentCredit(ledger.Balance(AccountRole.Equity));
    var pl = ledger.IncomeStatement();
    return Money.From(equity.Amount + pl.NetIncome.Amount);
  }
}