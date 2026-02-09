#nullable enable
using System;

namespace PaperGreen.Domain.Inventory.Sync
{
    public sealed record InventoryRecord
    {
        public InventoryMergeKey Key { get; init; }
        public string ItemName { get; init; }
        public decimal Quantity { get; init; }
        public string? Note { get; init; }
        public InventorySourceKind SourceKind { get; init; }

        public InventoryRecord(
            InventoryMergeKey key,
            string itemName,
            decimal quantity,
            InventorySourceKind sourceKind,
            string? note = null)
        {
            if (string.IsNullOrWhiteSpace(itemName))
                throw new ArgumentException("ItemName은 비어 있을 수 없습니다.", nameof(itemName));
            if (quantity < 0)
                throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity는 0 이상이어야 합니다.");

            Key = key;
            ItemName = itemName.Trim();
            Quantity = quantity;
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
            SourceKind = sourceKind;
        }

        public bool IsProtectedFromAutoOverwrite
            => SourceKind is InventorySourceKind.Manual or InventorySourceKind.Edited;
    }
}