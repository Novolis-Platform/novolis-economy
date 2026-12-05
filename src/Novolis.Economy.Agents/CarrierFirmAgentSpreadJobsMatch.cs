using Novolis.Economy;
using Novolis.Economy.Abstractions;
using Novolis.Economy.Logistics;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentSpreadJobsMatch
{
  public static void AppendForProduct(
    CarrierFirmAgentHost host,
    IAgentWorldView world,
    Money wage,
    Money fuelCost,
    List<HubOrder> rawSells,
    List<HubOrder> rawBuys,
    List<CarrierSpreadJob> jobs)
  {
    var sells = rawSells
      .OrderBy(s => s.LimitPrice.Amount)
      .ThenByDescending(s => s.Remaining.Value)
      .Take(24)
      .ToList();
    var buys = rawBuys
      .OrderByDescending(b => b.LimitPrice.Amount)
      .ThenByDescending(b => b.Remaining.Value)
      .Take(24)
      .ToList();

    foreach (var sell in sells)
    {
      if (!host.SiteByLoc.TryGetValue(sell.LocationId, out var origin) || origin.HubId is null)
        continue;

      TryMatchSells(host, world, wage, fuelCost, buys, sell, origin, jobs);
    }
  }

  private static void TryMatchSells(
    CarrierFirmAgentHost host,
    IAgentWorldView world,
    Money wage,
    Money fuelCost,
    List<HubOrder> buys,
    HubOrder sell,
    AgentSite origin,
    List<CarrierSpreadJob> jobs)
  {
    var matched = 0;
    foreach (var buy in buys)
    {
      if (matched >= 20
          || buy.LocationId.Equals(sell.LocationId)
          || buy.LimitPrice.Amount < sell.LimitPrice.Amount
          || !host.SiteByLoc.TryGetValue(buy.LocationId, out var dest)
          || dest.HubId is null
          || host.Policy.AvoidHub?.Invoke(dest.HubId.Value) == true)
        continue;

      if (!TryAddSpreadJob(host, world, wage, fuelCost, sell, buy, origin, dest, jobs))
        continue;

      matched++;
    }
  }

  private static bool TryAddSpreadJob(
    CarrierFirmAgentHost host,
    IAgentWorldView world,
    Money wage,
    Money fuelCost,
    HubOrder sell,
    HubOrder buy,
    AgentSite origin,
    AgentSite dest,
    List<CarrierSpreadJob> jobs)
  {
    var qty = Math.Min(Math.Min(sell.Remaining.Value, buy.Remaining.Value), host.Policy.Vehicle.CargoCapacity.Value);
    var profile = host.ProfileFor(sell.ProductId);
    if (qty < 2m || !host.TryGetRoute(
          origin.HubId!.Value,
          dest.HubId!.Value,
          world.Corridors,
          profile,
          out var itinerary))
      return false;

    var est = HaulCostEstimator.Estimate(itinerary, world.Corridors, host.Policy.Vehicle, wage, fuelCost, profile);
    var lift = Math.Min(buy.LimitPrice.Amount, sell.LimitPrice.Amount * 1.12m);
    var margin = qty * buy.LimitPrice.Amount - qty * lift - est.TotalVariableCost.Amount;
    jobs.Add(new CarrierSpreadJob(
      $"{CarrierFirmAgent.Short(sell.ProductId)} {CarrierFirmAgent.ShortName(origin.Name)}→{CarrierFirmAgent.ShortName(dest.Name)}",
      origin.HubId.Value, dest.HubId.Value, sell.LocationId, dest.LocationId,
      sell.ProductId, qty, lift, buy.LimitPrice.Amount, margin,
      $"Δ{margin:0.#} haul {est.TotalVariableCost.Amount:0} [{profile}]"));
    return true;
  }
}