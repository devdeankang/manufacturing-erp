#nullable enable
using PaperGreen.Domain.Sync;
using PaperGreen.Domain.Sync.Repositories;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Infrastructure.Persistence.InMemory
{
    public sealed class InMemorySyncLogRepository : ISyncLogRepository
    {
        private readonly ConcurrentDictionary<Guid, SyncLog> _byId = new();

        public Task AppendAsync(SyncLog log, CancellationToken ct = default)
        {
            if (log is null) throw new ArgumentNullException(nameof(log));
            ct.ThrowIfCancellationRequested();

            _byId[log.Id] = log;
            return Task.CompletedTask;
        }

        public Task<SyncLog?> GetAsync(Guid logId, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            _byId.TryGetValue(logId, out var log);
            return Task.FromResult(log);
        }

        public Task<IReadOnlyList<SyncLog>> GetByCorrelationIdAsync(string correlationId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(correlationId))
                throw new ArgumentException("correlationId is required.", nameof(correlationId));

            ct.ThrowIfCancellationRequested();

            var list = _byId.Values
                .Where(x => x.CorrelationId == correlationId.Trim())
                .OrderBy(x => x.StartedAtUtc)
                .ToList()
                .AsReadOnly();

            return Task.FromResult((IReadOnlyList<SyncLog>)list);
        }

        public Task<IReadOnlyList<SyncLog>> GetRecentAsync(int take, CancellationToken ct = default)
        {
            if (take <= 0) throw new ArgumentOutOfRangeException(nameof(take));
            ct.ThrowIfCancellationRequested();

            var list = _byId.Values
                .OrderByDescending(x => x.FinishedAtUtc ?? x.StartedAtUtc)
                .Take(take)
                .ToList()
                .AsReadOnly();

            return Task.FromResult((IReadOnlyList<SyncLog>)list);
        }
    }
}