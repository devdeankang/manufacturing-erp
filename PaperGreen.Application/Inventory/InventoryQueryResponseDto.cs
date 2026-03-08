#nullable enable
using System.Collections.Generic;

namespace PaperGreen.Application.Inventory
{
    public sealed class InventoryQueryResponseDto
    {
        public bool Ok { get; set; }
        public string? Error { get; set; }
        public List<InventorySnapshotDto> Rows { get; set; } = new();
    }
}