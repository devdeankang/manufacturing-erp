#nullable enable
namespace PaperGreen.Application.Inventory
{
    public sealed class ManualAdjustResultDto
    {
        public bool Ok { get; set; }
        public bool Duplicated { get; set; }
        public string? SnapshotId { get; set; }
        public decimal? Qty { get; set; }

        public int? Version { get; set; }
    }
}