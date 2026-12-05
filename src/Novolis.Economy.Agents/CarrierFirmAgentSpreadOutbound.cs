using Novolis.Economy;
using Novolis.Economy.Abstractions;
using Novolis.Economy.Logistics;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentSpreadOutbound
{
  public static CarrierSpreadJob? Best(
    CarrierFirmAgentHost host,
    AgentContext context,
    AgentSite origin,
    ProductId sku,
    decimal have,
    IAgentRandom rng)
  {
    if (origin.HubId is null)
      return null;

    var world = context.World;
    var wage = world.WageRatePerHour;
    var fuelCost = world.TransportFuelUnitCost;
    CarrierSpreadJob? best = null;
    foreach (var buy in CandidateBuys(world, host.FirmId, sku, origin, rng))
    {
      if (!TryBuildJob(host, world, origin, sku, have, wage, fuelCost, buy, out var job))
        continue;

      if (best is null || job.Margin > best.Margin)
        best = job;
    }

    return best;
  }

  private static IEnumerable<HubOrder> CandidateBuys(
    IAgentWorldView world,
    FirmId firmId,
    ProductId sku,
    AgentSite origin,
    IAgentRandom rng) =>
    world.HubOrders
      .Where(b => b.Side == HubOrderSide.Buy && !b.IsFilled
                  && b.ProductId.Equals(sku)
                  && !b.LocationId.Equals(origin.LocationId)
                  && !b.FirmId.Equals(firmId))
      .OrderByDescending(b => b.LimitPrice.Amount)
      .ThenBy(_ => rng.NextDouble())
      .Take(25);

  private static bool TryBuildJob(
    CarrierFirmAgentHost host,
    IAgentWorldView world,
    AgentSite origin,
    ProductId sku,
    decimal have,
    Money wage,
    Money fuelCost,
    HubOrder buy,
    out CarrierSpreadJob job)
  {
    job = default!;
    if (!host.SiteByLoc.TryGetValue(buy.LocationId, out var dest) || dest.HubId is null)
      return false;

    if (host.Policy.AvoidHub?.Invoke(dest.HubId.Value) == true)
      return false;

    var qty = Math.Min(have, Math.Min(buy.Remaining.Value, host.Policy.Vehicle.CargoCapacity.Value));
    var profile = host.ProfileFor(sku);
    if (qty < 1m || !host.TryGetRoute(
          origin.HubId!.Value,
          dest.HubId.Value,
          world.Corridors,
          profile,
          out var itinerary))
      return false;

    var est = HaulCostEstimator.Estimate(itinerary, world.Corridors, host.Policy.Vehicle, wage, fuelCost, profile);
    var cog = host.Policy.GatePrice(sku);
    var margin = qty * buy.LimitPrice.Amount - qty * cog - est.TotalVariableCost.Amount;
    job = new CarrierSpreadJob(
      $"{CarrierFirmAgent.Short(sku)} {CarrierFirmAgent.ShortName(origin.Name)}→{CarrierFirmAgent.ShortName(dest.Name)}",
      origin.HubId.Value, dest.HubId.Value, origin.LocationId, dest.LocationId,
      sku, qty, cog, buy.LimitPrice.Amount, margin,
      $"Δ{margin:0.#} haul {est.TotalVariableCost.Amount:0} [{profile}]");
    return true;
  }
}