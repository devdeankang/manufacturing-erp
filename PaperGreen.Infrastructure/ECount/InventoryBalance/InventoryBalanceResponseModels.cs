#nullable enable
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace PaperGreen.Infrastructure.ECount.InventoryBalance;

public sealed class InventoryBalanceStatusByLocationResponse
{
    public string? Status { get; set; }

    public object? Errors { get; set; }
    public ErrorObject? Error { get; set; }

    public InventoryData? Data { get; set; }

    public string? Timestamp { get; set; }
}

public sealed class InventoryData
{
    public string? TRACE_ID { get; set; }
    public string? EXPIRE_DATE { get; set; }
    public string? QUANTITY_INFO { get; set; }
    public int? TotalCnt { get; set; }
    public List<InventoryRowDto>? Result { get; set; }
}

public sealed class InventoryRowDto
{
    public string? WH_CD { get; set; }
    public string? WH_DES { get; set; }
    public string? PROD_CD { get; set; }
    public string? PROD_DES { get; set; }
    public string? PROD_SIZE_DES { get; set; }
    public string? BAL_QTY { get; set; }
}

public sealed class ErrorObject
{
    public string? Code { get; set; }
    public string? Message { get; set; }
    public string? MessageDetail { get; set; }
}