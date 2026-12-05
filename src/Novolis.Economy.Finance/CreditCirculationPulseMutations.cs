namespace Novolis.Economy.Finance;

internal static class CreditCirculationPulseMutations
{
  internal static void AddWagesDistributed(this CreditCirculation self, decimal amount) =>
    self._wagesDistributed += amount;

  internal static void AddImportSpend(this CreditCirculation self, decimal amount) =>
    self._importSpend += amount;

  internal static void RecordExportFill(this CreditCirculation self, decimal qty, decimal revenue)
  {
    self._exportFills++;
    self._exportQty += qty;
    self._exportRevenue += revenue;
  }

  internal static void AddTollsToTreasury(this CreditCirculation self, decimal amount) =>
    self._tollsToTreasury += amount;

  internal static void AddProduced(this CreditCirculation self, decimal qty) =>
    self._produced += qty;

  internal static void AddRetailSold(this CreditCirculation self, decimal qty) =>
    self._retailSold += qty;

  internal static void RecordB2bFill(this CreditCirculation self, decimal qty)
  {
    self._b2bFills++;
    self._b2bQty += qty;
  }

  internal static void RecordB2bFailure(this CreditCirculation self, string reason)
  {
    if (string.Equals(reason, "cash", StringComparison.OrdinalIgnoreCase))
      self._b2bFailCash++;
    else
      self._b2bFailStock++;
  }

  internal static void RecordHubFill(this CreditCirculation self, decimal qty)
  {
    self._bookFills++;
    self._bookFillQty += qty;
  }

  internal static void IncrementDeparted(this CreditCirculation self) => self._departed++;

  internal static void IncrementPlanFail(this CreditCirculation self, string reason) =>
    self._planFailReasons[reason] = self._planFailReasons.GetValueOrDefault(reason) + 1;

  internal static void AddInterestAccrued(this CreditCirculation self, decimal amount) =>
    self._interestAccrued += amount;

  internal static void AddInterestPaid(this CreditCirculation self, decimal amount) =>
    self._interestPaid += amount;
}