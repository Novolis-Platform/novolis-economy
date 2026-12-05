namespace Novolis.Economy.Finance;

internal static class CreditCirculationPulseObserver
{
  public static void Observe(CreditCirculation self, object pulseEvent, SimulationHour clock)
  {
    if (CreditCirculationPulseCounters.TryObserve(self, pulseEvent))
      return;
    CreditCirculationPulseLogged.Observe(self, pulseEvent, clock);
  }
}