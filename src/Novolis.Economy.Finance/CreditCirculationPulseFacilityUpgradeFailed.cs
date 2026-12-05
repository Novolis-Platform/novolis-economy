namespace Novolis.Economy.Finance;

internal static class CreditCirculationPulseFacilityUpgradeFailed
{
  public static void Apply(CreditCirculation self, FacilityUpgradeFailed e, SimulationHour clock)
  {
    self._facilityUpgradeFails++;
    self.PulseNote(clock, $"upgrade FAIL {e.Reason}");
  }
}