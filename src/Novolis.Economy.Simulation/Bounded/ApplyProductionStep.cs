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

/// <summary>5. Add produced resources to owner holdings.</summary>
public sealed class ApplyProductionStep : IBoundedPeriodStep
{
    public string Name => "05_ApplyProduction";

    public BoundedPeriodState Execute(BoundedPeriodState current) =>
        ApplyProductionStepLogic.Apply(current);
}