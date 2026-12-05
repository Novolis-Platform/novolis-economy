namespace Novolis.Economy.Finance;

internal static class CreditCirculationPulseFacilityUpgraded
{
  public static void Apply(CreditCirculation self, FacilityUpgraded e, SimulationHour clock)
  {
    self._facilityUpgrades++;
    self.PulseNote(clock, $"upgrade ×{e.CapacityFactor:0.##} cost {e.Cost.Amount:0} {self.PulseShort(e.OwnerFirmId)}");
  }
}