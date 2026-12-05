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

/// <summary>14. Distribute dividends from firm cash above a retention floor.</summary>
public sealed class DistributeDividendsStep : IBoundedPeriodStep
{
    public string Name => "14_DistributeDividends";

    public BoundedPeriodState Execute(BoundedPeriodState current) =>
        DistributeDividendsStepLogic.Apply(current);
}