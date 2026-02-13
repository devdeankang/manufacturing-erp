#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Domain.Sync.Repositories
{
    public interface ISyncLogRepository
    {
        Task AppendAsync(SyncLog log, CancellationToken ct = default);
        Task<SyncLog?> GetAsync(Guid logId, CancellationToken ct = default);
        Task<IReadOnlyList<SyncLog>> GetByCorrelationIdAsync(string correlationId, CancellationToken ct = default);
        Task<IReadOnlyList<SyncLog>> GetRecentAsync(int take, CancellationToken ct = default);
    }
}