#nullable enable
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using PaperGreen.Domain.Interfaces;

namespace PaperGreen.Infrastructure.ECount;

public sealed class ECountClient : IECountClient
{
    private readonly HttpClient _http;

    public ECountClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<string> GetZoneAsync(string companyNo, CancellationToken ct = default)
    {
        var url = "https://sboapi.ecount.com/OAPI/V2/Zone";

        var body = new
        {
            COM_CODE = (companyNo ?? string.Empty).Trim(),
        };

        var json = await PostJsonAsync(url, body, ct).ConfigureAwait(false);
        var zone = ExtractStringFromData(json, "ZONE");

        if (string.IsNullOrWhiteSpace(zone))
            throw new InvalidOperationException("ZONE 추출 실패: Zone API 응답에서 Data.ZONE을 찾지 못했습니다.");

        return zone.Trim().Replace("{", "").Replace("}", "");
    }

    public async Task<string> LoginAndGetSessionIdAsync(
        string companyNo,
        string userId,
        string apiCertKey,
        string zone,
        string lanType = "ko-KR",
        CancellationToken ct = default)
    {
        zone = (zone ?? string.Empty).Trim().Replace("{", "").Replace("}", "");
        var url = $"https://sboapi{zone}.ecount.com/OAPI/V2/OAPILogin";

        var body = new
        {
            COM_CODE = (companyNo ?? string.Empty).Trim(),
            USER_ID = (userId ?? string.Empty).Trim(),
            API_CERT_KEY = (apiCertKey ?? string.Empty).Trim(),
            LAN_TYPE = (lanType ?? string.Empty).Trim(),
            ZONE = zone
        };

        var json = await PostJsonAsync(url, body, ct).ConfigureAwait(false);
        var sessionId = ExtractStringFromData(json, "SESSION_ID");

        if (string.IsNullOrWhiteSpace(sessionId))
            throw new InvalidOperationException("SESSION_ID 추출 실패: Login 응답에서 Data.SESSION_ID를 찾지 못했습니다.");

        return sessionId.Trim();
    }

    public async Task<string> GetBasicProductsListJsonAsync(
        string zone,
        string sessionId,
        string? prodCd = null,
        string? prodType = null,
        string? commaFlag = null,
        string? fromProdCd = null,
        string? toProdCd = null,
        CancellationToken ct = default)
    {
        zone = (zone ?? "").Trim();
        sessionId = (sessionId ?? "").Trim();

        var url =
            $"https://sboapi{zone}.ecount.com/OAPI/V2/InventoryBasic/GetBasicProductsList" +
            $"?SESSION_ID={Uri.EscapeDataString(sessionId)}";

        var body = new Dictionary<string, object?>();

        if (!string.IsNullOrWhiteSpace(prodCd)) body["PROD_CD"] = prodCd.Trim();
        if (!string.IsNullOrWhiteSpace(prodType)) body["PROD_TYPE"] = prodType.Trim();
        if (!string.IsNullOrWhiteSpace(commaFlag)) body["COMMA_FLAG"] = commaFlag.Trim();
        if (!string.IsNullOrWhiteSpace(fromProdCd)) body["FROM_PROD_CD"] = fromProdCd.Trim();
        if (!string.IsNullOrWhiteSpace(toProdCd)) body["TO_PROD_CD"] = toProdCd.Trim();

        return await PostJsonAsync(url, body, ct).ConfigureAwait(false);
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
        zone = (zone ?? "").Trim();
        sessionId = (sessionId ?? "").Trim();
        baseDate = (baseDate ?? "").Trim();

        var url =
            $"https://sboapi{zone}.ecount.com/OAPI/V2/InventoryBalance/GetListInventoryBalanceStatusByLocation" +
            $"?SESSION_ID={Uri.EscapeDataString(sessionId)}";

        var body = new Dictionary<string, object?>
        {
            ["BASE_DATE"] = baseDate
        };

        if (!string.IsNullOrWhiteSpace(prodCd)) body["PROD_CD"] = prodCd.Trim();
        if (!string.IsNullOrWhiteSpace(whCd)) body["WH_CD"] = whCd.Trim();
        if (!string.IsNullOrWhiteSpace(balFlag)) body["BAL_FLAG"] = balFlag.Trim();
        if (!string.IsNullOrWhiteSpace(delGubun)) body["DEL_GUBUN"] = delGubun.Trim();
        if (!string.IsNullOrWhiteSpace(delLocationYn)) body["DEL_LOCATION_YN"] = delLocationYn.Trim();

        return await PostJsonAsync(url, body, ct).ConfigureAwait(false);
    }

    private async Task<string> PostJsonAsync(string url, object body, CancellationToken ct)
    {
        var reqJson = JsonSerializer.Serialize(body);

        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(reqJson, Encoding.UTF8, "application/json")
        };

        using var response = await _http.SendAsync(request, ct).ConfigureAwait(false);
        var resBody = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
            throw new ECountApiException(response.StatusCode, url, resBody);

        return resBody;
    }

    private static string ExtractStringFromData(string json, string key)
    {
        if (string.IsNullOrWhiteSpace(json))
            return "";

        using var doc = JsonDocument.Parse(json);

        if (!doc.RootElement.TryGetProperty("Data", out var data) ||
            data.ValueKind != JsonValueKind.Object)
            return "";

        if (data.TryGetProperty(key, out var directVal) &&
            directVal.ValueKind == JsonValueKind.String)
            return directVal.GetString() ?? "";

        if (data.TryGetProperty("Datas", out var datas) &&
            datas.ValueKind == JsonValueKind.Object &&
            datas.TryGetProperty(key, out var nestedVal) &&
            nestedVal.ValueKind == JsonValueKind.String)
            return nestedVal.GetString() ?? "";

        return "";
    }
}