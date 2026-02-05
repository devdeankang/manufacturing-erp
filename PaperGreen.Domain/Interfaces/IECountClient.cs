#nullable enable
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Domain.Interfaces;

public interface IECountClient
{
    Task<string> GetZoneJsonAsync(string companyNo, CancellationToken ct = default);

    Task<string> LoginAndGetSessionIdAsync(
        string companyNo,
        string userId,
        string apiCertKey,
        string zone,
        string lanType = "ko-KR",
        CancellationToken ct = default);

    Task<string> GetInventoryBalanceStatusByLocationJsonAsync(
        string zone,
        string sessionId,
        string baseDate,
        string? prodCd = null,
        string? whCd = null,
        string? balFlag = null,
        string? delGubun = null,
        string? delLocationYn = null,
        CancellationToken ct = default);
}