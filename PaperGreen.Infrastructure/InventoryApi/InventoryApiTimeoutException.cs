#nullable enable
using System;

namespace PaperGreen.Infrastructure.InventoryApi
{
    public sealed class InventoryApiTimeoutException : Exception
    {
        public string Path { get; }
        public int TimeoutSeconds { get; }

        public InventoryApiTimeoutException(string path, int timeoutSeconds, Exception? innerException = null)
            : base($"Inventory API 요청 시간이 초과되었습니다. path={path}, timeout={timeoutSeconds}s", innerException)
        {
            Path = path;
            TimeoutSeconds = timeoutSeconds;
        }
    }
}