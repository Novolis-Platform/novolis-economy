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

/// <summary>13. Mark delinquency and default.</summary>
public sealed class MarkDelinquencyStep : IBoundedPeriodStep
{
    public string Name => "13_MarkDelinquency";

    public BoundedPeriodState Execute(BoundedPeriodState current) =>
        MarkDelinquencyStepLogic.Apply(current);
}
