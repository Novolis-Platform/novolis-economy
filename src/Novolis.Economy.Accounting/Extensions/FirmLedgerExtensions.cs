namespace Novolis.Economy.Accounting.Extensions;

/// <summary>Read-only firm ledger insights (debit-positive storage → presentation amounts).</summary>
public static class FirmLedgerExtensions
{
    /// <summary>Presentation insight for one firm ledger.</summary>
    public static FirmLedgerInsight ToInsight(this FirmLedger ledger) =>
        new(
            FirmId: ledger.FirmId,
            Cash: ledger.Cash,
            Inventory: ledger.Balance(AccountRole.Inventory),
            AccountsReceivable: ledger.Balance(AccountRole.AccountsReceivable),
            AccountsPayableOwed: PresentCredit(ledger.Balance(AccountRole.AccountsPayable)),
            NotesReceivable: ledger.Balance(AccountRole.NotesReceivable),
            NotesPayableOwed: PresentCredit(ledger.Balance(AccountRole.NotesPayable)),
            Revenue: PresentCredit(ledger.Balance(AccountRole.Revenue)),
            CostOfGoodsSold: ledger.Balance(AccountRole.CostOfGoodsSold),
            WageExpense: ledger.Balance(AccountRole.WageExpense),
            TransportFuelExpense: ledger.Balance(AccountRole.TransportFuelExpense),
            TransportTollExpense: ledger.Balance(AccountRole.TransportTollExpense),
            InterestIncome: PresentCredit(ledger.Balance(AccountRole.InterestIncome)),
            InterestExpense: ledger.Balance(AccountRole.InterestExpense),
            Equity: PresentCredit(ledger.Balance(AccountRole.Equity)),
            EntryCount: ledger.Entries.Count);

    /// <summary>Storage-signed balances for every account role.</summary>
    public static IReadOnlyList<TrialBalanceLine> TrialBalance(this FirmLedger ledger) =>
        Enum.GetValues<AccountRole>()
            .OrderBy(r => (int)r)
            .Select(r => new TrialBalanceLine(r, ledger.Balance(r)))
            .ToList();

    /// <summary>True when Σ storage balances ≈ 0 (double-entry closed).</summary>
    public static bool IsTrialBalanced(this FirmLedger ledger, decimal tolerance = 1e-6m) =>
        Math.Abs(ledger.TrialBalance().Sum(l => l.StorageBalance.Amount)) <= tolerance;

    /// <summary>P&amp;L in presentation amounts.</summary>
    public static IncomeStatement IncomeStatement(this FirmLedger ledger)
    {
        var revenue = PresentCredit(ledger.Balance(AccountRole.Revenue));
        var interestIncome = PresentCredit(ledger.Balance(AccountRole.InterestIncome));
        var cogs = ledger.Balance(AccountRole.CostOfGoodsSold);
        var wages = ledger.Balance(AccountRole.WageExpense);
        var fuel = ledger.Balance(AccountRole.TransportFuelExpense);
        var toll = ledger.Balance(AccountRole.TransportTollExpense);
        var interestExp = ledger.Balance(AccountRole.InterestExpense);
        var net = Money.From(
            revenue.Amount + interestIncome.Amount
            - cogs.Amount - wages.Amount - fuel.Amount - toll.Amount - interestExp.Amount);
        return new IncomeStatement(revenue, interestIncome, cogs, wages, fuel, toll, interestExp, net);
    }

    /// <summary>Balance sheet in presentation amounts (unclosed books: equity includes net income).</summary>
    public static BalanceSheet BalanceSheet(this FirmLedger ledger) =>
        FirmLedgerBalanceSheetWork.Build(ledger);

    /// <summary>Flip credit-normal storage (&lt; 0) to positive presentation; leave non-negative as-is.</summary>
    internal static Money PresentCredit(Money storage) =>
        storage.Amount <= 0m ? Money.From(-storage.Amount) : storage;
}
