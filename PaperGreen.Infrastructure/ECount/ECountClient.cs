using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using PaperGreen.Domain.Interfaces;

namespace PaperGreen.Infrastructure.ECount;

public class ECountClient : IECountClient
{
    private readonly HttpClient _http;

    public ECountClient(HttpClient http)
    {
        _http = http;
    }

    // ZONE 조회
    public async Task<string> GetZoneRawAsync(string companyNo)
    {
        var url = "https://sboapi.ecount.com/OAPI/V2/Zone";

        var body = new
        {
            COM_CODE = (companyNo ?? string.Empty).Trim(),
        };

        return await PostJsonWithLogAsync(url, body);
    }

    // 조회된 ZONE 호출
    public async Task<string> LoginRawAsync(
        string companyNo,
        string userId,
        string apiCertKey,
        string zone,
        string lanType = "ko-KR")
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

        return await PostJsonWithLogAsync(url, body);
    }
        
    private async Task<string> PostJsonWithLogAsync(string url, object body)
    {
        var reqJson = JsonSerializer.Serialize(body, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(reqJson, Encoding.UTF8, "application/json")
        };

        using var response = await _http.SendAsync(request);
        var resBody = await response.Content.ReadAsStringAsync();

        var sb = new StringBuilder();
        sb.AppendLine($"HTTP {(int)response.StatusCode} {response.StatusCode}");
        sb.AppendLine($"URL: {url}");
        sb.AppendLine();

        sb.AppendLine("[Request JSON]");
        sb.AppendLine(reqJson);
        sb.AppendLine();

        sb.AppendLine("[Response Headers]");
        AppendHeaders(sb, response.Headers);
        AppendHeaders(sb, response.Content.Headers);
        sb.AppendLine();

        sb.AppendLine("[Response Body]");
        sb.AppendLine(resBody);

        return sb.ToString();
    }

    private static void AppendHeaders(StringBuilder sb, HttpHeaders headers)
    {
        foreach (var h in headers)
            sb.AppendLine($"{h.Key}: {string.Join(", ", h.Value)}");
    }
}