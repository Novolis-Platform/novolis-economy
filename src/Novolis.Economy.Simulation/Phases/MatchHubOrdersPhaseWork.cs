using Novolis.Economy;
using Novolis.Economy.Accounting;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation.Phases;

internal static class MatchHubOrdersPhaseWork
{
  public static void MatchAll(SimulationContext context)
  {
    var world = context.State.World;
    var hour = context.State.Clock;
    var open = world.HubOrders.Where(o => !o.IsFilled).ToList();
    var groups = open
      .GroupBy(o => (o.LocationId, o.ProductId))
      .OrderBy(g => g.Key.LocationId.Value)
      .ThenBy(g => g.Key.ProductId.Value);

    foreach (var group in groups)
      MatchGroup(world, context, hour, group);

    world.HubOrders.RemoveAll(o => o.IsFilled);
  }

  private static void MatchGroup(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    IGrouping<(InventoryLocationId LocationId, ProductId ProductId), HubOrder> group)
  {
    var buys = group
      .Where(o => o.Side == HubOrderSide.Buy)
      .OrderByDescending(o => o.LimitPrice.Amount)
      .ThenBy(o => o.PostedAt.HourIndex)
      .ThenBy(o => o.Id)
      .ToList();
    var sells = group
      .Where(o => o.Side == HubOrderSide.Sell)
      .OrderBy(o => o.LimitPrice.Amount)
      .ThenBy(o => o.PostedAt.HourIndex)
      .ThenBy(o => o.Id)
      .ToList();

    var bi = 0;
    var si = 0;
    while (bi < buys.Count && si < sells.Count)
    {
      if (!TryAdvanceMatch(world, context, hour, buys, sells, ref bi, ref si))
        break;
    }
  }

  private static bool TryAdvanceMatch(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    List<HubOrder> buys,
    List<HubOrder> sells,
    ref int bi,
    ref int si)
  {
    var buy = buys[bi];
    var sell = sells[si];
    var prepared = MatchHubOrdersPhaseFill.Prepare(buy, sell, ref bi, ref si);
    return prepared switch
    {
      MatchHubOrdersPhaseFill.PrepareResult.StopMatching => false,
      MatchHubOrdersPhaseFill.PrepareResult.AdvanceIndices => true,
      MatchHubOrdersPhaseFill.PrepareResult.ReadyToFill =>
        MatchHubOrdersPhaseFill.TryFill(world, context, hour, buy, sell, ref bi, ref si),
      _ => false,
    };
  }
}