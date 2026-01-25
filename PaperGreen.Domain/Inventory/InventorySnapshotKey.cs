#nullable enable
using System;

namespace PaperGreen.Domain.Inventory
{
    /// <summary>
    /// "재고 스냅샷"을 식별하는 표준 키.
    /// - ERP 동기화/저장/머지/로그에서 동일 스냅샷 여부를 판별하는 기준으로 사용.
    /// - 보통 "기준일 + (창고/로케이션) + 품목" 조합을 가장 많이 사용.
    /// </summary>
    public readonly record struct InventorySnapshotKey
    {
        // 기준일
        public DateOnly BaseDate { get; }

        // 로케이션/창고 코드 : 시스템에 따라 WarehouseCode만 쓰거나 LocationCode를 병행가능
        public string LocationCode { get; }

        // 품목 코드
        public string ProductCode { get; }

        public InventorySnapshotKey(DateOnly baseDate, string locationCode, string productCode)
        {
            if (string.IsNullOrWhiteSpace(locationCode))
                throw new ArgumentException("LocationCode는 비어 있을 수 없습니다.", nameof(locationCode));
            if (string.IsNullOrWhiteSpace(productCode))
                throw new ArgumentException("ProductCode는 비어 있을 수 없습니다.", nameof(productCode));

            BaseDate = baseDate;
            LocationCode = locationCode.Trim();
            ProductCode = productCode.Trim();
        }

        public override string ToString()
            => $"{BaseDate:yyyy-MM-dd}|LOC:{LocationCode}|PROD:{ProductCode}";
    }
}