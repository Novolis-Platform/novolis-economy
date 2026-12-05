using Novolis.Economy;
using Novolis.Economy.Logistics;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

internal sealed record CarrierSpreadJob(
  string Name,
  TransportHubId OriginHub,
  TransportHubId DestHub,
  InventoryLocationId OriginLoc,
  InventoryLocationId DestLoc,
  ProductId Product,
  decimal Quantity,
  decimal LiftLimit,
  decimal DestBid,
  decimal Margin,
  string Summary);