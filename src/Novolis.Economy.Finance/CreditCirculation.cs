using Novolis.Economy;
using Novolis.Economy.Production;

namespace Novolis.Economy.Finance;

/// <summary>Dashboard metrics for liquid stock, imports, finance, macro events, and activity.</summary>
public sealed class CreditCirculation
{
  private readonly ICreditCirculationSource _source;
  private int _eventCursor;
  internal decimal _wagesDistributed;
  internal decimal _importSpend;
  internal decimal _exportRevenue;
  internal decimal _exportQty;
  internal int _exportFills;
  internal int _trampVentures;
  internal decimal _tollsToTreasury;
  internal decimal _produced;
  internal decimal _retailSold;
  internal int _bookFills;
  internal decimal _bookFillQty;
  internal int _departed;
  internal decimal _interestAccrued;
  internal decimal _interestPaid;
  internal int _loansOriginated;
  internal int _loansDefaulted;
  internal int _dividends;
  internal decimal _dividendCash;
  internal int _ownershipChanges;
  internal int _creditFreezes;
  internal int _facilitiesAbsorbed;
  internal int _facilityUpgrades;
  internal int _facilityUpgradeFails;
  internal int _b2bFills;
  internal decimal _b2bQty;
  internal int _b2bFailCash;
  internal int _b2bFailStock;
  internal readonly Dictionary<string, int> _planFailReasons = new(StringComparer.Ordinal);
  private readonly List<string> _macroLog = [];
  private readonly List<MacroSnapshot> _milestones = [];
  private int _lastMilestoneDay = -1;
  private Dictionary<FirmId, string> _firmNames = new();
  private ProductId? _ore;
  private ProductId? _parts;
  private ProductId? _goods;
  private ProductId? _fuel;

  /// <summary>Creates a circulation tracker over a live simulation source.</summary>
  public CreditCirculation(ICreditCirculationSource source)
  {
    ArgumentNullException.ThrowIfNull(source);
    _source = source;
    _eventCursor = source.Events.Count;
  }

  /// <summary>Optional display names for macro event log.</summary>
  public void SetFirmNames(IEnumerable<(string Name, FirmId Id)> firms)
  {
    _firmNames = firms.ToDictionary(f => f.Id, f => f.Name);
  }

  /// <summary>SKU ids for inventory-by-product milestones.</summary>
  public void SetSkuIds(ProductId ore, ProductId parts, ProductId goods, ProductId fuel)
  {
    _ore = ore;
    _parts = parts;
    _goods = goods;
    _fuel = fuel;
  }

  /// <summary>Cumulative household credits from wages.</summary>
  public decimal WagesDistributed => _wagesDistributed;

  /// <summary>Cumulative import spend.</summary>
  public decimal ImportSpend => _importSpend;

  /// <summary>Cumulative export revenue.</summary>
  public decimal ExportRevenue => _exportRevenue;

  /// <summary>Cumulative export quantity.</summary>
  public decimal ExportQty => _exportQty;

  /// <summary>Export fill count.</summary>
  public int ExportFills => _exportFills;

  /// <summary>Hull loans tagged as tramp ventures.</summary>
  public int TrampVentures => _trampVentures;

  /// <summary>Cumulative corridor tolls paid to treasury.</summary>
  public decimal TollsToTreasury => _tollsToTreasury;

  /// <summary>Cumulative production quantity.</summary>
  public decimal Produced => _produced;

  /// <summary>Cumulative retail sold quantity.</summary>
  public decimal RetailSold => _retailSold;

  /// <summary>Hub book fill count.</summary>
  public int BookFills => _bookFills;

  /// <summary>Hub book fill quantity.</summary>
  public decimal BookFillQty => _bookFillQty;

  /// <summary>Shipment departures.</summary>
  public int Departed => _departed;

  /// <summary>Interest accrued on loans.</summary>
  public decimal InterestAccrued => _interestAccrued;

  /// <summary>Interest paid via repayments.</summary>
  public decimal InterestPaid => _interestPaid;

  /// <summary>Loans originated.</summary>
  public int LoansOriginated => _loansOriginated;

  /// <summary>Loans defaulted.</summary>
  public int LoansDefaulted => _loansDefaulted;

  /// <summary>Dividend payment count.</summary>
  public int Dividends => _dividends;

  /// <summary>Cumulative dividend cash.</summary>
  public decimal DividendCash => _dividendCash;

  /// <summary>Ownership change events.</summary>
  public int OwnershipChanges => _ownershipChanges;

  /// <summary>Credit freeze events.</summary>
  public int CreditFreezes => _creditFreezes;

  /// <summary>Facilities absorbed.</summary>
  public int FacilitiesAbsorbed => _facilitiesAbsorbed;

  /// <summary>Successful facility upgrades.</summary>
  public int FacilityUpgrades => _facilityUpgrades;

  /// <summary>Failed facility upgrades.</summary>
  public int FacilityUpgradeFails => _facilityUpgradeFails;

  /// <summary>Inter-firm goods sale fills.</summary>
  public int B2bFills => _b2bFills;

  /// <summary>Inter-firm goods sale quantity.</summary>
  public decimal B2bQty => _b2bQty;

  /// <summary>B2B failures due to cash.</summary>
  public int B2bFailCash => _b2bFailCash;

  /// <summary>B2B failures due to stock.</summary>
  public int B2bFailStock => _b2bFailStock;

  /// <summary>Shipment plan failure reasons.</summary>
  public IReadOnlyDictionary<string, int> PlanFailReasons => _planFailReasons;

  /// <summary>Recent macro event log lines.</summary>
  public IReadOnlyList<string> MacroLog => _macroLog;

  /// <summary>Captured day milestones.</summary>
  public IReadOnlyList<MacroSnapshot> Milestones => _milestones;

  /// <summary>Current liquid money stock.</summary>
  public decimal LiquidStock => _source.LiquidStock;

  /// <summary>Active loan count.</summary>
  public int ActiveLoans => _source.ActiveLoanCount;

  /// <summary>Principal on active and defaulted loans.</summary>
  public decimal PrincipalOutstanding => _source.PrincipalOutstanding;

  /// <summary>Firms with credit frozen.</summary>
  public int CreditFrozenFirms => _source.CreditFrozenFirmCount;

  /// <summary>Inventory book value.</summary>
  public decimal InventoryBookValue => _source.InventoryBookValue;

  /// <summary>Observe events appended since the last pulse.</summary>
  public void ObserveAfterPulse(int eventsBeforePulse)
  {
    var events = _source.Events;
    var clock = _source.Clock;
    for (var i = Math.Max(eventsBeforePulse, _eventCursor); i < events.Count; i++)
      CreditCirculationPulseObserver.Observe(this, events[i], clock);

    _eventCursor = events.Count;
    MaybeCaptureMilestone();
  }

  /// <summary>Force a milestone at end-of-run if the last day wasn't already captured.</summary>
  public void CaptureFinalMilestone() => CaptureMilestone(force: true);

  private void MaybeCaptureMilestone()
  {
    var day = _source.Clock.Date.DayIndex;
    // Capture at 1, then every 100 days (100, 200, …).
    if (day == 1 || (day > 0 && day % 100 == 0 && day != _lastMilestoneDay))
    {
      CaptureMilestone(force: false);
    }
  }

  private void CaptureMilestone(bool force)
  {
    var day = _source.Clock.Date.DayIndex;
    if (!force && day == _lastMilestoneDay)
    {
      return;
    }

    if (force && _milestones.Count > 0 && _milestones[^1].DayIndex == day)
    {
      return;
    }

    _lastMilestoneDay = day;
    var sku = InventoryBySku();
    _milestones.Add(new MacroSnapshot(
      _source.Clock.HourIndex,
      day,
      LiquidStock,
      _source.HouseholdBudgets,
      _source.FirmCash,
      InventoryBookValue,
      _produced,
      _retailSold,
      _bookFills,
      _source.CargoDelivered,
      _departed,
      _loansDefaulted,
      _dividendCash,
      _facilitiesAbsorbed,
      _facilityUpgrades,
      sku.Raw,
      sku.Capital,
      sku.Final,
      sku.Energy,
      _source.CorePeriod,
      _source.CoreTotalCash,
      _source.CoreHoldingQty,
      _source.CoreHoldingSlots,
      _source.CoreInFlightTransfers));
  }

  /// <summary>Physical lots by campaign SKU (ops inventory; Core holdings are a parallel credit path).</summary>
  public (decimal Raw, decimal Capital, decimal Final, decimal Energy) InventoryBySku()
  {
    decimal raw = 0, capital = 0, final = 0, energy = 0;
    if (_ore is { } o)
    {
      raw = _source.InventoryQuantity(o);
    }

    if (_parts is { } p)
    {
      capital = _source.InventoryQuantity(p);
    }

    if (_goods is { } g)
    {
      final = _source.InventoryQuantity(g);
    }

    if (_fuel is { } f)
    {
      energy = _source.InventoryQuantity(f);
    }

    return (raw, capital, final, energy);
  }

  internal void PulseNote(SimulationHour clock, string text)
  {
    const int max = 40;
    var line = $"d{clock.Date.DayIndex}h{clock.HourIndex % 24} {text}";
    _macroLog.Add(line);
    if (_macroLog.Count > max)
    {
      _macroLog.RemoveAt(0);
    }
  }

  internal string PulseShort(FirmId id) =>
    _firmNames.TryGetValue(id, out var name) ? name : id.Value.ToString("N")[..8];
}
