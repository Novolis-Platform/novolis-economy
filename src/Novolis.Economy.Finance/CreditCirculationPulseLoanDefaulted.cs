namespace Novolis.Economy.Finance;

internal static class CreditCirculationPulseLoanDefaulted
{
  public static void Apply(CreditCirculation self, LoanDefaulted e, SimulationHour clock)
  {
    self._loansDefaulted++;
    self.PulseNote(clock, $"DEFAULT {self.PulseShort(e.BorrowerFirmId)} owe {e.PrincipalRemaining.Amount:0}");
  }
}