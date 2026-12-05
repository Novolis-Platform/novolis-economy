using Novolis.Economy;
using Novolis.Economy.Agents;
using Novolis.Economy.Accounting;
using Novolis.Economy.Finance;
using Novolis.Economy.Logistics;
using Novolis.Economy.Markets;
using Novolis.Economy.Population;
using Novolis.Economy.Production;

namespace Novolis.Economy.Simulation.Phases;

public sealed class ApplyDecisionsPhase : ISimulationPhase
{
  /// <inheritdoc />
  public SimulationPhaseOrder Order => SimulationPhaseOrder.ApplyDecisions;

  /// <inheritdoc />
  public ValueTask ExecuteAsync(SimulationContext context, CancellationToken cancellationToken)
  {
    RunAgentTicks(context, cancellationToken);
    var world = context.State.World;
    var hour = context.State.Clock;
    foreach (var command in context.State.DequeueCommands())
      ApplyDecisionsCommands.ApplyQueuedCommand(context, world, hour, command);

    return ValueTask.CompletedTask;
  }

  private static void RunAgentTicks(SimulationContext context, CancellationToken cancellationToken)
  {
    var world = context.State.World;
    var hour = context.State.Clock;
    foreach (var agent in context.Agents.OrderBy(a => a.FirmId.Value))
    {
      cancellationToken.ThrowIfCancellationRequested();
      var random = context.Entropy.Stream($"agents/{agent.FirmId.Value:N}");
      agent.Tick(new AgentContext(
        world,
        hour,
        random,
        context.State.EnqueueCommand,
        context.SimulationHost));
      context.State.AppendAgentDecision(new AgentDecisionTrace(
        hour,
        agent.FirmId,
        agent.GetType().Name,
        agent.LastDecision,
        random.State));
    }
  }

  internal static void TryPurchaseOwnership(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    PurchaseOwnership purchase)
  {
    if (purchase.Fraction <= 0m
        || purchase.Price.Amount < 0m
        || !world.CanIssueShares(purchase.IssuerFirmId)
        || !world.Ledgers.TryGetValue(purchase.IssuerFirmId, out var issuerLedger))
    {
      return;
    }

    if (world.IsHousehold(purchase.BuyerFirmId))
    {
      var cohort = world.FindCohortByHousehold(purchase.BuyerFirmId);
      if (cohort is null || !world.IsAboveComfort(cohort))
      {
        return;
      }

      var after = cohort.BudgetRemaining.Amount - purchase.Price.Amount;
      if (after <= world.ComfortFloor(cohort).Amount)
      {
        return;
      }

      if (!OwnershipEngine.TryAddClaim(
            world.OwnershipClaims,
            purchase.IssuerFirmId,
            purchase.BuyerFirmId,
            purchase.Fraction,
            world.CanIssueShares))
      {
        return;
      }

      if (!world.TryDebitHouseholdBudget(purchase.BuyerFirmId, purchase.Price))
      {
        // Roll back claim add by transferring fraction back to zero incrementally.
        OwnershipEngine.TryTransfer(
          world.OwnershipClaims,
          purchase.IssuerFirmId,
          purchase.BuyerFirmId,
          purchase.IssuerFirmId,
          purchase.Fraction,
          world.CanIssueShares);
        var orphan = world.OwnershipClaims.FirstOrDefault(c =>
          c.IssuerFirmId.Equals(purchase.IssuerFirmId)
          && c.OwnerFirmId.Equals(purchase.IssuerFirmId));
        if (orphan is not null)
        {
          world.OwnershipClaims.Remove(orphan);
        }

        return;
      }

      OwnershipEngine.PostOwnershipSaleProceeds(issuerLedger, purchase.Price, hour.Date);
    }
    else
    {
      if (!world.Ledgers.TryGetValue(purchase.BuyerFirmId, out var buyerLedger)
          || buyerLedger.Cash.Amount + 0.0000001m < purchase.Price.Amount)
      {
        return;
      }

      if (!OwnershipEngine.TryAddClaim(
            world.OwnershipClaims,
            purchase.IssuerFirmId,
            purchase.BuyerFirmId,
            purchase.Fraction,
            world.CanIssueShares))
      {
        return;
      }

      buyerLedger.Post(
        AccountRole.Equity, AccountRole.Cash, purchase.Price, hour.Date, "Ownership purchase");
      OwnershipEngine.PostOwnershipSaleProceeds(issuerLedger, purchase.Price, hour.Date);
    }

    var frac = world.OwnershipClaims
      .FirstOrDefault(c =>
        c.IssuerFirmId.Equals(purchase.IssuerFirmId)
        && c.OwnerFirmId.Equals(purchase.BuyerFirmId))
      ?.Fraction ?? purchase.Fraction;
    context.State.AppendEvent(new OwnershipChanged(
      hour, purchase.IssuerFirmId, purchase.BuyerFirmId, frac));
    context.State.AppendEvent(new OwnershipPurchased(
      hour, purchase.IssuerFirmId, purchase.BuyerFirmId, purchase.Fraction, purchase.Price));
  }

  internal static void PostOrder(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    PostHubOrder post)
  {
    if (post.Quantity.Value <= 0m || post.LimitPrice.Amount < 0m)
    {
      return;
    }

    var id = CreateHubOrderId(world, context.State, post);
    var order = new HubOrder(
      id,
      post.FirmId,
      post.LocationId,
      post.ProductId,
      post.Side,
      post.Quantity,
      post.LimitPrice,
      hour);
    world.HubOrders.Add(order);
    // Posted/cancelled quotes are high-churn; omit from the event log (fills still emit).
  }

  internal static Guid CreateHubOrderId(
    EconomyWorld world,
    SimulationState simulation,
    PostHubOrder post)
  {
    for (var ordinal = 0; ; ordinal++)
    {
      var id = Novolis.Economy.Core.DeterministicIds.GuidFor(
        "hub-order",
        simulation.Seed,
        simulation.Clock.HourIndex,
        world.CoreState.TransitionSequence,
        post.FirmId.Value,
        post.LocationId.Value,
        post.ProductId.Value,
        post.Side,
        post.Quantity.Value,
        post.LimitPrice.Amount,
        ordinal);
      if (world.HubOrders.All(order => order.Id != id))
        return id;
    }
  }

  internal static Guid CreateLoanGuid(
    EconomyWorld world,
    SimulationState simulation,
    OriginateLoan request)
  {
    for (var ordinal = 0; ; ordinal++)
    {
      var id = Novolis.Economy.Core.DeterministicIds.GuidFor(
        "simulation-loan",
        simulation.Seed,
        simulation.Clock.HourIndex,
        world.CoreState.TransitionSequence,
        request.LenderFirmId.Value,
        request.BorrowerFirmId.Value,
        request.Principal.Amount,
        request.AnnualInterestRate,
        request.TermHours,
        ordinal);
      if (world.Loans.All(loan => loan.Id.Value != id))
        return id;
    }
  }

  internal static void TryTransferGoodsForCash(
    EconomyWorld world,
    SimulationContext context,
    SimulationHour hour,
    TransferGoodsForCash xfer)
  {
    void Fail(string reason) =>
      context.State.AppendEvent(new TransferGoodsFailed(
        hour, xfer.SellerFirmId, xfer.BuyerFirmId, xfer.ProductId, reason));

    if (xfer.Quantity.Value <= 0m || xfer.UnitPrice.Amount < 0m)
    {
      Fail("invalid");
      return;
    }

    if (!world.Ledgers.TryGetValue(xfer.SellerFirmId, out var sellerLedger)
        || !world.Ledgers.TryGetValue(xfer.BuyerFirmId, out var buyerLedger))
    {
      Fail("ledger");
      return;
    }

    var spend = Money.From(xfer.Quantity.Value * xfer.UnitPrice.Amount);
    if (buyerLedger.Cash.Amount + 0.0000001m < spend.Amount)
    {
      Fail("cash");
      return;
    }

    var sellerKey = new InventoryKey(xfer.SellerFirmId, xfer.LocationId, xfer.ProductId);
    if (!CoreInventoryBridge.TryTake(world, sellerKey, xfer.Quantity, out var taken, out var cogs))
    {
      Fail("stock");
      return;
    }

    var buyerKey = new InventoryKey(xfer.BuyerFirmId, xfer.LocationId, xfer.ProductId);
    foreach (var lot in taken)
    {
      CoreInventoryBridge.Add(
        world,
        buyerKey,
        lot with { UnitCost = xfer.UnitPrice });
    }

    LedgerEngine.PostCashSale(sellerLedger, spend, cogs, hour.Date);
    LedgerEngine.PostCashPurchase(buyerLedger, spend, hour.Date);
    context.State.AppendEvent(new GoodsSoldInterFirm(
      hour,
      xfer.SellerFirmId,
      xfer.BuyerFirmId,
      xfer.LocationId,
      xfer.ProductId,
      xfer.Quantity,
      xfer.UnitPrice,
      spend));
  }
}
