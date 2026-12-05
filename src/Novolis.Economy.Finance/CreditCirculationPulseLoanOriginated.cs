namespace Novolis.Economy.Finance;

internal static class CreditCirculationPulseLoanOriginated
{
  public static void Apply(CreditCirculation self, LoanOriginated e, SimulationHour clock)
  {
    self._loansOriginated++;
    self.PulseNote(clock, $"loan {e.Principal.Amount:0} {self.PulseShort(e.LenderFirmId)}→{self.PulseShort(e.BorrowerFirmId)}");
    if (e.BorrowerFirmId.Value.ToString("N").Contains("00000000c0", StringComparison.Ordinal))
    {
      self._trampVentures++;
      self.PulseNote(clock, $"VENTURE hull loan {e.Principal.Amount:0}");
    }
  }
}