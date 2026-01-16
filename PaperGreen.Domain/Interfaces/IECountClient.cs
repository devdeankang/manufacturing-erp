using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PaperGreen.Domain.Interfaces;

public interface IECountClient
{
    Task<string> GetZoneRawAsync(string companyNo);

    Task<string> LoginRawAsync(
        string companyNo,
        string userId,
        string apiCertKey,
        string zone,
        string lanType = "ko-KR");

    Task<string> GetBasicProductsListRawAsync(
        string zone,
        string sessionId,
        string? prodCd = null,
        string? prodType = null,
        string? commaFlag = null,
        string? fromProdCd = null,
        string? toProdCd = null
);
}
