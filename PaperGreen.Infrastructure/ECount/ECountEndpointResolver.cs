#nullable enable
using System;

namespace PaperGreen.Infrastructure.ECount;

public static class ECountEndpointResolver
{
    public static string NormalizeZone(string? zone)
        => string.IsNullOrWhiteSpace(zone) ? "" : zone.Trim().ToUpperInvariant();

    private static string BaseHost(ECountEnvironment env)
        => env == ECountEnvironment.Test ? "sboapi" : "oapi";

    public static string GetZoneUrl(ECountEnvironment env)
        => $"https://{BaseHost(env)}.ecount.com/OAPI/V2/Zone";

    public static string GetLoginUrl(ECountEnvironment env, string zone)
    {
        zone = NormalizeZone(zone);
        if (string.IsNullOrWhiteSpace(zone))
            throw new InvalidOperationException("ZONE이 비어있습니다. Zone API 결과를 확인하세요.");

        return $"https://{BaseHost(env)}{zone}.ecount.com/OAPI/V2/OAPILogin";
    }

    public static string GetInventoryBalanceByLocationUrl(ECountEnvironment env, string zone, string sessionId)
    {
        zone = NormalizeZone(zone);
        if (string.IsNullOrWhiteSpace(zone))
            throw new InvalidOperationException("ZONE이 비어있습니다. InventoryBalance 호출 전 Zone을 확인하세요.");

        if (string.IsNullOrWhiteSpace(sessionId))
            throw new InvalidOperationException("SESSION_ID가 비어있습니다. 로그인 흐름을 확인하세요.");

        // SESSION_ID는 query string으로 들어가며 ':' 같은 문자가 있어 URL 인코딩이 필요함
        var sid = Uri.EscapeDataString(sessionId.Trim());
        return $"https://{BaseHost(env)}{zone}.ecount.com/OAPI/V2/InventoryBalance/GetListInventoryBalanceStatusByLocation?SESSION_ID={sid}";
    }
}