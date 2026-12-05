using Novolis.Economy;

namespace Novolis.Economy.Production;

/// <summary>FIFO lot inventory store.</summary>
public sealed class InventoryStore
{
  private readonly Dictionary<InventoryKey, List<ProductBatch>> _lots = new();

  /// <summary>Optional soft/hard warehouse caps (location × product).</summary>
  public InventoryStoreLimits Limits { get; } = new();

  /// <summary>All keys currently holding stock.</summary>
  public IEnumerable<InventoryKey> Keys => _lots.Keys;

  /// <summary>Total quantity for a key.</summary>
  public Quantity GetQuantity(InventoryKey key)
  {
    if (!_lots.TryGetValue(key, out var lots))
    {
      return Quantity.Zero;
    }

    var sum = 0m;
    foreach (var lot in lots)
    {
      sum += lot.Quantity.Value;
    }

    return Quantity.From(sum);
  }

  /// <summary>Lots for a key (FIFO order).</summary>
  public IReadOnlyList<ProductBatch> GetLots(InventoryKey key) =>
    _lots.TryGetValue(key, out var lots) ? lots : Array.Empty<ProductBatch>();

  /// <summary>
  /// Adds a lot. When <see cref="Limits"/> has a hard cap for (location, product),
  /// only the residual room (location-total across firms) is accepted.
  /// </summary>
  /// <param name="key">Firm / location / product slot.</param>
  /// <param name="batch">Lot to stock.</param>
  /// <param name="bypassLimits">Seed / test path — ignore hard caps.</param>
  /// <returns>Quantity actually stocked.</returns>
  public Quantity Add(InventoryKey key, ProductBatch batch, bool bypassLimits = false)
  {
    if (batch.Quantity.Value <= 0m)
    {
      return Quantity.Zero;
    }

    var qty = batch.Quantity.Value;
    if (!bypassLimits && Limits.TryGetHard(key.LocationId, key.ProductId, out _))
    {
      var room = Limits.Room(this, key.LocationId, key.ProductId);
      if (room <= 0m)
      {
        return Quantity.Zero;
      }

      if (qty > room)
      {
        qty = room;
        batch = batch with { Quantity = Quantity.From(qty) };
      }
    }

    if (!_lots.TryGetValue(key, out var lots))
    {
      lots = [];
      _lots[key] = lots;
    }

    lots.Add(batch);
    return Quantity.From(qty);
  }

  /// <summary>Removes quantity FIFO; returns removed lots (possibly partial last lot) and total cost.</summary>
  public bool TryTake(
    InventoryKey key,
    Quantity quantity,
    out List<ProductBatch> taken,
    out Money totalCost)
  {
    taken = [];
    totalCost = Money.Zero;
    if (quantity.Value <= 0m)
      return true;

    if (!_lots.TryGetValue(key, out var lots) || GetQuantity(key) < quantity)
      return false;

    totalCost = Money.From(TakeFifo(lots, quantity.Value, taken));
    RemoveKeyIfEmpty(key, lots);
    return true;
  }

  private decimal TakeFifo(List<ProductBatch> lots, decimal quantity, List<ProductBatch> taken)
  {
    var remaining = quantity;
    var cost = 0m;
    while (remaining > 0m && lots.Count > 0)
    {
      var step = TakeFifoHead(lots, remaining, taken);
      cost += step.Cost;
      remaining = step.Remaining;
    }

    return cost;
  }

  private static (decimal Remaining, decimal Cost) TakeFifoHead(
    List<ProductBatch> lots,
    decimal remaining,
    List<ProductBatch> taken)
  {
    var head = lots[0];
    if (head.Quantity.Value <= remaining)
      return TakeFifoFullHead(lots, head, remaining, taken);

    return TakeFifoPartialHead(lots, head, remaining, taken);
  }

  private static (decimal Remaining, decimal Cost) TakeFifoFullHead(
    List<ProductBatch> lots,
    ProductBatch head,
    decimal remaining,
    List<ProductBatch> taken)
  {
    taken.Add(head);
    var cost = head.UnitCost.Amount * head.Quantity.Value;
    lots.RemoveAt(0);
    return (remaining - head.Quantity.Value, cost);
  }

  private static (decimal Remaining, decimal Cost) TakeFifoPartialHead(
    List<ProductBatch> lots,
    ProductBatch head,
    decimal remaining,
    List<ProductBatch> taken)
  {
    taken.Add(head with { Quantity = Quantity.From(remaining) });
    var cost = head.UnitCost.Amount * remaining;
    lots[0] = head with { Quantity = Quantity.From(head.Quantity.Value - remaining) };
    return (0m, cost);
  }

  private void RemoveKeyIfEmpty(InventoryKey key, List<ProductBatch> lots)
  {
    if (lots.Count == 0)
      _lots.Remove(key);
  }

  /// <summary>Fingerprint for hashing.</summary>
  public ulong Fingerprint()
  {
    const ulong offset = 14695981039346656037UL;
    const ulong prime = 1099511628211UL;
    var hash = offset;
    foreach (var key in _lots.Keys.OrderBy(k => k.FirmId.Value).ThenBy(k => k.LocationId.Value).ThenBy(k => k.ProductId.Value))
      hash = MixKey(hash, prime, key, _lots[key]);

    return hash;
  }

  private static ulong MixKey(ulong hash, ulong prime, InventoryKey key)
  {
    hash = (hash ^ StableIdentityHash.Guid(key.FirmId.Value)) * prime;
    hash = (hash ^ StableIdentityHash.Guid(key.LocationId.Value)) * prime;
    hash = (hash ^ StableIdentityHash.Guid(key.ProductId.Value)) * prime;
    return hash;
  }

  private ulong MixKey(ulong hash, ulong prime, InventoryKey key, IReadOnlyList<ProductBatch> lots)
  {
    hash = MixKey(hash, prime, key);
    foreach (var lot in lots)
      hash = MixLot(hash, prime, lot);

    return hash;
  }

  private static ulong MixLot(ulong hash, ulong prime, ProductBatch lot)
  {
    foreach (var b in decimal.GetBits(lot.Quantity.Value))
      hash = (hash ^ (ulong)(uint)b) * prime;

    foreach (var b in decimal.GetBits(lot.UnitCost.Amount))
      hash = (hash ^ (ulong)(uint)b) * prime;

    return hash;
  }
}
