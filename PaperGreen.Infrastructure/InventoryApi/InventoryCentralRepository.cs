#nullable enable
using PaperGreen.Application.Inventory;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Infrastructure.InventoryApi
{
    public sealed class InventoryCentralRepository : IInventoryCentralRepository
    {
        private readonly InventoryApiClient _api;

        public InventoryCentralRepository(InventoryApiClient api)
        {
            _api = api ?? throw new ArgumentNullException(nameof(api));
        }

        private sealed class ManualAdjustResponse
        {
            public bool Ok { get; set; }
            public string? Error { get; set; }
            public bool Duplicated { get; set; }
            public string? SnapshotId { get; set; }
            public decimal? Qty { get; set; }
            public int? Version { get; set; }
        }

        private sealed class ActualStockResponse
        {
            public bool Ok { get; set; }
            public string? Error { get; set; }
            public bool Duplicated { get; set; }
            public string? SnapshotId { get; set; }
            public decimal? Qty { get; set; }
            public int? Version { get; set; }
        }

        private static string NormalizeDate(string? s)
        {
            s = (s ?? "").Trim();

            if (s.Length == 8 && long.TryParse(s, out _))
                return $"{s.Substring(0, 4)}-{s.Substring(4, 2)}-{s.Substring(6, 2)}";

            return s;
        }

        public async Task<IReadOnlyList<InventorySnapshotDto>> QueryAsync(
            string dateFrom,
            string dateTo,
            string? whCd = null,
            string? itemCode = null,
            CancellationToken ct = default)
        {
            var normalizedFrom = NormalizeDate(dateFrom);
            var normalizedTo = NormalizeDate(dateTo);

            if (string.IsNullOrWhiteSpace(normalizedFrom))
                throw new ArgumentException("dateFrom is required.", nameof(dateFrom));

            if (string.IsNullOrWhiteSpace(normalizedTo))
                throw new ArgumentException("dateTo is required.", nameof(dateTo));

            var res = await _api.QueryAsync(
                normalizedFrom,
                normalizedTo,
                whCd,
                itemCode,
                ct).ConfigureAwait(false);

            if (!res.Ok)
                throw new InvalidOperationException($"inventory/query failed. {res.Error ?? "(no error message)"}");

            return res.Rows;
        }

        public async Task<ManualAdjustResultDto> ManualAdjustAsync(
            ManualAdjustCommandDto command,
            CancellationToken ct = default)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));

            var baseDate = NormalizeDate(command.BaseDate);
            if (string.IsNullOrWhiteSpace(baseDate))
                throw new ArgumentException("BaseDate is required.", nameof(command));

            var whCd = (command.WhCd ?? "").Trim();
            if (string.IsNullOrWhiteSpace(whCd))
                throw new ArgumentException("WhCd is required.", nameof(command));

            var itemCode = (command.ItemCode ?? "").Trim();
            if (string.IsNullOrWhiteSpace(itemCode))
                throw new ArgumentException("ItemCode is required.", nameof(command));

            var worker = (command.Worker ?? "").Trim();
            if (string.IsNullOrWhiteSpace(worker))
                throw new ArgumentException("Worker is required.", nameof(command));

            var req = new
            {
                base_date = baseDate,
                wh_cd = whCd,
                item_code = itemCode,
                item_name = string.IsNullOrWhiteSpace(command.ItemName) ? null : command.ItemName.Trim(),
                delta_qty = command.DeltaQty,
                worker = worker,
                expected_version = command.ExpectedVersion,
                reason = string.IsNullOrWhiteSpace(command.Reason) ? null : command.Reason.Trim(),
                note = string.IsNullOrWhiteSpace(command.Note) ? null : command.Note.Trim(),
                client_id = string.IsNullOrWhiteSpace(command.ClientId) ? null : command.ClientId.Trim(),
                request_id = string.IsNullOrWhiteSpace(command.RequestId) ? null : command.RequestId.Trim(),
                adjustment_type = command.AdjustmentType.ToString()
            };

            var res = await _api.PostAsync<ManualAdjustResponse>("/inventory/manual-adjust", req, ct).ConfigureAwait(false);

            if (!res.Ok)
                throw new InvalidOperationException($"inventory/manual-adjust failed. {res.Error ?? "(no error message)"}");

            return new ManualAdjustResultDto
            {
                Ok = true,
                Duplicated = res.Duplicated,
                SnapshotId = res.SnapshotId,
                Qty = res.Qty,
                Version = res.Version
            };
        }

        public async Task<ActualStockResultDto> SaveActualStockAsync(
            ActualStockCommandDto command,
            CancellationToken ct = default)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));

            var baseDate = NormalizeDate(command.BaseDate);
            if (string.IsNullOrWhiteSpace(baseDate))
                throw new ArgumentException("BaseDate is required.", nameof(command));

            var whCd = (command.WhCd ?? "").Trim();
            if (string.IsNullOrWhiteSpace(whCd))
                throw new ArgumentException("WhCd is required.", nameof(command));

            var itemCode = (command.ItemCode ?? "").Trim();
            if (string.IsNullOrWhiteSpace(itemCode))
                throw new ArgumentException("ItemCode is required.", nameof(command));

            var worker = (command.Worker ?? "").Trim();
            if (string.IsNullOrWhiteSpace(worker))
                throw new ArgumentException("Worker is required.", nameof(command));

            if (command.ActualQty < 0)
                throw new ArgumentOutOfRangeException(nameof(command.ActualQty), "ActualQty must be >= 0.");

            var req = new
            {
                base_date = baseDate,
                wh_cd = whCd,
                item_code = itemCode,
                item_name = string.IsNullOrWhiteSpace(command.ItemName) ? null : command.ItemName.Trim(),
                actual_qty = command.ActualQty,
                worker = worker,
                expected_version = command.ExpectedVersion,
                note = string.IsNullOrWhiteSpace(command.Note) ? null : command.Note.Trim(),
                client_id = string.IsNullOrWhiteSpace(command.ClientId) ? null : command.ClientId.Trim(),
                request_id = string.IsNullOrWhiteSpace(command.RequestId) ? null : command.RequestId.Trim()
            };

            var res = await _api.PostAsync<ActualStockResponse>("/inventory/actual-stock/save", req, ct).ConfigureAwait(false);

            if (!res.Ok)
                throw new InvalidOperationException($"inventory/actual-stock/save failed. {res.Error ?? "(no error message)"}");

            return new ActualStockResultDto
            {
                Ok = true,
                Duplicated = res.Duplicated,
                SnapshotId = res.SnapshotId,
                Qty = res.Qty,
                Version = res.Version
            };
        }
    }
}