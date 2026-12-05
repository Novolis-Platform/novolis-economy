using Novolis.Economy.Core;
using Novolis.Economy.Core.Finance;
using Novolis.Economy.Core.Holdings;
using Novolis.Economy.Core.Invariants;
using Novolis.Economy.Core.Labor;
using Novolis.Economy.Core.Production;
using Novolis.Economy.Core.Transport;
using Novolis.Economy.Core.Transactions;
using CoreLegalEntityKind = Novolis.Economy.Core.LegalEntityKind;

using Novolis.Economy.Simulation.Bounded;

namespace Novolis.Economy.Simulation.Bounded;

/// <summary>8. Transfer ownership and payments for matched trades (quantity rationing; no order book).</summary>
public sealed class TransferOwnershipPaymentsStep : IBoundedPeriodStep
{
    public string Name => "08_TransferOwnershipPayments";

    public BoundedPeriodState Execute(BoundedPeriodState current) =>
        TransferOwnershipPaymentsStepLogic.Apply(current);
}