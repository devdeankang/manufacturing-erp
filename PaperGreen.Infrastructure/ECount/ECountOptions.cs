#nullable enable
using System;

namespace PaperGreen.Infrastructure.ECount
{
    public sealed class ECountOptions
    {
        public ECountEnvironment Environment { get; set; } = ECountEnvironment.Prod;

        public string? CompanyNo { get; set; } // 회사코드
        public string? UserId { get; set; } // 유저ID
        public string? ApiCertKey { get; set; } // 인증키
        public string? Zone { get; set; }
        public string LanType { get; set; } = "ko-KR";
    }
}