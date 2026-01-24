#nullable enable
using System;
using System.Net;

namespace PaperGreen.Infrastructure.ECount;

public sealed class ECountApiException : Exception
{
    public HttpStatusCode StatusCode { get; }
    public string Url { get; }
    public string? ResponseBody { get; }

    public ECountApiException(HttpStatusCode statusCode, string url, string? responseBody, string? message = null, Exception? inner = null)
        : base(message ?? $"E-Count API request failed. HTTP {(int)statusCode} {statusCode}. URL: {url}", inner)
    {
        StatusCode = statusCode;
        Url = url;
        ResponseBody = responseBody;
    }
}