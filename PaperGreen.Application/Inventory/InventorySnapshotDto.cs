#nullable enable
namespace PaperGreen.Application.Inventory
{
    public sealed class InventorySnapshotDto
    {
        public string? SnapshotId { get; set; }
        public string BaseDate { get; set; } = "";   // "yyyy-mm-dd"
        public string WhCd { get; set; } = "";
        public string ItemCode { get; set; } = "";
        public string? ItemName { get; set; }
        public decimal Qty { get; set; }

        public string? Remark { get; set; }
        public string? Source { get; set; }

        public bool? IsManual { get; set; }
        public string? ManualLastBy { get; set; }
        public string? ManualLastAt { get; set; }

        public int? Version { get; set; }
        public string? CreatedAt { get; set; }
        public string? UpdatedAt { get; set; }
    }
}