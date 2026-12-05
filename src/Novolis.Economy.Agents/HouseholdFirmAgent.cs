using Novolis.Economy;

namespace Novolis.Economy.Agents;

/// <summary>
/// Invests / lends only when cohort <c>BudgetRemaining</c> is strictly above comfort.
/// Spendable liquid is budget only — household ledger cash is ignored.
/// </summary>
public sealed class HouseholdFirmAgent : IEconomicAgent
{
  internal HouseholdFirmAgentPolicy Policy => _policy;

  private readonly HouseholdFirmAgentPolicy _policy;

  /// <summary>Creates the agent.</summary>
  public HouseholdFirmAgent(FirmId firmId, HouseholdFirmAgentPolicy? policy = null)
  {
    FirmId = firmId;
    _policy = policy ?? new HouseholdFirmAgentPolicy();
  }

  /// <inheritdoc />
  public FirmId FirmId { get; }

  /// <inheritdoc />
  public string LastDecision { get; private set; } = "household idle";

  /// <inheritdoc />
  public void Tick(AgentContext context) => HouseholdFirmAgentTick.Run(this, context);

  internal void SetLastDecision(string value) => LastDecision = value;
}
