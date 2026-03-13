#nullable enable
using System;

namespace PaperGreen.Application.Sales
{
    // 판매 발생일 기준 일자 판매 집계 DTO
    public sealed class SalesDailyRecordDto
    {
        public DateOnly SalesDate { get; set; }

        public string WhCd { get; set; } = "";
        public string ItemCode { get; set; } = "";
        public string? ItemName { get; set; }

        // 차감량 관점으로 0 이상
        public decimal Qty { get; set; }

        public string SourceSystem { get; set; } = "";
        public string? SyncCorrelationId { get; set; }
        public DateTimeOffset? SyncedAtUtc { get; set; }
    }
}