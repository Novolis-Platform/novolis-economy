namespace Novolis.Economy.Finance;

internal static class CreditCirculationPulseCreditFrozen
{
  public static void Apply(CreditCirculation self, CreditFrozenSet e, SimulationHour clock)
  {
    self._creditFreezes++;
    self.PulseNote(clock, $"credit FROZEN {self.PulseShort(e.FirmId)}");
  }
}