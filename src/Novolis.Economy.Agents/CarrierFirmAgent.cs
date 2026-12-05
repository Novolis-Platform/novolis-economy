using Novolis.Economy.Abstractions;
using Novolis.Economy;
using Novolis.Economy.Logistics;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

/// <summary>Clears cross-hub sell@A + buy@B spreads via haul (heuristics + RNG ties).</summary>
public sealed class CarrierFirmAgent : IEconomicAgent
{
  internal CarrierFirmAgentPolicy Policy => _policy;
  internal Dictionary<InventoryLocationId, AgentSite> SiteByLoc => _siteByLoc;
  internal Dictionary<(Guid, Guid, TransitProfile), Itinerary?> RouteCache => _routeCache;
  internal TransportHubId CurrentHubInternal { get => _currentHub; set => _currentHub = value; }
  internal CarrierSpreadJob? ActiveHaulInternal { get => _activeHaul; set => _activeHaul = value; }

  private readonly CarrierFirmAgentPolicy _policy;
  private readonly Dictionary<InventoryLocationId, AgentSite> _siteByLoc;
  private readonly Dictionary<(Guid, Guid, TransitProfile), Itinerary?> _routeCache = new();
  private TransportHubId _currentHub;
  private CarrierSpreadJob? _activeHaul;

  /// <summary>Creates the agent.</summary>
  public CarrierFirmAgent(
    FirmId firmId,
    CarrierFirmAgentPolicy policy,
    TransportHubId homeHub,
    ulong rngSalt = 0x43415252UL)
  {
    FirmId = firmId;
    _policy = policy;
    _currentHub = homeHub;
    _siteByLoc = policy.Sites.ToDictionary(s => s.LocationId);
  }

  /// <inheritdoc />
  public FirmId FirmId { get; }

  /// <inheritdoc />
  public string LastDecision { get; internal set; } = "standing by";

  /// <summary>Last route evaluation summary.</summary>
  public string LastEval { get; internal set; } = "";

  /// <summary>Last known hub.</summary>
  public TransportHubId CurrentHub => _currentHub;

  /// <inheritdoc />
  public void Tick(AgentContext context) =>
    CarrierFirmAgentTick.Run(new CarrierFirmAgentHost(this), context);

  internal TransitProfile ProfileFor(ProductId product) =>
    _policy.ChooseTransitProfile?.Invoke(product) ?? TransitProfile.StandardCommercial;

  internal AgentSite HomeSite() =>
    _policy.Sites.FirstOrDefault(s => s.HubId.Equals(_currentHub)) ?? _policy.Sites[0];

  internal decimal FirstLegFuelNeed(AgentContext context, TransportHubId origin, TransportHubId dest, ProductId? product = null)
  {
    var floor = _policy.MinBunkerFuel;
    var profile = product is { } p ? ProfileFor(p) : TransitProfile.StandardCommercial;
    if (!TryGetRoute(origin, dest, context.World.Corridors, profile, out var itinerary)
        || itinerary is null
        || itinerary.LegCount == 0)
    {
      return floor;
    }

    var first = context.World.Corridors[itinerary.CorridorIds[0]];
    var burn = ItineraryPlanner.FuelBurnForLeg(first, _policy.Vehicle, profile).Value;
    return Math.Max(floor, burn);
  }

  internal void OfferLocalSale(
    AgentContext context, AgentSite site, ProductId sku, decimal have, IAgentRandom rng)
  {
    HubOrderQuotes.CancelOpen(context, FirmId, site.LocationId, sku);
    var bestBid = context.World.HubOrders
      .Where(o => o.Side == HubOrderSide.Buy && !o.IsFilled
                  && o.LocationId.Equals(site.LocationId)
                  && o.ProductId.Equals(sku)
                  && !o.FirmId.Equals(FirmId))
      .Select(o => o.LimitPrice.Amount)
      .DefaultIfEmpty(0m)
      .Max();
    var gate = _policy.GatePrice(sku);
    var px = bestBid > 0m
      ? bestBid * (0.98m + ((decimal)rng.NextDouble() * 0.02m))
      : gate * 1.05m;
    context.Enqueue(new PostHubOrder(
      FirmId, site.LocationId, sku, HubOrderSide.Sell,
      Quantity.From(have), Money.From(Math.Round(px, 2))));
    LastDecision = $"offer ×{have:0} @ {site.Name}";
    LastEval = bestBid > 0m ? $"clear bid {bestBid:0.##}" : "deliver into book";
  }

  internal bool EnsureBunker(AgentContext context, AgentSite site, decimal? minFuel = null)
  {
    var need = minFuel ?? _policy.MinBunkerFuel;
    // Cap at tank — TryDepart cannot bunker beyond capacity.
    need = Math.Min(need, _policy.Vehicle.FuelTankCapacity.Value);
    var fuel = Qty(context, site.LocationId, _policy.FuelProduct);
    if (fuel + 0.0000001m >= need)
    {
      return true;
    }

    TopUpFuelAt(context, site, need);
    if (_policy.AllowFuelProcurement)
    {
      var procure = Math.Max(8m, need - fuel + 2m);
      context.Enqueue(new PlaceProcurementOrder(
        FirmId, site.LocationId, _policy.FuelProduct, Quantity.From(procure),
        Money.From(_policy.FuelBuyLimitPrice * 1.2m)));
    }

    return Qty(context, site.LocationId, _policy.FuelProduct) + 0.0000001m >= need;
  }

  internal void TopUpFuelAt(AgentContext context, AgentSite site, decimal? minFuel = null)
  {
    var need = minFuel ?? 6m;
    var fuel = Qty(context, site.LocationId, _policy.FuelProduct);
    if (fuel + 0.0000001m >= need)
    {
      return;
    }

    HubOrderQuotes.CancelOpen(context, FirmId, site.LocationId, _policy.FuelProduct);
    var buyQty = Math.Max(12m, need - fuel + 4m);
    context.Enqueue(new PostHubOrder(
      FirmId, site.LocationId, _policy.FuelProduct, HubOrderSide.Buy, Quantity.From(buyQty),
      Money.From(_policy.FuelBuyLimitPrice)));
  }

  internal bool TryGetRoute(
    TransportHubId origin,
    TransportHubId dest,
    IReadOnlyDictionary<TransportCorridorId, TransportCorridor> corridors,
    TransitProfile profile,
    out Itinerary itinerary)
  {
    var key = (origin.Value, dest.Value, profile);
    if (_routeCache.TryGetValue(key, out var cached))
    {
      if (cached is null)
      {
        itinerary = default!;
        return false;
      }

      itinerary = cached;
      return true;
    }

    if (!ItineraryPlanner.TryPlan(
          origin,
          dest,
          _policy.Vehicle.CargoCapacity,
          _policy.Vehicle,
          corridors,
          out itinerary,
          profile))
    {
      _routeCache[key] = null;
      return false;
    }

    _routeCache[key] = itinerary;
    return true;
  }

  internal decimal Qty(AgentContext context, InventoryLocationId loc, ProductId p) =>
    context.World.Inventory.GetQuantity(new InventoryKey(FirmId, loc, p)).Value;

  private static string HubName(AgentContext context, TransportHubId id) =>
    context.World.Hubs.TryGetValue(id, out var h) ? h.Name : "?";

  internal static string Short(ProductId p) => p.Value.ToString("N")[..4];

  internal static string ShortName(string name) =>
    name.Length <= 14 ? name : name[..12] + "…";
}
