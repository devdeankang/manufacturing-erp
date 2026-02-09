#nullable enable
using System.Collections.Generic;

namespace PaperGreen.Domain.Inventory.Sync
{
    public sealed class InventorySyncPlan
    {
        public List<InventoryApplyItem> Apply { get; } = new();
        public List<InventoryConflictItem> Conflicts { get; } = new();
        public List<InventoryExcludedItem> Excluded { get; } = new();
        public HashSet<InventoryMergeKey> IncomingKeys { get; } = new();
    }

    public sealed record InventoryApplyItem(
        InventoryMergeKey Key,
        InventoryMergeDecision Decision,
        InventoryRecord IncomingErp,
        InventoryRecord? ExistingLocal,
        InventoryRecordDiff Diff,
        string Reason);

    public sealed record InventoryConflictItem(
        InventoryMergeKey Key,
        InventoryRecord IncomingErp,
        InventoryRecord ExistingLocal,
        InventoryRecordDiff Diff,
        string Reason);

    public sealed record InventoryExcludedItem(
        InventoryMergeKey Key,
        InventoryRecord IncomingErp,
        InventoryRecord? ExistingLocal,
        InventoryRecordDiff Diff,
        string Reason);
}