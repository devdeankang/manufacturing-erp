#nullable enable
namespace PaperGreen.Application.Inventory
{
    public sealed class ManualAdjustCommandDto
    {
        public string BaseDate { get; set; } = "";   // YYYY-MM-DD
        public string WhCd { get; set; } = "";
        public string ItemCode { get; set; } = "";
        public string? ItemName { get; set; }
        public decimal DeltaQty { get; set; }
        public string Worker { get; set; } = "";

        public int? ExpectedVersion { get; set; }

        public string? Reason { get; set; }
        public string? Note { get; set; }

        public string? ClientId { get; set; }
        public string? RequestId { get; set; }

        public InventoryAdjustmentType AdjustmentType { get; set; } = InventoryAdjustmentType.ManualSaleDeduct;
    }
}