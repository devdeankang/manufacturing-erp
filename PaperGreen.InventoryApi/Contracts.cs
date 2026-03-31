#nullable enable

namespace PaperGreen.InventoryApi;

public sealed class InventoryQueryRequest
{
    public string DateFrom { get; set; } = "";
    public string DateTo { get; set; } = "";
    public string? WhCd { get; set; }
    public string? ItemCode { get; set; }
}

public sealed class InventoryQueryResponse
{
    public bool Ok { get; set; }
    public List<InventorySnapshotRow> Rows { get; set; } = new();
}

public sealed class InventorySnapshotRow
{
    public string BaseDate { get; set; } = "";
    public string WhCd { get; set; } = "";
    public string ItemCode { get; set; } = "";
    public string? ItemName { get; set; }
    public decimal Qty { get; set; }
    public int Version { get; set; }

    public string? SnapshotId { get; set; }
    public bool? IsManual { get; set; }
    public string? Source { get; set; }
    public string? Remark { get; set; }
    public string? ManualLastBy { get; set; }
    public string? ManualLastAt { get; set; }
}

public sealed class ManualAdjustRequest
{
    public string? RequestId { get; set; }
    public string? BaseDate { get; set; }
    public string? WhCd { get; set; }
    public string? ItemCode { get; set; }
    public string? ItemName { get; set; }
    public decimal DeltaQty { get; set; }
    public string? Worker { get; set; }
    public int? ExpectedVersion { get; set; }
    public string? Reason { get; set; }
    public string? Note { get; set; }
    public string? ClientId { get; set; }
    public string? AdjustmentType { get; set; }
}

public sealed class ManualAdjustResponse
{
    public bool Ok { get; set; }
    public bool Duplicated { get; set; }
    public string? SnapshotId { get; set; }
    public decimal? Qty { get; set; }
    public int? Version { get; set; }
}

public sealed class ActualStockSaveRequest
{
    public string? RequestId { get; set; }
    public string? BaseDate { get; set; }
    public string? WhCd { get; set; }
    public string? ItemCode { get; set; }
    public string? ItemName { get; set; }
    public decimal ActualQty { get; set; }
    public string? Worker { get; set; }
    public int? ExpectedVersion { get; set; }
    public string? Note { get; set; }
    public string? ClientId { get; set; }
}

public sealed class ActualStockSaveResponse
{
    public bool Ok { get; set; }
    public bool Duplicated { get; set; }
    public string? SnapshotId { get; set; }
    public decimal? Qty { get; set; }
    public int? Version { get; set; }
}

public sealed class InventoryCalculationSourceRequest
{
    public string? BaseDate { get; set; }
    public string? WhCd { get; set; }
    public string? ItemCode { get; set; }
}

public sealed class InventoryCalculationSourceResponse
{
    public string? ItemName { get; set; }
    public decimal? CurrentSnapshotQty { get; set; }
    public decimal ManualSalesDeductQty { get; set; }
    public decimal ManualStockAdjustQty { get; set; }
    public decimal? ActualStockQty { get; set; }
}