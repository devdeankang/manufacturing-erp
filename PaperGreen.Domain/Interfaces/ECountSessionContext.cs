#nullable enable
using System;

namespace PaperGreen.Domain.Interfaces
{
    /// <summary>
    /// E-Count 호출에 필요한 세션 컨텍스트(Zone, SessionId)
    /// - Infrastructure 세션 서비스와 Provider 사이에서 공유되는 최소 단위
    /// </summary>
    public readonly record struct ECountSessionContext(string Zone, string SessionId)
    {
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Zone))
                throw new InvalidOperationException("ECountSessionContext.Zone is empty.");

            if (string.IsNullOrWhiteSpace(SessionId))
                throw new InvalidOperationException("ECountSessionContext.SessionId is empty.");
        }
    }
}