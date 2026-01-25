#nullable enable
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PaperGreen.Infrastructure.ECount.Dto
{
    internal sealed class ECountInventoryBalanceResponse
    {
        [JsonPropertyName("Status")]
        public int Status { get; init; }

        [JsonPropertyName("Data")]
        public ECountInventoryBalanceData? Data { get; init; }

        [JsonPropertyName("Error")]
        public string? Error { get; init; }

        [JsonPropertyName("Errors")]
        public object? Errors { get; init; }

        [JsonPropertyName("Timestamp")]
        public string? Timestamp { get; init; }

        [JsonExtensionData]
        public Dictionary<string, JsonElement>? ExtensionData { get; init; }
    }

    internal sealed class ECountInventoryBalanceData
    {
        [JsonPropertyName("TRACE_ID")]
        public string? TraceId { get; init; }

        [JsonPropertyName("EXPIRE_DATE")]
        public string? ExpireDate { get; init; }

        [JsonPropertyName("QUANTITY_INFO")]
        public string? QuantityInfo { get; init; }

        // 일부 API는 TotalCnt가 숫자/문자열로 내려올 수 있음
        [JsonPropertyName("TotalCnt")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public int? TotalCount { get; init; }

        [JsonPropertyName("Result")]
        public List<ECountInventoryBalanceRow>? Result { get; init; }

        [JsonPropertyName("Error")]
        public string? Error { get; init; }

        [JsonPropertyName("Errors")]
        public object? Errors { get; init; }

        [JsonPropertyName("Timestamp")]
        public string? Timestamp { get; init; }

        [JsonExtensionData]
        public Dictionary<string, JsonElement>? ExtensionData { get; init; }
    }

    internal sealed class ECountInventoryBalanceRow
    {
        [JsonPropertyName("WH_CD")]
        public string? WarehouseCode { get; init; }

        [JsonPropertyName("WH_DES")]
        public string? WarehouseName { get; init; }

        [JsonPropertyName("PROD_CD")]
        public string? ProductCode { get; init; }

        [JsonPropertyName("PROD_DES")]
        public string? ProductName { get; init; }

        [JsonPropertyName("PROD_SIZE_DES")]
        public string? ProductSizeDescription { get; init; }

        [JsonPropertyName("BAL_QTY")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public decimal? BalanceQuantity { get; init; }

        [JsonPropertyName("UNIT")]
        public string? Unit { get; init; }

        // Row에 붙는 에러 케이스 대비
        [JsonPropertyName("Error")]
        public string? Error { get; init; }

        [JsonPropertyName("Errors")]
        public object? Errors { get; init; }

        [JsonPropertyName("Timestamp")]
        public string? Timestamp { get; init; }

        [JsonExtensionData]
        public Dictionary<string, JsonElement>? ExtensionData { get; init; }
    }
}