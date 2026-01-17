using PaperGreen.Domain.Interfaces;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Windows;

namespace PaperGreen.Wpf;

public partial class MainWindow : Window
{
    private readonly IECountClient _ecount;
    private readonly CookieContainer _cookieContainer;
    private string? _lastSessionId;

    public MainWindow(IECountClient ecount, CookieContainer cookieContainer)
    {
        InitializeComponent();
        _ecount = ecount;
        _cookieContainer = cookieContainer;
    }

    private async void BtnLogin_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            TbResult.Text = "요청 중..";

            var companyNo = TbCompany.Text.Trim();
            var userId = TbUserId.Text.Trim();
            var apiCertKey = TbApiCertKey.Text.Trim();
            var zone = TbZone.Text.Trim();

            if (string.IsNullOrWhiteSpace(zone))
            {
                TbResult.Text = "ZONE이 비어있음. 먼저 'ZONE 조회'를 실행하세요.";
                return;
            }

            var raw = await _ecount.LoginRawAsync(companyNo, userId, apiCertKey, zone);
            TbResult.Text = raw;
            _lastSessionId = TryExtractSessionIdFromLoginRaw(raw);
        }
        catch (Exception ex)
        {
            TbResult.Text = ex.ToString();
        }
    }

    private async void BtnZone_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            TbResult.Text = "ZONE 조회 중..";

            var companyNo = TbCompany.Text.Trim();
            if (string.IsNullOrWhiteSpace(companyNo))
            {
                TbResult.Text = "회사코드(COM_CODE)를 먼저 입력";
                return;
            }

            var raw = await _ecount.GetZoneRawAsync(companyNo);
            TbResult.Text = raw;

            var zone = TryExtractZoneFromRaw(raw);
            if (!string.IsNullOrWhiteSpace(zone))
                TbZone.Text = zone;
        }
        catch (Exception ex)
        {
            TbResult.Text = ex.ToString();
        }
    }

    // raw 로그에서 JSON 시작점부터 파싱 시도
    private static string? TryExtractZoneFromRaw(string raw)
    {
        const string marker = "[Response Body]";
        var markerIndex = raw.IndexOf(marker, StringComparison.Ordinal);
        if (markerIndex < 0) return null;
                
        var jsonStart = markerIndex + marker.Length;
        var json = raw.Substring(jsonStart).Trim();

        try
        {
            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.TryGetProperty("Data", out var data) &&
                data.TryGetProperty("ZONE", out var zoneEl))
            {
                return zoneEl.GetString();
            }
                        
            if (doc.RootElement.TryGetProperty("ZONE", out var zoneEl2))
                return zoneEl2.GetString();

            return null;
        }
        catch
        {
            return null;
        }
    }

    private static string? FindZoneProperty(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var p in element.EnumerateObject())
            {
                if (string.Equals(p.Name, "ZONE", StringComparison.OrdinalIgnoreCase))
                    return p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() : p.Value.ToString();

                var nested = FindZoneProperty(p.Value);
                if (!string.IsNullOrWhiteSpace(nested)) return nested;
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                var nested = FindZoneProperty(item);
                if (!string.IsNullOrWhiteSpace(nested)) return nested;
            }
        }

        return null;
    }

    private void BtnCookie_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("[Cookie Dump]");

            DumpCookies(sb, new Uri("https://sboapi.ecount.com/"));
            DumpCookies(sb, new Uri("https://ecount.com/"));

            var zone = (TbZone.Text ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(zone))
            {
                DumpCookies(sb, new Uri($"https://sboapi{zone}.ecount.com/"));
            }

            TbResult.Text = sb.ToString();
        }
        catch (Exception ex)
        {
            TbResult.Text = ex.ToString();
        }
    }

    private void DumpCookies(StringBuilder sb, Uri uri)
    {
        var cookies = _cookieContainer.GetCookies(uri);

        sb.AppendLine($"- URI: {uri}");
        sb.AppendLine($"  Count: {cookies.Count}");

        foreach (Cookie c in cookies)
        {
            sb.AppendLine($"  {c.Name}={c.Value}; Domain={c.Domain}; Path={c.Path}; Expires={c.Expires}");
        }

        sb.AppendLine();
    }

    private static string? TryExtractSessionIdFromLoginRaw(string raw)
    {
        const string marker = "[Response Body]";
        var markerIndex = raw.IndexOf(marker, StringComparison.Ordinal);
        if (markerIndex < 0) return null;

        var json = raw.Substring(markerIndex + marker.Length).Trim();

        try
        {
            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.TryGetProperty("Data", out var data) &&
                data.TryGetProperty("Datas", out var datas) &&
                datas.TryGetProperty("SESSION_ID", out var sessionIdEl))
            {
                return sessionIdEl.GetString();
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    private async void BtnProductList_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            TbResult.Text = "품목조회 요청 중..";

            var zone = TbZone.Text.Trim();

            if (string.IsNullOrWhiteSpace(_lastSessionId))
            {
                TbResult.Text = "SESSION_ID가 없습니다. 먼저 로그인 테스트를 실행하세요.";
                return;
            }
                        
            var raw = await _ecount.GetBasicProductsListRawAsync(
                zone: zone,
                sessionId: _lastSessionId,
                prodCd: "00027", // 테스트용 : PROD_CD: "00027" / 160g 옆지 원단
                prodType: "0"
            );

            TbResult.Text = raw;
        }
        catch (Exception ex)
        {
            TbResult.Text = ex.ToString();
        }
    }

    private async void BtnInventoryByLocation_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            TbResult.Text = "창고별 재고현황 조회 요청 중..";

            var zone = TbZone.Text.Trim();

            if (string.IsNullOrWhiteSpace(_lastSessionId))
            {
                TbResult.Text = "SESSION_ID가 없습니다. 먼저 로그인 테스트를 실행하세요.";
                return;
            }
                        
            var baseDate = DateTime.Now.ToString("yyyyMMdd");                        
            var raw = await _ecount.GetInventoryBalanceStatusByLocationRawAsync(
                zone: zone,
                sessionId: _lastSessionId,
                baseDate: baseDate,
                prodCd: "00027" // 테스트용 : PROD_CD: "00027" / 160g 옆지 원단
            );

            TbResult.Text = raw;
        }
        catch (Exception ex)
        {
            TbResult.Text = ex.ToString();
        }
    }
}