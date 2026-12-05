using Novolis.Economy.Accounting;

namespace Novolis.Economy.Simulation.Phases;

internal readonly record struct HubOrderFillLedgers(FirmLedger Buyer, FirmLedger Seller);