#nullable enable

namespace PaperGreen.Application.Inventory
{
    public sealed class ActualStockCommandDto
    {
        public string BaseDate { get; set; } = "";
        public string WhCd { get; set; } = "";
        public string ItemCode { get; set; } = "";
        public string? ItemName { get; set; }
        public decimal ActualQty { get; set; }
        public string Worker { get; set; } = "";

        public int? ExpectedVersion { get; set; }
        public string? Note { get; set; }

        public string? ClientId { get; set; }
        public string? RequestId { get; set; }
    }
}