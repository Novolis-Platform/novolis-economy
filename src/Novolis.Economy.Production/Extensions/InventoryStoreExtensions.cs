namespace Novolis.Economy.Production.Extensions;

/// <summary>Read-only inventory store insights.</summary>
public static class InventoryStoreExtensions
{
    public static InventorySnapshot Snapshot(this InventoryStore store) =>
        InventoryStoreSnapshotWork.Build(store);
}
