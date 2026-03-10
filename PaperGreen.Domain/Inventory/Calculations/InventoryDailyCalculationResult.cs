#nullable enable
using System;

namespace PaperGreen.Domain.Inventory.Calculations
{
    /// <summary>
    /// 1일 재고 계산 결과
    /// UI/Application에서 그대로 소비할 수 있는 결과 모델
    /// </summary>
    public sealed class InventoryDailyCalculationResult
    {
        public DateOnly BaseDate { get; }
        public string WarehouseCode { get; }
        public string ItemCode { get; }
        public string ItemName { get; }

        public decimal OpeningStockQty { get; }
        public decimal ErpSalesQty { get; }
        public decimal ManualSalesDeductQty { get; }
        public decimal TotalSalesDeductQty { get; }

        public decimal ExpectedStockQty { get; }
        public decimal? ActualStockQty { get; }

        /// <summary>
        /// 현장 규칙상 생산량 = 실재고 - 예상재고
        /// 실재고가 없으면 계산할 수 없으므로 null
        /// </summary>
        public decimal? EstimatedProductionQty { get; }

        /// <summary>
        /// 다음 날 opening 계산의 기준이 되는 마감 재고
        /// 실재고가 있으면 실재고, 없으면 예상재고
        /// </summary>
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
            decimal totalSalesDeductQty,
            decimal expectedStockQty,
            decimal? actualStockQty,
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
            TotalSalesDeductQty = totalSalesDeductQty;
            ExpectedStockQty = expectedStockQty;
            ActualStockQty = actualStockQty;
            EstimatedProductionQty = estimatedProductionQty;
            ClosingStockQty = closingStockQty;
            IsInitialRegistration = isInitialRegistration;
            HasWarning = hasWarning;
            WarningMessage = warningMessage;
        }
    }
}