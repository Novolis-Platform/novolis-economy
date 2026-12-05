using Novolis.Economy;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

/// <summary>Buys primary input, runs throttled plans, sells outputs on the hub book.</summary>
public sealed class ManufacturingFirmAgent : IEconomicAgent
{
  internal ManufacturingFirmAgentPolicy Policy => _policy;

  private readonly ManufacturingFirmAgentPolicy _policy;

  /// <summary>Creates the agent.</summary>
  public ManufacturingFirmAgent(FirmId firmId, ManufacturingFirmAgentPolicy policy, ulong rngSalt = 0x4D4647UL)
  {
    FirmId = firmId;
    _policy = policy;
  }

  /// <inheritdoc />
  public FirmId FirmId { get; }

  /// <inheritdoc />
  public string LastDecision { get; private set; } = "manufacturing idle";

  /// <inheritdoc />
  public void Tick(AgentContext context) => ManufacturingFirmAgentTick.Run(this, context);

  internal void SetLastDecision(string value) => LastDecision = value;

  internal decimal Qty(AgentContext context, InventoryLocationId loc, ProductId p) =>
    context.World.Inventory.GetQuantity(new InventoryKey(FirmId, loc, p)).Value;
}
