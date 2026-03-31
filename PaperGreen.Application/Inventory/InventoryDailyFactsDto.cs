#nullable enable

namespace PaperGreen.Application.Inventory
{
    public sealed class InventoryDailyFactsDto
    {
        public string? ItemName { get; set; }
        public decimal? CurrentSnapshotQty { get; set; }
        public decimal ManualSalesDeductQty { get; set; }
        public decimal ManualStockAdjustQty { get; set; }
        public decimal? ActualStockQty { get; set; }
    }
}