#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Application.Sales.Services
{
    /// <summary>
    /// ERP 판매 일자 집계 조회 -> 중앙 DB 저장
    /// 저장 데이터는 sales_date 의미로 유지
    /// </summary>
    public sealed class SalesSyncAppService
    {
        private readonly ISalesErpProvider _erpProvider;
        private readonly ISalesCentralRepository _centralRepository;

        public SalesSyncAppService(
            ISalesErpProvider erpProvider,
            ISalesCentralRepository centralRepository)
        {
            _erpProvider = erpProvider ?? throw new ArgumentNullException(nameof(erpProvider));
            _centralRepository = centralRepository ?? throw new ArgumentNullException(nameof(centralRepository));
        }

        /// <summary>
        /// runDate 기준 전일 판매데이터를 동기화함
        /// 예시: runDate = 2026-03-11 -> salesDate = 2026-03-10
        /// </summary>
        public async Task<int> SyncPreviousDayAsync(
            DateOnly runDate,
            string? whCd,
            string? worker,
            bool isForced,
            CancellationToken ct = default)
        {
            var salesDate = runDate.AddDays(-1);
            var correlationId = Guid.NewGuid().ToString("N");

            var rows = await _erpProvider.GetDailySalesAsync(
                salesDate,
                string.IsNullOrWhiteSpace(whCd) ? null : whCd.Trim(),
                ct).ConfigureAwait(false);

            var normalized = rows
                .Where(x => !string.IsNullOrWhiteSpace(x.WhCd))
                .Where(x => !string.IsNullOrWhiteSpace(x.ItemCode))
                .GroupBy(x => new
                {
                    WhCd = x.WhCd.Trim(),
                    ItemCode = x.ItemCode.Trim()
                })
                .Select(g =>
                {
                    var first = g.First();

                    return new SalesDailyRecordDto
                    {
                        SalesDate = salesDate,
                        WhCd = g.Key.WhCd,
                        ItemCode = g.Key.ItemCode,
                        ItemName = string.IsNullOrWhiteSpace(first.ItemName) ? null : first.ItemName.Trim(),
                        Qty = g.Sum(x => x.Qty < 0 ? 0m : x.Qty),
                        SourceSystem = _erpProvider.ProviderName,
                        SyncCorrelationId = correlationId,
                        SyncedAtUtc = DateTimeOffset.UtcNow
                    };
                })
                .ToArray();

            return await _centralRepository.UpsertDailyAsync(
                salesDate,
                normalized,
                _erpProvider.ProviderName,
                correlationId,
                isForced,
                worker,
                ct).ConfigureAwait(false);
        }
    }
}