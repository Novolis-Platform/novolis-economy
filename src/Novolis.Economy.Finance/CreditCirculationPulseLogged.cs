namespace Novolis.Economy.Finance;

internal static class CreditCirculationPulseLogged
{
  public static void Observe(CreditCirculation self, object pulseEvent, SimulationHour clock)
  {
    if (pulseEvent is LoanOriginated loanOriginated)
    {
      CreditCirculationPulseLoanOriginated.Apply(self, loanOriginated, clock);
      return;
    }

    if (pulseEvent is LoanDefaulted loanDefaulted)
    {
      CreditCirculationPulseLoanDefaulted.Apply(self, loanDefaulted, clock);
      return;
    }

    if (pulseEvent is DividendPaid dividendPaid)
    {
      CreditCirculationPulseDividendPaid.Apply(self, dividendPaid, clock);
      return;
    }

    if (pulseEvent is OwnershipChanged ownershipChanged)
    {
      CreditCirculationPulseOwnershipChanged.Apply(self, ownershipChanged, clock);
      return;
    }

    if (pulseEvent is CreditFrozenSet creditFrozen)
    {
      CreditCirculationPulseCreditFrozen.Apply(self, creditFrozen, clock);
      return;
    }

    if (pulseEvent is FacilityAbsorbed facilityAbsorbed)
    {
      CreditCirculationPulseFacilityAbsorbed.Apply(self, facilityAbsorbed, clock);
      return;
    }

    if (pulseEvent is FacilityUpgraded facilityUpgraded)
    {
      CreditCirculationPulseFacilityUpgraded.Apply(self, facilityUpgraded, clock);
      return;
    }

    if (pulseEvent is FacilityUpgradeFailed facilityUpgradeFailed)
    {
      CreditCirculationPulseFacilityUpgradeFailed.Apply(self, facilityUpgradeFailed, clock);
    }
  }
}