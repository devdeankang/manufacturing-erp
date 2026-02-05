#nullable enable
using PaperGreen.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace PaperGreen.Infrastructure.ECount;

public sealed class ECountClient : IECountClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _http;
    private readonly ECountOptions _options;
    private readonly ILogger<ECountClient> _log;

    public ECountClient(HttpClient http, ECountOptions options, ILogger<ECountClient> log)
    {
        _http = http;
        _options = options;
        _log = log;
    }

    public async Task<string> GetZoneJsonAsync(string companyNo, CancellationToken ct = default)
    {
        var trimmedCompanyNo = (companyNo ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmedCompanyNo))
            throw new InvalidOperationException("COM_CODE가 비어있습니다. 회사코드를 확인하세요.");

        var url = ECountEndpointResolver.GetZoneUrl(_options.Environment);

        var body = new Dictionary<string, object?>
        {
            ["COM_CODE"] = trimmedCompanyNo
        };

        _log.LogInformation("[ECOUNT][ZONE URL] {Url}", url);
        _log.LogInformation("[ECOUNT][ZONE REQ] {Json}", JsonSerializer.Serialize(body, JsonOptions));

        var json = await PostJsonAsync(url, body, ct).ConfigureAwait(false);

        _log.LogInformation("[ECOUNT][ZONE RES RAW] {Json}", json);

        EnsureEcountSuccessOrThrow(json, endpointName: "ZONE");
        return json;
    }

    public async Task<string> LoginAndGetSessionIdAsync(
        string companyNo,
        string userId,
        string apiCertKey,
        string zone,
        string lanType = "ko-KR",
        CancellationToken ct = default)
    {
        var trimmedCompanyNo = (companyNo ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmedCompanyNo))
            throw new InvalidOperationException("COM_CODE가 비어있습니다. 회사코드를 확인하세요.");

        var trimmedUserId = (userId ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmedUserId))
            throw new InvalidOperationException("USER_ID가 비어있습니다. (User Key라면 USER_ID 필수)");

        var trimmedApiCertKey = (apiCertKey ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmedApiCertKey))
            throw new InvalidOperationException("API_CERT_KEY가 비어있습니다. 인증키를 확인하세요.");

        zone = ECountEndpointResolver.NormalizeZone(zone);
        var url = ECountEndpointResolver.GetLoginUrl(_options.Environment, zone);

        var body = new Dictionary<string, object?>
        {
            ["COM_CODE"] = trimmedCompanyNo,
            ["USER_ID"] = trimmedUserId,
            ["API_CERT_KEY"] = trimmedApiCertKey,
            ["ZONE"] = zone,
            ["LAN_TYPE"] = string.IsNullOrWhiteSpace(lanType) ? "ko-KR" : lanType.Trim(),
        };

        _log.LogInformation("[ECOUNT][LOGIN URL] {Url}", url);
        _log.LogInformation("[ECOUNT][LOGIN REQ] {Json}", JsonSerializer.Serialize(body, JsonOptions));

        var json = await PostJsonAsync(url, body, ct).ConfigureAwait(false);

        _log.LogInformation("[ECOUNT][LOGIN RES RAW] {Json}", json);

        EnsureEcountLoginSuccessOrThrow(json);

        var sessionId = ExtractString(json, "Data", "Datas", "SESSION_ID");
        if (string.IsNullOrWhiteSpace(sessionId))
            throw new InvalidOperationException("SESSION_ID 추출 실패: Login 응답에서 Data.Datas.SESSION_ID를 찾지 못했습니다.");

        return sessionId.Trim();
    }

    public async Task<string> GetInventoryBalanceStatusByLocationJsonAsync(
        string zone,
        string sessionId,
        string baseDate,
        string? prodCd = null,
        string? whCd = null,
        string? balFlag = null,
        string? delGubun = null,
        string? delLocationYn = null,
        CancellationToken ct = default)
    {
        zone = ECountEndpointResolver.NormalizeZone(zone);
        sessionId = (sessionId ?? "").Trim();
        baseDate = (baseDate ?? "").Trim();

        if (string.IsNullOrWhiteSpace(baseDate))
            throw new InvalidOperationException("BASE_DATE가 비어있습니다. (예: 20260203)");

        var url = ECountEndpointResolver.GetInventoryBalanceByLocationUrl(_options.Environment, zone, sessionId);

        var body = new Dictionary<string, object?>
        {
            ["BASE_DATE"] = baseDate
        };

        if (!string.IsNullOrWhiteSpace(prodCd)) body["PROD_CD"] = prodCd.Trim();
        if (!string.IsNullOrWhiteSpace(whCd)) body["WH_CD"] = whCd.Trim();
        if (!string.IsNullOrWhiteSpace(balFlag)) body["BAL_FLAG"] = balFlag.Trim();
        if (!string.IsNullOrWhiteSpace(delGubun)) body["DEL_GUBUN"] = delGubun.Trim();
        if (!string.IsNullOrWhiteSpace(delLocationYn)) body["DEL_LOCATION_YN"] = delLocationYn.Trim();

        _log.LogInformation("[ECOUNT][INV URL] {Url}", url);
        _log.LogInformation("[ECOUNT][INV REQ] {Json}", JsonSerializer.Serialize(body, JsonOptions));

        var json = await PostJsonAsync(url, body, ct).ConfigureAwait(false);

        _log.LogInformation("[ECOUNT][INV RES RAW] {Json}", json);

        EnsureEcountSuccessOrThrow(json, endpointName: "InventoryBalance");
        return json;
    }


    // HTTP Helper
    private async Task<string> PostJsonAsync(string url, object body, CancellationToken ct)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(body, JsonOptions), Encoding.UTF8, "application/json")
        };

        using var res = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        var json = await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

        if (!res.IsSuccessStatusCode)
            throw new ECountApiException($"HTTP {(int)res.StatusCode} {res.ReasonPhrase} (E-Count 호출 실패)", rawJson: json);

        return json;
    }

    // 성공체크 및 파싱
    private static void EnsureEcountSuccessOrThrow(string json, string endpointName)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var status = TryGetStatusAsString(root);
            if (!string.Equals(status, "200", StringComparison.OrdinalIgnoreCase))
            {
                var msg = TryExtractBestErrorMessage(root) ?? "E-Count 응답 Status가 200이 아닙니다.";
                var traceId = TryGetString(root, "Data", "TRACE_ID");
                throw new ECountApiException($"[{endpointName}] {msg} (Status={status ?? "null"})", rawJson: json, traceId: traceId);
            }
        }
        catch (JsonException je)
        {
            throw new ECountApiException($"[{endpointName}] 응답 JSON 파싱 실패: {je.Message}", rawJson: json);
        }
    }

    private static void EnsureEcountLoginSuccessOrThrow(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var status = TryGetStatusAsString(root);
        if (!string.Equals(status, "200", StringComparison.OrdinalIgnoreCase))
        {
            var msg = TryExtractBestErrorMessage(root) ?? "E-Count Login 응답 Status가 200이 아닙니다.";
            var traceId = TryGetString(root, "Data", "TRACE_ID");
            throw new ECountApiException($"[LOGIN] {msg} (Status={status ?? "null"})", rawJson: json, traceId: traceId);
        }
    }

    private static string? TryGetStatusAsString(JsonElement root)
    {
        if (root.TryGetProperty("Status", out var s))
        {
            return s.ValueKind switch
            {
                JsonValueKind.Number => s.GetInt32().ToString(),
                JsonValueKind.String => s.GetString(),
                _ => s.ToString()
            };
        }
        return null;
    }

    private static string? TryExtractBestErrorMessage(JsonElement root)
    {
        var m1 = TryGetString(root, "Data", "message");
        if (!string.IsNullOrWhiteSpace(m1)) return m1;

        var m2 = TryGetString(root, "Data", "Message");
        if (!string.IsNullOrWhiteSpace(m2)) return m2;

        var m3 = TryGetString(root, "Data", "Data", "message");
        if (!string.IsNullOrWhiteSpace(m3)) return m3;

        return null;
    }

    private static string? TryGetString(JsonElement root, params string[] path)
    {
        var cur = root;
        foreach (var p in path)
        {
            if (!cur.TryGetProperty(p, out var next))
                return null;
            cur = next;
        }
        return cur.ValueKind == JsonValueKind.String ? cur.GetString() : cur.ToString();
    }

    private static string ExtractString(string json, params string[] path)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var cur = root;
        foreach (var p in path)
        {
            if (!cur.TryGetProperty(p, out var next))
                return "";
            cur = next;
        }

        return cur.ValueKind == JsonValueKind.String ? (cur.GetString() ?? "") : cur.ToString();
    }
}