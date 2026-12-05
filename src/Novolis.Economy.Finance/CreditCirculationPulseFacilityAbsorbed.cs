namespace Novolis.Economy.Finance;

internal static class CreditCirculationPulseFacilityAbsorbed
{
  public static void Apply(CreditCirculation self, FacilityAbsorbed e, SimulationHour clock)
  {
    self._facilitiesAbsorbed++;
    self.PulseNote(clock, $"absorb facility {self.PulseShort(e.FromFirmId)}→{self.PulseShort(e.ToFirmId)}");
  }
}