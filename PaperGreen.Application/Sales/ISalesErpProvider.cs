#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Application.Sales
{
    // ERP에서 판매 데이터를 읽어오는 인터페이스
    public interface ISalesErpProvider
    {
        string ProviderName { get; }

        Task<IReadOnlyList<SalesDailyRecordDto>> GetDailySalesAsync(
            DateOnly salesDate,
            string? whCd = null,
            CancellationToken ct = default);
    }
}