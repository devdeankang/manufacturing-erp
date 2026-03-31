#nullable enable

namespace PaperGreen.Application.Inventory.Import
{
    public sealed class OpeningStockImportRecordDto
    {
        public string? BaseDate { get; set; }
        public string? WhCd { get; set; }
        public string ItemCode { get; set; } = "";
        public string? ItemName { get; set; }
        public decimal Qty { get; set; }
        public string? Note { get; set; }
    }
}