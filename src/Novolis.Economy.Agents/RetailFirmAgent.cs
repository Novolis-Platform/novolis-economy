using Novolis.Economy;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

/// <summary>Posts retail prices, buys stock, manages bunker inventory.</summary>
public sealed class RetailFirmAgent : IEconomicAgent
{
  internal RetailFirmAgentPolicy Policy => _policy;

  private readonly RetailFirmAgentPolicy _policy;

  /// <summary>Creates the agent.</summary>
  public RetailFirmAgent(FirmId firmId, RetailFirmAgentPolicy policy, ulong rngSalt = 0x524554UL)
  {
    FirmId = firmId;
    _policy = policy;
  }

  /// <inheritdoc />
  public FirmId FirmId { get; }

  /// <inheritdoc />
  public string LastDecision { get; private set; } = "retail idle";

  /// <inheritdoc />
  public void Tick(AgentContext context) => RetailFirmAgentTick.Run(this, context);

  internal void SetLastDecision(string value) => LastDecision = value;

  internal decimal Qty(AgentContext context, InventoryLocationId loc, ProductId p) =>
    context.World.Inventory.GetQuantity(new InventoryKey(FirmId, loc, p)).Value;
}
