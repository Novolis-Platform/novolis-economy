namespace Novolis.Economy.Finance;

internal static class CreditCirculationPulseOwnershipChanged
{
  public static void Apply(CreditCirculation self, OwnershipChanged e, SimulationHour clock)
  {
    self._ownershipChanges++;
    self.PulseNote(clock, $"own {e.Fraction:0.##} of {self.PulseShort(e.IssuerFirmId)} → {self.PulseShort(e.OwnerFirmId)}");
  }
}