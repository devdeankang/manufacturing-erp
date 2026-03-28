#nullable enable

namespace PaperGreen.Application.Inventory
{
    public sealed class InventoryDailyFactsDto
    {
        public decimal ManualSalesDeductQty { get; set; }
        public decimal ManualStockAdjustQty { get; set; }
        public decimal? ActualStockQty { get; set; }
    }
}