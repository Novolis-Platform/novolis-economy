using Novolis.Economy;
using Novolis.Economy.Abstractions;
using Novolis.Economy.Logistics;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal sealed class CarrierFirmAgentHost
{
  private readonly CarrierFirmAgent _agent;

  public CarrierFirmAgentHost(CarrierFirmAgent agent) => _agent = agent;

  public FirmId FirmId => _agent.FirmId;

  public CarrierFirmAgentPolicy Policy => _agent.Policy;

  public IReadOnlyDictionary<InventoryLocationId, AgentSite> SiteByLoc => _agent.SiteByLoc;

  public Dictionary<(Guid, Guid, TransitProfile), Itinerary?> RouteCache => _agent.RouteCache;

  public TransportHubId CurrentHub
  {
    get => _agent.CurrentHubInternal;
    set => _agent.CurrentHubInternal = value;
  }

  public CarrierSpreadJob? ActiveHaul
  {
    get => _agent.ActiveHaulInternal;
    set => _agent.ActiveHaulInternal = value;
  }

  public string LastDecision
  {
    get => _agent.LastDecision;
    set => _agent.LastDecision = value;
  }

  public string LastEval
  {
    get => _agent.LastEval;
    set => _agent.LastEval = value;
  }

  public TransitProfile ProfileFor(ProductId product) => _agent.ProfileFor(product);

  public decimal Qty(AgentContext context, InventoryLocationId loc, ProductId p) =>
    _agent.Qty(context, loc, p);

  public bool EnsureBunker(AgentContext context, AgentSite site, decimal? minFuel = null) =>
    _agent.EnsureBunker(context, site, minFuel);

  public decimal FirstLegFuelNeed(
    AgentContext context,
    TransportHubId origin,
    TransportHubId dest,
    ProductId? product = null) =>
    _agent.FirstLegFuelNeed(context, origin, dest, product);

  public void OfferLocalSale(
    AgentContext context,
    AgentSite site,
    ProductId sku,
    decimal have,
    IAgentRandom rng) =>
    _agent.OfferLocalSale(context, site, sku, have, rng);

  public void TopUpFuelAt(AgentContext context, AgentSite site, decimal? minFuel = null) =>
    _agent.TopUpFuelAt(context, site, minFuel);

  public AgentSite HomeSite() => _agent.HomeSite();

  public bool TryGetRoute(
    TransportHubId origin,
    TransportHubId dest,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    TransitProfile profile,
    out Itinerary itinerary) =>
    _agent.TryGetRoute(origin, dest, corridors, profile, out itinerary);
}