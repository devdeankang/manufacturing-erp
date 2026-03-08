#nullable enable
using PaperGreen.Application.Inventory;
using System;

namespace PaperGreen.Infrastructure.InventoryApi
{
    /// <summary>
    /// Inventory API에서 낙관적 동시성 충돌(HTTP 409)이 발생했을 때 던지는 예외.
    /// 서버가 current snapshot(최신 Qty/Version 등)을 body로 내려주면 Current에 매핑시킴.
    /// </summary>
    public sealed class InventoryApiConflictException : Exception
    {
        public InventoryApiConflictException(string message, string rawBody, InventorySnapshotDto? current = null)
            : base(message)
        {
            RawBody = rawBody;
            Current = current;
        }

        public string RawBody { get; }
        public InventorySnapshotDto? Current { get; }
    }
}