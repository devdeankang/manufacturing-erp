#nullable enable
using System;

namespace PaperGreen.Infrastructure.ECount;

public sealed class ECountApiException : Exception
{
    public string? TraceId { get; }
    public string? RawJson { get; }

    public ECountApiException(string message, string? rawJson = null, string? traceId = null, Exception? inner = null)
        : base(message, inner)
    {
        RawJson = rawJson;
        TraceId = traceId;
    }
}