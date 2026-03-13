#nullable enable
using PaperGreen.Application.Sales;
using PaperGreen.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Infrastructure.ECount.Sales
{
    public sealed class ECountSalesErpProvider : ISalesErpProvider
    {
        private readonly IECountClient _client;
        private readonly IECountSessionService _sessionService;

        public string ProviderName => "E-Count";

        public ECountSalesErpProvider(
            IECountClient client,
            IECountSessionService sessionService)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _sessionService = sessionService ?? throw new ArgumentNullException(nameof(sessionService));
        }

        public async Task<IReadOnlyList<SalesDailyRecordDto>> GetDailySalesAsync(
            DateOnly salesDate,
            string? whCd = null,
            CancellationToken ct = default)
        {
            _ = _client;
            _ = await _sessionService.GetSessionAsync(ct).ConfigureAwait(false);

            // TODO:
            // 1. IECountClient에 판매 조회용 메서드 추가
            // 2. salesDate.ToString("yyyyMMdd") 기준으로 E-Count 판매 API 호출
            // 3. 응답 JSON을 SalesDailyRecordDto 목록으로 매핑
            // 4. whCd 필터가 있으면 E-Count 파라미터 또는 후처리 필터 적용

            throw new NotSupportedException(
                "E-Count 판매 조회 API 구현이 아직 연결되지 않았습니다. " +
                "판매 API 응답 샘플(JSON)과 호출 스펙이 확인되면 이 구현체를 완성할 수 있습니다.");
        }
    }
}