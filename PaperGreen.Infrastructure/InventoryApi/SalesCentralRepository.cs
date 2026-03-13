#nullable enable
using PaperGreen.Application.Sales;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Infrastructure.InventoryApi
{
    public sealed class SalesCentralRepository : ISalesCentralRepository
    {
        private readonly InventoryApiClient _api;

        public SalesCentralRepository(InventoryApiClient api)
        {
            _api = api ?? throw new ArgumentNullException(nameof(api));
        }

        private sealed class SalesQueryResponse
        {
            public bool Ok { get; set; }
            public string? Error { get; set; }
            public List<SalesRow>? Rows { get; set; }
        }

        private sealed class SalesUpsertResponse
        {
            public bool Ok { get; set; }
            public string? Error { get; set; }
            public int UpsertedCount { get; set; }
        }

        private sealed class SalesRow
        {
            public string SalesDate { get; set; } = "";
            public string WhCd { get; set; } = "";
            public string ItemCode { get; set; } = "";
            public string? ItemName { get; set; }
            public decimal Qty { get; set; }
            public string? SourceSystem { get; set; }
            public string? SyncCorrelationId { get; set; }
            public string? SyncedAtUtc { get; set; }
        }

        public async Task<IReadOnlyList<SalesDailyRecordDto>> QueryDailyAsync(
            DateOnly salesDate,
            string? whCd = null,
            string? itemCode = null,
            CancellationToken ct = default)
        {
            var req = new
            {
                sales_date_from = salesDate.ToString("yyyy-MM-dd"),
                sales_date_to = salesDate.ToString("yyyy-MM-dd"),
                wh_cd = string.IsNullOrWhiteSpace(whCd) ? null : whCd.Trim(),
                item_code = string.IsNullOrWhiteSpace(itemCode) ? null : itemCode.Trim()
            };

            var res = await _api.PostAsync<SalesQueryResponse>("/sales/query", req, ct).ConfigureAwait(false);

            if (!res.Ok)
                throw new InvalidOperationException($"sales/query failed. {res.Error ?? "(no error message)"}");

            var rows = res.Rows ?? new List<SalesRow>();

            return rows.Select(x => new SalesDailyRecordDto
            {
                SalesDate = ParseDateOnly(x.SalesDate),
                WhCd = (x.WhCd ?? "").Trim(),
                ItemCode = (x.ItemCode ?? "").Trim(),
                ItemName = string.IsNullOrWhiteSpace(x.ItemName) ? null : x.ItemName.Trim(),
                Qty = x.Qty,
                SourceSystem = string.IsNullOrWhiteSpace(x.SourceSystem) ? "" : x.SourceSystem.Trim(),
                SyncCorrelationId = string.IsNullOrWhiteSpace(x.SyncCorrelationId) ? null : x.SyncCorrelationId.Trim(),
                SyncedAtUtc = ParseDateTimeOffsetOrNull(x.SyncedAtUtc)
            }).ToArray();
        }

        public async Task<decimal> GetQtyAsync(
            DateOnly salesDate,
            string whCd,
            string itemCode,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(whCd))
                throw new ArgumentException("whCd is required.", nameof(whCd));

            if (string.IsNullOrWhiteSpace(itemCode))
                throw new ArgumentException("itemCode is required.", nameof(itemCode));

            var rows = await QueryDailyAsync(
                salesDate: salesDate,
                whCd: whCd.Trim(),
                itemCode: itemCode.Trim(),
                ct: ct).ConfigureAwait(false);

            return rows
                .Where(x => string.Equals(x.WhCd, whCd.Trim(), StringComparison.OrdinalIgnoreCase))
                .Where(x => string.Equals(x.ItemCode, itemCode.Trim(), StringComparison.OrdinalIgnoreCase))
                .Sum(x => x.Qty);
        }

        public async Task<int> UpsertDailyAsync(
            DateOnly salesDate,
            IReadOnlyCollection<SalesDailyRecordDto> rows,
            string sourceSystem,
            string correlationId,
            bool isForced,
            string? worker,
            CancellationToken ct = default)
        {
            if (rows is null)
                throw new ArgumentNullException(nameof(rows));

            if (string.IsNullOrWhiteSpace(sourceSystem))
                throw new ArgumentException("sourceSystem is required.", nameof(sourceSystem));

            if (string.IsNullOrWhiteSpace(correlationId))
                throw new ArgumentException("correlationId is required.", nameof(correlationId));

            var req = new
            {
                sales_date = salesDate.ToString("yyyy-MM-dd"),
                source_system = sourceSystem.Trim(),
                correlation_id = correlationId.Trim(),
                is_forced = isForced,
                worker = string.IsNullOrWhiteSpace(worker) ? null : worker.Trim(),
                rows = rows.Select(x => new
                {
                    sales_date = x.SalesDate.ToString("yyyy-MM-dd"),
                    wh_cd = x.WhCd.Trim(),
                    item_code = x.ItemCode.Trim(),
                    item_name = string.IsNullOrWhiteSpace(x.ItemName) ? null : x.ItemName.Trim(),
                    qty = x.Qty,
                    source_system = string.IsNullOrWhiteSpace(x.SourceSystem) ? sourceSystem.Trim() : x.SourceSystem.Trim(),
                    sync_correlation_id = string.IsNullOrWhiteSpace(x.SyncCorrelationId) ? correlationId.Trim() : x.SyncCorrelationId.Trim(),
                    synced_at_utc = (x.SyncedAtUtc ?? DateTimeOffset.UtcNow).UtcDateTime
                }).ToArray()
            };

            var res = await _api.PostAsync<SalesUpsertResponse>("/sales/upsert-batch", req, ct).ConfigureAwait(false);

            if (!res.Ok)
                throw new InvalidOperationException($"sales/upsert-batch failed. {res.Error ?? "(no error message)"}");

            return res.UpsertedCount;
        }

        private static DateOnly ParseDateOnly(string text)
        {
            if (DateOnly.TryParse(text, out var date))
                return date;

            throw new InvalidOperationException($"Invalid sales_date: {text}");
        }

        private static DateTimeOffset? ParseDateTimeOffsetOrNull(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            if (DateTimeOffset.TryParse(text, out var dto))
                return dto;

            return null;
        }
    }
}