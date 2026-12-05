using Novolis.Economy;
using Novolis.Economy.Markets;
using Novolis.Economy.Production;

namespace Novolis.Economy.Agents;

/// <summary>Produces one output, sells surplus, buys input when low.</summary>
public sealed class ExtractiveFirmAgent : IEconomicAgent
{
  internal ExtractiveFirmAgentPolicy Policy => _policy;

  private readonly ExtractiveFirmAgentPolicy _policy;

  /// <summary>Creates the agent.</summary>
  public ExtractiveFirmAgent(FirmId firmId, ExtractiveFirmAgentPolicy policy, ulong rngSalt = 0x45585452UL)
  {
    FirmId = firmId;
    _policy = policy;
  }

  /// <inheritdoc />
  public FirmId FirmId { get; }

  /// <inheritdoc />
  public string LastDecision { get; private set; } = "extractive idle";

  /// <inheritdoc />
  public void Tick(AgentContext context) => ExtractiveFirmAgentTick.Run(this, context);

  internal void SetLastDecision(string value) => LastDecision = value;

  internal decimal Qty(AgentContext context, InventoryLocationId loc, ProductId p) =>
    context.World.Inventory.GetQuantity(new InventoryKey(FirmId, loc, p)).Value;
}
