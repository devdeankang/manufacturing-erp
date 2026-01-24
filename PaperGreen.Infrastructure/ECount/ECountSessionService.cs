#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;
using PaperGreen.Domain.Interfaces;

namespace PaperGreen.Infrastructure.ECount;

public sealed class ECountSessionService
{
    private readonly IECountClient _client;
    private readonly ECountOptions _options;

    private readonly SemaphoreSlim _mutex = new(1, 1);

    private string? _zone;
    private string? _sessionId;
    private DateTimeOffset _issuedAtUtc;
    private readonly TimeSpan _ttl = TimeSpan.FromMinutes(20);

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

            var zoneTask = ResolveZoneOrFetchAsync(ct);
            var finalZone = await zoneTask.ConfigureAwait(false);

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
            _sessionId = sessionId;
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

        var age = DateTimeOffset.UtcNow - _issuedAtUtc;
        return age < _ttl;
    }

    private Task<string> ResolveZoneOrFetchAsync(CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(_options.ZoneOverride))
            return Task.FromResult(_options.ZoneOverride!.Trim().Replace("{", "").Replace("}", ""));

        return _client.GetZoneAsync(_options.CompanyNo, ct);
    }
}

public readonly record struct ECountSessionContext(string Zone, string SessionId);