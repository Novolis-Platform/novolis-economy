using Novolis.Economy.Accounting;
using Novolis.Economy.Core;
using Novolis.Economy.Core.Finance;
using Novolis.Economy.Logistics;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation;

internal static class EconomyWorldFingerprint
{
  private const ulong FnvOffset = 14695981039346656037UL;
  private const ulong FnvPrime = 1099511628211UL;

  public static ulong Compute(EconomyWorld world)
  {
    var hash = FnvOffset;
    hash = MixInventoryAndMarket(world, hash);
    hash = MixExternalTradeAndOrders(world, hash);
    hash = MixLedgersRetailAndCohorts(world, hash);
    hash = MixLegalEntities(world, hash);
    hash = MixOwnershipClaims(world, hash);
    hash = MixCoreStateSnapshot(world, hash);
    return hash;
  }

  private static ulong MixInventoryAndMarket(EconomyWorld world, ulong hash)
  {
    hash = (hash ^ world.Inventory.Fingerprint()) * FnvPrime;
    hash = (hash ^ world.MarketBook.Fingerprint()) * FnvPrime;
    hash = (hash ^ (ulong)world.MonetaryClosure) * FnvPrime;
    if (world.ExternalSectorFirmId is { } externalSector)
      hash = (hash ^ HashGuid(externalSector.Value)) * FnvPrime;
    return hash;
  }

  private static ulong MixExternalTradeAndOrders(EconomyWorld world, ulong hash)
  {
    hash = MixDecimalAmount(hash, world.ExternalTrade.ImportsPaid.Amount);
    hash = MixDecimalAmount(hash, world.ExternalTrade.ExportsReceived.Amount);
    hash = MixProductQuantities(hash, world.ExternalTrade.ImportsByProduct);
    hash = MixProductQuantities(hash, world.ExternalTrade.ExportsByProduct);
    hash = MixRecurringProcurement(world, hash);
    hash = MixRecurringExports(world, hash);
    return hash;
  }

  private static ulong MixLedgersRetailAndCohorts(EconomyWorld world, ulong hash)
  {
    foreach (var ledger in world.Ledgers.Values.OrderBy(l => l.FirmId.Value))
      hash = (hash ^ ledger.Fingerprint()) * FnvPrime;

    hash = (hash ^ (ulong)world.Shipments.Count(s => s.Status == ShipmentStatus.InTransit)) * FnvPrime;
    hash = (hash ^ (ulong)world.RetailPrices.Count) * FnvPrime;
    foreach (var (key, price) in world.RetailPrices.OrderBy(kv => kv.Key.Firm.Value).ThenBy(kv => kv.Key.Product.Value))
    {
      hash = (hash ^ HashGuid(key.Product.Value)) * FnvPrime;
      hash = MixDecimalAmount(hash, price.Amount);
    }

    foreach (var cohort in world.Cohorts.OrderBy(c => c.Definition.Id.Value))
      hash = MixDecimalAmount(hash, cohort.BudgetRemaining.Amount);

    return hash;
  }

  private static ulong MixLegalEntities(EconomyWorld world, ulong hash)
  {
    foreach (var entity in world.Entities.Values.OrderBy(e => e.Id.Value))
    {
      hash = (hash ^ (ulong)(uint)entity.Kind) * FnvPrime;
      hash = (hash ^ (entity.CreditFrozen ? 1UL : 0UL)) * FnvPrime;
      if (entity.RegistryId is { } reg)
        hash = (hash ^ HashString(reg)) * FnvPrime;
    }

    return hash;
  }

  private static ulong MixOwnershipClaims(EconomyWorld world, ulong hash)
  {
    foreach (var claim in world.OwnershipClaims
               .OrderBy(c => c.IssuerFirmId.Value)
               .ThenBy(c => c.OwnerFirmId.Value))
    {
      hash = (hash ^ HashGuid(claim.IssuerFirmId.Value)) * FnvPrime;
      hash = (hash ^ HashGuid(claim.OwnerFirmId.Value)) * FnvPrime;
      hash = MixDecimalAmount(hash, claim.Fraction);
    }

    return hash;
  }

  private static ulong MixCoreStateSnapshot(EconomyWorld world, ulong hash)
  {
    hash = (hash ^ (ulong)world.CoreState.Period) * FnvPrime;
    hash = (hash ^ HashGuid(world.CoreState.MonetaryAssetId.Value)) * FnvPrime;
    hash = MixCoreEntities(world, hash);
    hash = MixCorePositions(world, hash);
    hash = MixCoreClaims(world, hash);
    return hash;
  }

  private static ulong MixCoreEntities(EconomyWorld world, ulong hash)
  {
    foreach (var entity in world.CoreState.Entities.Values.OrderBy(e => e.Id.Value))
    {
      hash = (hash ^ HashGuid(entity.Id.Value)) * FnvPrime;
      hash = (hash ^ (ulong)entity.Kind) * FnvPrime;
      hash = MixDecimalAmount(hash, CashLedger.Balance(world.CoreState, entity.Id).Amount);
    }

    return hash;
  }

  private static ulong MixCorePositions(EconomyWorld world, ulong hash)
  {
    foreach (var (key, position) in world.CoreState.PositionState.OrderBy(pair => pair.Key))
    {
      hash = (hash ^ HashString(key)) * FnvPrime;
      hash = MixDecimalAmount(hash, position.Quantity);
    }

    return hash;
  }

  private static ulong MixCoreClaims(EconomyWorld world, ulong hash)
  {
    foreach (var claim in ClaimLedger.Snapshot(world.CoreState).Values.OrderBy(c => c.Id.Value))
    {
      hash = (hash ^ HashGuid(claim.Id.Value)) * FnvPrime;
      hash = (hash ^ HashGuid(claim.Creditor.Value)) * FnvPrime;
      hash = (hash ^ HashGuid(claim.Debtor.Value)) * FnvPrime;
      hash = (hash ^ HashGuid(claim.Principal.Asset.Value)) * FnvPrime;
      hash = MixDecimalAmount(hash, claim.Principal.Quantity);
    }

    return hash;
  }

  private static ulong MixRecurringProcurement(EconomyWorld world, ulong hash)
  {
    foreach (var order in world.RecurringProcurement
               .OrderBy(order => order.BuyerFirmId.Value)
               .ThenBy(order => order.ProductId.Value))
    {
      hash = (hash ^ HashGuid(order.BuyerFirmId.Value)) * FnvPrime;
      hash = (hash ^ HashGuid(order.Destination.Value)) * FnvPrime;
      hash = (hash ^ HashGuid(order.ProductId.Value)) * FnvPrime;
      hash = MixDecimalAmount(hash, order.Quantity.Value);
      hash = MixDecimalAmount(hash, order.MaxUnitPrice.Amount);
    }

    return hash;
  }

  private static ulong MixRecurringExports(EconomyWorld world, ulong hash)
  {
    foreach (var order in world.RecurringExports
               .OrderBy(order => order.SellerFirmId.Value)
               .ThenBy(order => order.ProductId.Value))
    {
      hash = (hash ^ HashGuid(order.SellerFirmId.Value)) * FnvPrime;
      hash = (hash ^ HashGuid(order.Origin.Value)) * FnvPrime;
      hash = (hash ^ HashGuid(order.ProductId.Value)) * FnvPrime;
      hash = MixDecimalAmount(hash, order.Quantity.Value);
      hash = MixDecimalAmount(hash, order.MinUnitPrice.Amount);
    }

    return hash;
  }

  private static ulong MixDecimalAmount(ulong hash, decimal amount)
  {
    foreach (var b in decimal.GetBits(amount))
      hash = (hash ^ (ulong)(uint)b) * FnvPrime;
    return hash;
  }

  private static ulong MixProductQuantities(
    ulong hash,
    IReadOnlyDictionary<ProductId, Quantity> byProduct)
  {
    foreach (var (product, quantity) in byProduct.OrderBy(kv => kv.Key.Value))
    {
      hash = (hash ^ HashGuid(product.Value)) * FnvPrime;
      hash = MixDecimalAmount(hash, quantity.Value);
    }

    return hash;
  }

  private static ulong HashGuid(Guid value) => EconomyWorld.HashGuid(value);

  private static ulong HashString(string value) => EconomyWorld.HashString(value);
}