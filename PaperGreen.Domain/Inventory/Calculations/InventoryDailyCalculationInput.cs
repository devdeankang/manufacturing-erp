#nullable enable
using System;

namespace PaperGreen.Domain.Inventory.Calculations
{
    public sealed class InventoryDailyCalculationInput
    {
        public DateOnly BaseDate { get; }
        public string WarehouseCode { get; }
        public string ItemCode { get; }
        public string ItemName { get; }

        public decimal OpeningStockQty { get; }
        public decimal ErpSalesQty { get; }
        public decimal ManualSalesDeductQty { get; }
        public decimal ManualStockAdjustQty { get; }
        public decimal? ActualStockQty { get; }
        public bool IsInitialRegistration { get; }

        public InventoryDailyCalculationInput(
            DateOnly baseDate,
            string warehouseCode,
            string itemCode,
            string itemName,
            decimal openingStockQty,
            decimal erpSalesQty,
            decimal manualSalesDeductQty,
            decimal manualStockAdjustQty,
            decimal? actualStockQty,
            bool isInitialRegistration)
        {
            if (string.IsNullOrWhiteSpace(warehouseCode))
                throw new ArgumentException("WarehouseCode는 비어 있을 수 없습니다.", nameof(warehouseCode));

            if (string.IsNullOrWhiteSpace(itemCode))
                throw new ArgumentException("ItemCode는 비어 있을 수 없습니다.", nameof(itemCode));

            if (string.IsNullOrWhiteSpace(itemName))
                throw new ArgumentException("ItemName은 비어 있을 수 없습니다.", nameof(itemName));

            if (openingStockQty < 0)
                throw new ArgumentOutOfRangeException(nameof(openingStockQty), "OpeningStockQty는 0 이상이어야 합니다.");

            if (erpSalesQty < 0)
                throw new ArgumentOutOfRangeException(nameof(erpSalesQty), "ErpSalesQty는 0 이상이어야 합니다.");

            if (manualSalesDeductQty < 0)
                throw new ArgumentOutOfRangeException(nameof(manualSalesDeductQty), "ManualSalesDeductQty는 0 이상이어야 합니다.");

            if (actualStockQty.HasValue && actualStockQty.Value < 0)
                throw new ArgumentOutOfRangeException(nameof(actualStockQty), "ActualStockQty는 0 이상이어야 합니다.");

            BaseDate = baseDate;
            WarehouseCode = warehouseCode.Trim();
            ItemCode = itemCode.Trim();
            ItemName = itemName.Trim();
            OpeningStockQty = openingStockQty;
            ErpSalesQty = erpSalesQty;
            ManualSalesDeductQty = manualSalesDeductQty;
            ManualStockAdjustQty = manualStockAdjustQty;
            ActualStockQty = actualStockQty;
            IsInitialRegistration = isInitialRegistration;
        }
    }
}