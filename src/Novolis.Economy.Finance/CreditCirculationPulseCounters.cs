using Novolis.Economy.Production;

namespace Novolis.Economy.Finance;

internal static class CreditCirculationPulseCounters
{
  public static bool TryObserve(CreditCirculation self, object pulseEvent) =>
    TryObserveMoneyFlows(self, pulseEvent)
    || TryObserveProductionRetail(self, pulseEvent)
    || TryObserveHubAndShip(self, pulseEvent)
    || TryObserveFinanceCounters(self, pulseEvent);

  private static bool TryObserveMoneyFlows(CreditCirculation self, object pulseEvent) => pulseEvent switch
  {
    HouseholdCreditsIssued e => Apply(self, () => self.AddWagesDistributed(e.Amount.Amount)),
    ProcurementFilled e => Apply(self, () => self.AddImportSpend(e.UnitPrice.Amount * e.Quantity.Value)),
    ExportFilled e => Apply(self, () => self.RecordExportFill(e.Quantity.Value, e.Revenue.Amount)),
    TransportTollPaid e => Apply(self, () => self.AddTollsToTreasury(e.Amount.Amount)),
    _ => false
  };

  private static bool TryObserveProductionRetail(CreditCirculation self, object pulseEvent) => pulseEvent switch
  {
    BatchProduced e => Apply(self, () => self.AddProduced(e.Quantity.Value)),
    GoodsSold e => Apply(self, () => self.AddRetailSold(e.Quantity.Value)),
    GoodsSoldInterFirm e => Apply(self, () => self.RecordB2bFill(e.Quantity.Value)),
    TransferGoodsFailed e => Apply(self, () => self.RecordB2bFailure(e.Reason)),
    _ => false
  };

  private static bool TryObserveHubAndShip(CreditCirculation self, object pulseEvent) => pulseEvent switch
  {
    HubOrderFilled e => Apply(self, () => self.RecordHubFill(e.Quantity.Value)),
    ShipmentDeparted => Apply(self, () => self.IncrementDeparted()),
    ShipmentPlanFailed e => Apply(self, () => self.IncrementPlanFail(e.Reason)),
    _ => false
  };

  private static bool TryObserveFinanceCounters(CreditCirculation self, object pulseEvent) => pulseEvent switch
  {
    InterestAccrued e => Apply(self, () => self.AddInterestAccrued(e.Amount.Amount)),
    LoanRepaid e => Apply(self, () => self.AddInterestPaid(e.Amount.Amount)),
    _ => false
  };

  private static bool Apply(CreditCirculation self, Action mutate)
  {
    mutate();
    return true;
  }
}