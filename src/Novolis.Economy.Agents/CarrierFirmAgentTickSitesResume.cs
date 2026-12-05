using Novolis.Economy;
using Novolis.Economy.Abstractions;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentTickSitesResume
{
  public static bool TryResumeActiveHaul(
    CarrierFirmAgentHost host,
    AgentContext context,
    AgentSite site,
    ProductId sku,
    decimal have)
  {
    if (host.ActiveHaul is not { } haul
        || !haul.Product.Equals(sku)
        || !haul.OriginLoc.Equals(site.LocationId)
        || have + 0.01m < Math.Min(haul.Quantity, 1m))
      return false;

    if (!host.EnsureBunker(context, site, host.FirstLegFuelNeed(context, haul.OriginHub, haul.DestHub, sku)))
    {
      host.LastDecision = $"bunkering @ {site.Name}";
      host.LastEval = haul.Summary;
      return true;
    }

    var qty = Math.Min(have, haul.Quantity);
    var haulProfile = host.ProfileFor(sku);
    context.Enqueue(new PlanShipment(
      host.FirmId, haul.OriginHub.Value, haul.DestHub.Value,
      sku, Quantity.From(qty), host.Policy.VehicleClassId.Value, (int)haulProfile));
    host.LastDecision = $"haul {haul.Name} ×{qty:0} [{haulProfile}]";
    host.LastEval = haul.Summary;
    return true;
  }
}