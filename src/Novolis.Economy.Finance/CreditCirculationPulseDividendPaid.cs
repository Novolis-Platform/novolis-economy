namespace Novolis.Economy.Finance;

internal static class CreditCirculationPulseDividendPaid
{
  public static void Apply(CreditCirculation self, DividendPaid e, SimulationHour clock)
  {
    self._dividends++;
    self._dividendCash += e.Amount.Amount;
    self.PulseNote(clock, $"dividend {e.Amount.Amount:0} {self.PulseShort(e.IssuerFirmId)}→{self.PulseShort(e.OwnerFirmId)}");
  }
}