#nullable enable

namespace PaperGreen.Application.Inventory
{
    public sealed class InventoryDailyCalculationDto
    {
        public string BaseDate { get; set; } = "";
        public string WhCd { get; set; } = "";
        public string ItemCode { get; set; } = "";
        public string ItemName { get; set; } = "";

        public decimal OpeningStockQty { get; set; }
        public decimal ErpSalesQty { get; set; }
        public decimal ManualSalesDeductQty { get; set; }
        public decimal ManualStockAdjustQty { get; set; }
        public decimal TotalSalesDeductQty { get; set; }

        public decimal ExpectedStockQty { get; set; }
        public decimal? ActualStockQty { get; set; }
        public decimal? StockDifferenceQty { get; set; }
        public decimal? EstimatedProductionQty { get; set; }
        public decimal ClosingStockQty { get; set; }

        public bool IsInitialRegistration { get; set; }
        public bool HasWarning { get; set; }
        public string? WarningMessage { get; set; }
    }
}