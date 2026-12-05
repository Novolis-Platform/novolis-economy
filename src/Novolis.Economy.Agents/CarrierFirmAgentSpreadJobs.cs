using Novolis.Economy;
using Novolis.Economy.Abstractions;
using Novolis.Economy.Logistics;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal static class CarrierFirmAgentSpreadJobs
{
  public static List<CarrierSpreadJob> Build(CarrierFirmAgentHost host, AgentContext context)
  {
    var world = context.World;
    var wage = world.WageRatePerHour;
    var fuelCost = world.TransportFuelUnitCost;
    var books = CarrierFirmAgentSpreadJobsBook.IndexOpenOrders(host, context);
    var jobs = new List<CarrierSpreadJob>();
    foreach (var (product, rawSells) in books.SellsByProduct)
    {
      if (!books.BuysByProduct.TryGetValue(product, out var rawBuys))
        continue;

      CarrierFirmAgentSpreadJobsMatch.AppendForProduct(
        host, world, wage, fuelCost, rawSells, rawBuys, jobs);
    }

    return jobs;
  }
}