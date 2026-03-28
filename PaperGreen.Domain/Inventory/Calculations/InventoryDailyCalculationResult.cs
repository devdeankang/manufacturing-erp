#nullable enable
using System;

namespace PaperGreen.Domain.Inventory.Calculations
{
    public sealed class InventoryDailyCalculationResult
    {
        public DateOnly BaseDate { get; }
        public string WarehouseCode { get; }
        public string ItemCode { get; }
        public string ItemName { get; }

        public decimal OpeningStockQty { get; }
        public decimal ErpSalesQty { get; }
        public decimal ManualSalesDeductQty { get; }
        public decimal ManualStockAdjustQty { get; }
        public decimal TotalSalesDeductQty { get; }

        public decimal ExpectedStockQty { get; }
        public decimal? ActualStockQty { get; }
        public decimal? StockDifferenceQty { get; }
        public decimal? EstimatedProductionQty { get; }
        public decimal ClosingStockQty { get; }

        public bool IsInitialRegistration { get; }
        public bool HasActualStock => ActualStockQty.HasValue;

        public bool HasWarning { get; }
        public string? WarningMessage { get; }

        public InventoryDailyCalculationResult(
            DateOnly baseDate,
            string warehouseCode,
            string itemCode,
            string itemName,
            decimal openingStockQty,
            decimal erpSalesQty,
            decimal manualSalesDeductQty,
            decimal manualStockAdjustQty,
            decimal totalSalesDeductQty,
            decimal expectedStockQty,
            decimal? actualStockQty,
            decimal? stockDifferenceQty,
            decimal? estimatedProductionQty,
            decimal closingStockQty,
            bool isInitialRegistration,
            bool hasWarning,
            string? warningMessage)
        {
            BaseDate = baseDate;
            WarehouseCode = warehouseCode;
            ItemCode = itemCode;
            ItemName = itemName;
            OpeningStockQty = openingStockQty;
            ErpSalesQty = erpSalesQty;
            ManualSalesDeductQty = manualSalesDeductQty;
            ManualStockAdjustQty = manualStockAdjustQty;
            TotalSalesDeductQty = totalSalesDeductQty;
            ExpectedStockQty = expectedStockQty;
            ActualStockQty = actualStockQty;
            StockDifferenceQty = stockDifferenceQty;
            EstimatedProductionQty = estimatedProductionQty;
            ClosingStockQty = closingStockQty;
            IsInitialRegistration = isInitialRegistration;
            HasWarning = hasWarning;
            WarningMessage = warningMessage;
        }
    }
}