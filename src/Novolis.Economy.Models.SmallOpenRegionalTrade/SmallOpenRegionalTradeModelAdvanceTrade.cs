using Novolis.Economy.Abstractions;
using Novolis.Economy.Core;

namespace Novolis.Economy.Models.SmallOpenRegionalTrade;

internal static class SmallOpenRegionalTradeModelAdvanceTrade
{
    public static (decimal ImportedFuel, decimal ExportedFood) Apply(
        SmallOpenRegionalTradeModel model,
        ref EconomyState authority,
        EconomicTickContext context)
    {
        authority = model.ApplyCreditCommands(authority, context);
        if (model.Specification.Closure == MonetaryClosure.Closed)
            return (0m, 0m);

        (authority, var importedFuel) = model.ImportFuel(authority);
        (authority, var exportedFood) = model.ExportFood(authority);
        return (importedFuel, exportedFood);
    }
}