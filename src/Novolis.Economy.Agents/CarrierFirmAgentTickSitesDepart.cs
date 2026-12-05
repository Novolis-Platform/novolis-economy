using Novolis.Economy;
using Novolis.Economy.Abstractions;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentTickSitesDepart
{
  public static void Enqueue(
    CarrierFirmAgentHost host,
    AgentContext context,
    AgentSite site,
    ProductId sku,
    CarrierSpreadJob outbound)
  {
    host.ActiveHaul = outbound;
    var qty = Math.Min(host.Qty(context, site.LocationId, sku), outbound.Quantity);
    var outboundProfile = host.ProfileFor(sku);
    context.Enqueue(new PlanShipment(
      host.FirmId, outbound.OriginHub.Value, outbound.DestHub.Value,
      sku, Quantity.From(qty), host.Policy.VehicleClassId.Value, (int)outboundProfile));
    host.LastDecision = $"haul {outbound.Name} ×{qty:0} [{outboundProfile}]";
    host.LastEval = outbound.Summary;
  }
}