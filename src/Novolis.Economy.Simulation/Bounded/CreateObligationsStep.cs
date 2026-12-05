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

/// <summary>10. Create wage, tax, interest, and insurance obligations.</summary>
public sealed class CreateObligationsStep : IBoundedPeriodStep
{
    public string Name => "10_CreateObligations";

    public BoundedPeriodState Execute(BoundedPeriodState current) =>
        CreateObligationsStepLogic.ApplyAll(current);
}
