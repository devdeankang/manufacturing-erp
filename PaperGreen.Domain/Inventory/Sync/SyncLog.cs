#nullable enable
using System;

namespace PaperGreen.Domain.Sync
{
    public enum SyncStatus
    {
        Running = 0,
        Succeeded = 1,
        Failed = 2
    }

    public sealed class SyncLog
    {
        public Guid Id { get; }
        public string CorrelationId { get; }
        public string SourceSystem { get; }
        public DateOnly BaseDate { get; }
        public DateTimeOffset StartedAtUtc { get; }
        public DateTimeOffset? FinishedAtUtc { get; }
        public SyncStatus Status { get; }

        public bool IsForced { get; }
        public string? Worker { get; }
        public string? Message { get; }
        public string? Error { get; }

        public int? ApplyCount { get; }
        public int? ConflictCount { get; }
        public int? ExcludedCount { get; }

        public SyncLog(
            Guid id,
            string correlationId,
            string sourceSystem,
            DateOnly baseDate,
            DateTimeOffset startedAtUtc,
            DateTimeOffset? finishedAtUtc,
            SyncStatus status,
            bool isForced,
            string? worker,
            string? message,
            string? error,
            int? applyCount,
            int? conflictCount,
            int? excludedCount)
        {
            if (string.IsNullOrWhiteSpace(correlationId))
                throw new ArgumentException("CorrelationId는 비어 있을 수 없습니다.", nameof(correlationId));
            if (string.IsNullOrWhiteSpace(sourceSystem))
                throw new ArgumentException("SourceSystem은 비어 있을 수 없습니다.", nameof(sourceSystem));

            Id = id;
            CorrelationId = correlationId.Trim();
            SourceSystem = sourceSystem.Trim();
            BaseDate = baseDate;
            StartedAtUtc = startedAtUtc;
            FinishedAtUtc = finishedAtUtc;
            Status = status;

            IsForced = isForced;
            Worker = string.IsNullOrWhiteSpace(worker) ? null : worker.Trim();
            Message = string.IsNullOrWhiteSpace(message) ? null : message.Trim();
            Error = string.IsNullOrWhiteSpace(error) ? null : error.Trim();

            ApplyCount = applyCount;
            ConflictCount = conflictCount;
            ExcludedCount = excludedCount;
        }

        public static SyncLog Started(string correlationId, string sourceSystem, DateOnly baseDate, bool isForced, string? worker)
            => new(
                id: Guid.NewGuid(),
                correlationId: correlationId,
                sourceSystem: sourceSystem,
                baseDate: baseDate,
                startedAtUtc: DateTimeOffset.UtcNow,
                finishedAtUtc: null,
                status: SyncStatus.Running,
                isForced: isForced,
                worker: worker,
                message: "Sync started.",
                error: null,
                applyCount: null,
                conflictCount: null,
                excludedCount: null);

        public SyncLog FinishSuccess(int applyCount, int conflictCount, int excludedCount, string? message = null)
            => new(
                id: Id,
                correlationId: CorrelationId,
                sourceSystem: SourceSystem,
                baseDate: BaseDate,
                startedAtUtc: StartedAtUtc,
                finishedAtUtc: DateTimeOffset.UtcNow,
                status: SyncStatus.Succeeded,
                isForced: IsForced,
                worker: Worker,
                message: message ?? "Sync succeeded.",
                error: null,
                applyCount: applyCount,
                conflictCount: conflictCount,
                excludedCount: excludedCount);

        public SyncLog FinishFailed(string error, string? message = null)
            => new(
                id: Id,
                correlationId: CorrelationId,
                sourceSystem: SourceSystem,
                baseDate: BaseDate,
                startedAtUtc: StartedAtUtc,
                finishedAtUtc: DateTimeOffset.UtcNow,
                status: SyncStatus.Failed,
                isForced: IsForced,
                worker: Worker,
                message: message ?? "Sync failed.",
                error: error,
                applyCount: null,
                conflictCount: null,
                excludedCount: null);
    }
}