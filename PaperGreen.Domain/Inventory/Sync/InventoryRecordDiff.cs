#nullable enable
using System;

namespace PaperGreen.Domain.Inventory.Sync
{
    public readonly record struct InventoryRecordDiff(
        bool ItemNameChanged,
        bool QuantityChanged,
        bool NoteChanged)
    {
        public bool HasAnyChange => ItemNameChanged || QuantityChanged || NoteChanged;

        public static InventoryRecordDiff Between(InventoryRecord existing, InventoryRecord incoming)
        {
            if (existing is null) throw new ArgumentNullException(nameof(existing));
            if (incoming is null) throw new ArgumentNullException(nameof(incoming));

            var nameChanged = !string.Equals(existing.ItemName?.Trim(), incoming.ItemName?.Trim(), StringComparison.Ordinal);
            var qtyChanged = existing.Quantity != incoming.Quantity;

            var a = existing.Note?.Trim() ?? string.Empty;
            var b = incoming.Note?.Trim() ?? string.Empty;
            var noteChanged = !string.Equals(a, b, StringComparison.Ordinal);

            return new InventoryRecordDiff(nameChanged, qtyChanged, noteChanged);
        }
    }
}