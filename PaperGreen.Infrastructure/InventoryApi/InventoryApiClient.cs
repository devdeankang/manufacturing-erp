#nullable enable
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using PaperGreen.Application.Inventory;

namespace PaperGreen.Infrastructure.InventoryApi
{
    public sealed class InventoryApiClient
    {
        private readonly HttpClient _http;
        private readonly InventoryApiOptions _opt;

        private static readonly JsonSerializerOptions JsonOpt = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseLower,
            PropertyNameCaseInsensitive = true
        };

        public InventoryApiClient(HttpClient http, InventoryApiOptions opt)
        {
            _http = http ?? throw new ArgumentNullException(nameof(http));
            _opt = opt ?? throw new ArgumentNullException(nameof(opt));

            if (string.IsNullOrWhiteSpace(_opt.BaseUrl))
                throw new InvalidOperationException("InventoryApiOptions.BaseUrl is required.");

            if (string.IsNullOrWhiteSpace(_opt.InternalToken))
                throw new InvalidOperationException("InventoryApiOptions.InternalToken is required.");
        }

        private string BuildUrl(string path)
        {
            var baseUrl = _opt.BaseUrl.TrimEnd('/');
            var p = path.StartsWith("/") ? path : "/" + path;
            return baseUrl + p;
        }

        private HttpRequestMessage BuildJsonPost(string path, object body)
        {
            var req = new HttpRequestMessage(HttpMethod.Post, BuildUrl(path));
            req.Headers.TryAddWithoutValidation("x-pg-token", _opt.InternalToken);
            req.Content = JsonContent.Create(body, options: JsonOpt);
            return req;
        }

        public Task<InventoryQueryResponseDto> QueryAsync(
                string dateFrom,
                string dateTo,
                string? whCd,
                string? itemCode,
                CancellationToken ct)
        {
            var req = new
            {
                date_from = dateFrom,
                date_to = dateTo,
                wh_cd = string.IsNullOrWhiteSpace(whCd) ? null : whCd.Trim(),
                item_code = string.IsNullOrWhiteSpace(itemCode) ? null : itemCode.Trim()
            };

            System.Diagnostics.Debug.WriteLine(
                $"[InventoryApiClient.QueryAsync] BaseUrl={_opt.BaseUrl}, Path=/inventory/query, date_from={dateFrom}, date_to={dateTo}, wh_cd={whCd}, item_code={itemCode}");

            return PostAsync<InventoryQueryResponseDto>("/inventory/query", req, ct);
        }

        public async Task<T> PostAsync<T>(string path, object body, CancellationToken ct)
        {
            try
            {
                var json = JsonSerializer.Serialize(body, JsonOpt);
                System.Diagnostics.Debug.WriteLine(
                    $"[InventoryApiClient.PostAsync] URL={BuildUrl(path)}, BODY={json}");

                using var req = BuildJsonPost(path, body);
                using var res = await _http.SendAsync(req, ct).ConfigureAwait(false);

                var text = await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

                System.Diagnostics.Debug.WriteLine(
                    $"[InventoryApiClient.PostAsync] STATUS={(int)res.StatusCode}, RESPONSE={text}");

                if (res.StatusCode == HttpStatusCode.Conflict)
                {
                    try
                    {
                        var env = JsonSerializer.Deserialize<ConflictEnvelope>(text, JsonOpt);
                        throw new InventoryApiConflictException(
                            $"InventoryApi HTTP 409 (Conflict). path={path}. error_code={env?.ErrorCode ?? env?.Error ?? "(unknown)"}",
                            rawBody: text,
                            current: env?.Current);
                    }
                    catch (JsonException)
                    {
                        throw new InventoryApiConflictException(
                            $"InventoryApi HTTP 409 (Conflict). path={path}.",
                            rawBody: text,
                            current: null);
                    }
                }

                if (!res.IsSuccessStatusCode)
                {
                    throw new HttpRequestException(
                        $"InventoryApi HTTP {(int)res.StatusCode} ({res.ReasonPhrase}). Body={text}");
                }

                var obj = JsonSerializer.Deserialize<T>(text, JsonOpt);
                if (obj == null)
                    throw new InvalidOperationException("InventoryApi returned empty body.");

                return obj;
            }
            catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
            {
                throw new InventoryApiTimeoutException(path, _opt.TimeoutSeconds, ex);
            }
        }

        private sealed class ConflictEnvelope
        {
            public bool? Ok { get; set; }
            public string? Error { get; set; }
            public string? ErrorCode { get; set; }
            public InventorySnapshotDto? Current { get; set; }
        }
    }
}