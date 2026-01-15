using System.Net.Http;
using System.Net.Http.Json;
using PaperGreen.Domain.Interfaces;

namespace PaperGreen.Infrastructure.ECount;

public class ECountClient : IECountClient
{
    private readonly HttpClient _http;

    public ECountClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<string> LoginRawAsync(
      string companyNo,
      string userId,
      string apiCertKey,
      string zone,
      string lanType = "ko-KR")
    {
        
        zone = zone.Trim().Replace("{", "").Replace("}", "");

        //var url = $"https://oapi{zone}.ecount.com/OAPI/V2/OAPILogin";
        var url = $"https://sboapi{zone}.ecount.com/OAPI/V2/OAPILogin"; // for test

        var body = new
        {
            COM_CODE = companyNo.Trim(),
            USER_ID = userId.Trim(),
            API_CERT_KEY = apiCertKey.Trim(),
            LAN_TYPE = lanType.Trim(),
            ZONE = zone
        };

        var res = await _http.PostAsJsonAsync(url, body);

        var content = await res.Content.ReadAsStringAsync();

        // 상태코드 + Body
        return $"HTTP {(int)res.StatusCode} {res.StatusCode}\nURL: {url}\n\n{content}";
    }
}