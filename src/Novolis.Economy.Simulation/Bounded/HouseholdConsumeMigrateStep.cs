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

/// <summary>15. Household consumption of holdings + simple migration toward remaining living capacity.</summary>
public sealed class HouseholdConsumeMigrateStep : IBoundedPeriodStep
{
    public string Name => "15_HouseholdConsumeMigrate";

    public BoundedPeriodState Execute(BoundedPeriodState current) =>
        HouseholdConsumeMigrateStepLogic.Apply(current);
}