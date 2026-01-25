#nullable enable
using System;

namespace PaperGreen.Domain.Inventory
{
    /// <summary>
    /// 표준 재고 스냅샷 1개의 row 모델 (Domain 표준)
    /// </summary>    
    public sealed record InventorySnapshotItem
    {
        public InventorySnapshotKey Key { get; init; } // 식별 키
        public string ProductName { get; init; } // 품목명
        public string? Unit { get; init; }  // 단위
        public decimal Quantity { get; init; } // 기준 재고 수량
        public decimal? ReservedQuantity { get; init; } // 보조 수량 (예비)
        public string? Note { get; init; }
        public string SourceSystem { get; init; }
        public DateTimeOffset SyncedAtUtc { get; init; }    // UTC기준 시간
        public InventorySnapshotItem(
            InventorySnapshotKey key,
            string productName,
            decimal quantity,
            string sourceSystem,
            DateTimeOffset syncedAtUtc,
            string? unit = null,
            decimal? reservedQuantity = null,
            string? note = null)
        {
            if (string.IsNullOrWhiteSpace(productName))
                throw new ArgumentException("ProductName은 비어 있을 수 없습니다.", nameof(productName));
            if (string.IsNullOrWhiteSpace(sourceSystem))
                throw new ArgumentException("SourceSystem은 비어 있을 수 없습니다.", nameof(sourceSystem));
            if (quantity < 0)
                throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity는 0 이상이어야 합니다.");

            Key = key;
            ProductName = productName.Trim();
            Quantity = quantity;
            SourceSystem = sourceSystem.Trim();
            SyncedAtUtc = syncedAtUtc;

            Unit = string.IsNullOrWhiteSpace(unit) ? null : unit.Trim();
            ReservedQuantity = reservedQuantity;
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        }
    }
}