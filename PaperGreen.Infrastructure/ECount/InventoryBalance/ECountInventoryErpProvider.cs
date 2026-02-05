#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PaperGreen.Domain.Interfaces;
using PaperGreen.Domain.Inventory;

namespace PaperGreen.Infrastructure.ECount.InventoryBalance
{
    public sealed class ECountInventoryErpProvider : IInventoryErpProvider
    {
        private readonly IECountClient _client;
        private readonly IECountSessionService _sessionService;

        public string ProviderName => "E-Count";

        public ECountInventoryErpProvider(
            IECountClient client,
            IECountSessionService sessionService)
        {
            _client = client;
            _sessionService = sessionService;
        }

        public async Task<IReadOnlyList<InventorySnapshotItem>> GetInventorySnapshotAsync(
            DateOnly baseDate,
            IReadOnlyCollection<string>? locationCodes = null,
            IReadOnlyCollection<string>? productCodes = null,
            CancellationToken cancellationToken = default)
        {
            // E-Count API 파라미터 특성상 1개만 전달(우선사용)
            string? whCd = FirstOrNull(locationCodes);
            string? prodCd = FirstOrNull(productCodes);

            var ctx = await _sessionService.GetSessionAsync(cancellationToken).ConfigureAwait(false);

            var json = await _client.GetInventoryBalanceStatusByLocationJsonAsync(
                zone: ctx.Zone,
                sessionId: ctx.SessionId,
                baseDate: baseDate.ToString("yyyyMMdd"),
                prodCd: prodCd,
                whCd: whCd,
                balFlag: null,
                delGubun: null,
                delLocationYn: null,
                ct: cancellationToken).ConfigureAwait(false);

            var mapped = PaperGreen.Infrastructure.ECount.ECountInventoryBalanceMapper.MapToSnapshotItems(
                json: json,
                baseDate: baseDate,
                syncedAtUtc: DateTimeOffset.UtcNow,
                sourceSystem: ProviderName);

            return mapped.Items.ToArray();
        }

        public async Task<ErpHealthCheckResult> CheckHealthAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var ctx = await _sessionService.GetSessionAsync(cancellationToken).ConfigureAwait(false);
                var today = DateOnly.FromDateTime(DateTime.Today);

                _ = await _client.GetInventoryBalanceStatusByLocationJsonAsync(
                    zone: ctx.Zone,
                    sessionId: ctx.SessionId,
                    baseDate: today.ToString("yyyyMMdd"),
                    prodCd: null,
                    whCd: null,
                    balFlag: null,
                    delGubun: null,
                    delLocationYn: null,
                    ct: cancellationToken).ConfigureAwait(false);

                return new ErpHealthCheckResult(true, "E-Count API 연결 정상");
            }
            catch (Exception ex)
            {
                return new ErpHealthCheckResult(false, "E-Count API 연결 실패", ex);
            }
        }

        private static string? FirstOrNull(IReadOnlyCollection<string>? values)
        {
            if (values is null || values.Count == 0) return null;
            return values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim();
        }
    }
}