#nullable enable
using System;

namespace PaperGreen.Domain.Inventory.Sync
{
    // Key : BASE_DATE + ITEM_CODE (+ WH_CD)
    public readonly record struct InventoryMergeKey
    {
        public DateOnly BaseDate { get; }
        public string ItemCode { get; }
        public string? WarehouseCode { get; }

        public InventoryMergeKey(DateOnly baseDate, string itemCode, string? warehouseCode = null)
        {
            if (string.IsNullOrWhiteSpace(itemCode))
                throw new ArgumentException("ItemCode는 비어 있을 수 없습니다.", nameof(itemCode));

            BaseDate = baseDate;
            ItemCode = itemCode.Trim();
            WarehouseCode = string.IsNullOrWhiteSpace(warehouseCode) ? null : warehouseCode.Trim();
        }

        public override string ToString()
            => WarehouseCode is null
                ? $"{BaseDate:yyyyMMdd}|ITEM:{ItemCode}"
                : $"{BaseDate:yyyyMMdd}|ITEM:{ItemCode}|WH:{WarehouseCode}";
    }
}