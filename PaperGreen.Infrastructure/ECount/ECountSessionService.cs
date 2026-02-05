#nullable enable
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using PaperGreen.Domain.Interfaces;

namespace PaperGreen.Infrastructure.ECount;

public sealed class ECountSessionService : IECountSessionService
{
    private readonly IECountClient _client;
    private readonly ECountOptions _options;

    private readonly SemaphoreSlim _mutex = new(1, 1);

    private string? _zone;
    private string? _sessionId;
    private DateTimeOffset _issuedAtUtc;

    public ECountSessionService(IECountClient client, ECountOptions options)
    {
        _client = client;
        _options = options;
    }

    public async Task<ECountSessionContext> GetSessionAsync(CancellationToken ct = default)
    {
        if (IsValid())
            return new ECountSessionContext(_zone!, _sessionId!);

        await _mutex.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (IsValid())
                return new ECountSessionContext(_zone!, _sessionId!);

            var finalZone = await ResolveZoneOrFetchAsync(ct).ConfigureAwait(false);

            var sessionId = await _client.LoginAndGetSessionIdAsync(
                companyNo: _options.CompanyNo,
                userId: _options.UserId,
                apiCertKey: _options.ApiCertKey,
                zone: finalZone,
                lanType: _options.LanType,
                ct: ct).ConfigureAwait(false);

            if (string.IsNullOrWhiteSpace(sessionId))
                throw new InvalidOperationException("SESSION_ID 획득 실패: Login 응답에서 SESSION_ID가 비어 있습니다.");

            _zone = finalZone;
            _sessionId = sessionId.Trim();
            _issuedAtUtc = DateTimeOffset.UtcNow;

            return new ECountSessionContext(_zone, _sessionId);
        }
        catch
        {
            Invalidate();
            throw;
        }
        finally
        {
            _mutex.Release();
        }
    }

    public void Invalidate()
    {
        _zone = null;
        _sessionId = null;
        _issuedAtUtc = default;
    }

    private bool IsValid()
    {
        if (string.IsNullOrWhiteSpace(_zone) || string.IsNullOrWhiteSpace(_sessionId))
            return false;

        var ttl = TryGetSessionTtlOrDefault();
        var age = DateTimeOffset.UtcNow - _issuedAtUtc;
        return age < ttl;
    }

    private TimeSpan TryGetSessionTtlOrDefault()
    {
        return TimeSpan.FromMinutes(25);
    }

    private async Task<string> ResolveZoneOrFetchAsync(CancellationToken ct)
    {
        var forced = GetForcedZoneFromOptions();
        if (!string.IsNullOrWhiteSpace(forced))
            return ECountEndpointResolver.NormalizeZone(forced);

        var json = await _client.GetZoneJsonAsync(_options.CompanyNo, ct).ConfigureAwait(false);
        var zone = ExtractZoneFromJson(json);

        if (string.IsNullOrWhiteSpace(zone))
        {
            throw new InvalidOperationException(
                "ZONE 결정 실패: 옵션에 ZONE이 비어있고, Zone API 응답에서 ZONE 값을 찾지 못했습니다.\n\n" +
                "Zone API Raw Response:\n" + json);
        }

        return ECountEndpointResolver.NormalizeZone(zone);
    }

    private string? GetForcedZoneFromOptions()
    {
        var t = _options.GetType();

        var p1 = t.GetProperty("ZoneOverride");
        if (p1 is not null)
        {
            var v = p1.GetValue(_options) as string;
            if (!string.IsNullOrWhiteSpace(v)) return v;
        }

        var p2 = t.GetProperty("Zone");
        if (p2 is not null)
        {
            var v = p2.GetValue(_options) as string;
            if (!string.IsNullOrWhiteSpace(v)) return v;
        }

        return null;
    }

    private static string? ExtractZoneFromJson(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return FindStringByKeyRecursive(doc.RootElement, "ZONE");   // ZONE 키 재귀 탐색
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? FindStringByKeyRecursive(JsonElement element, string key)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var prop in element.EnumerateObject())
                {
                    if (string.Equals(prop.Name, key, StringComparison.OrdinalIgnoreCase))
                    {
                        if (prop.Value.ValueKind == JsonValueKind.String)
                            return prop.Value.GetString();

                        return prop.Value.ToString();
                    }

                    var found = FindStringByKeyRecursive(prop.Value, key);
                    if (!string.IsNullOrWhiteSpace(found))
                        return found;
                }
                break;

            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    var found = FindStringByKeyRecursive(item, key);
                    if (!string.IsNullOrWhiteSpace(found))
                        return found;
                }
                break;
        }

        return null;
    }
}