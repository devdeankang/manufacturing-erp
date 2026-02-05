#nullable enable
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace PaperGreen.Infrastructure.ECount.Dto;

public sealed class ECountInventoryBalanceResponseDto
{
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int Status { get; set; }

    public ECountInventoryBalanceDataDto? Data { get; set; }

    public object? Errors { get; set; }
    public object? Error { get; set; }

    public string? Timestamp { get; set; }
    public string? RequestKey { get; set; }

    public bool? IsEnableNoL4 { get; set; }
    public string? RefreshTimestamp { get; set; }
    public string? AsyncActionKey { get; set; }
}

public sealed class ECountInventoryBalanceDataDto
{
    public string? TRACE_ID { get; set; }
    public string? EXPIRE_DATE { get; set; }
    public string? QUANTITY_INFO { get; set; }

    public int? TotalCnt { get; set; }
    public List<ECountInventoryBalanceItemDto>? Result { get; set; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int? Status { get; set; }
}

public sealed class ECountInventoryBalanceItemDto
{
    public string? WH_CD { get; set; }
    public string? WH_DES { get; set; }

    public string? PROD_CD { get; set; }
    public string? PROD_DES { get; set; }
    public string? PROD_SIZE_DES { get; set; }

    public string? BAL_QTY { get; set; }
}