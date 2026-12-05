using Novolis.Economy;

namespace Novolis.Economy.Accounting;

internal static class OwnershipEngineDividendPay
{
  public static bool Post(
    FirmId ownerId,
    FirmLedger issuerLedger,
    IDictionary<FirmId, FirmLedger> ledgers,
    Money money,
    SimulationDate date,
    Func<FirmId, bool>? isHousehold,
    Action<FirmId, Money>? creditHouseholdBudget)
  {
    var household = isHousehold?.Invoke(ownerId) == true;
    if (household)
    {
      if (creditHouseholdBudget is null)
        return false;

      issuerLedger.Post(AccountRole.Equity, AccountRole.Cash, money, date, "Dividend paid");
      creditHouseholdBudget(ownerId, money);
      return true;
    }

    if (!ledgers.TryGetValue(ownerId, out var ownerLedger))
      return false;

    OwnershipEngine.PostDividend(issuerLedger, ownerLedger, money, date);
    return true;
  }
}