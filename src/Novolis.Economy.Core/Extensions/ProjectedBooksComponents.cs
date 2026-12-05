using Novolis.Economy.Core.Finance;

namespace Novolis.Economy.Core.Extensions;

internal readonly record struct ProjectedBooksComponents(
    Money Cash,
    Money DepositsHeld,
    Money LoansReceivable,
    Money LoansPayable,
    Money ObligationsReceivable,
    Money ObligationsPayable,
    Money HoldingsValued,
    decimal HoldingsUnpricedQuantity,
    Money DepositLiabilities,
    Money UndrawnCommitted);