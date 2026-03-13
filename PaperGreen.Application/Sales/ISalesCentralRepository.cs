#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Application.Sales
{
    public interface ISalesCentralRepository
    {
        Task<IReadOnlyList<SalesDailyRecordDto>> QueryDailyAsync(
            DateOnly salesDate,
            string? whCd = null,
            string? itemCode = null,
            CancellationToken ct = default);

        Task<decimal> GetQtyAsync(
            DateOnly salesDate,
            string whCd,
            string itemCode,
            CancellationToken ct = default);

        Task<int> UpsertDailyAsync(
            DateOnly salesDate,
            IReadOnlyCollection<SalesDailyRecordDto> rows,
            string sourceSystem,
            string correlationId,
            bool isForced,
            string? worker,
            CancellationToken ct = default);
    }
}