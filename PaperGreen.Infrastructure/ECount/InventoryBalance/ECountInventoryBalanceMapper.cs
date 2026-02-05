#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using PaperGreen.Domain.Inventory;
using PaperGreen.Infrastructure.ECount.InventoryBalance;

namespace PaperGreen.Infrastructure.ECount
{
    public static class ECountInventoryBalanceMapper
    {
        public static InventoryBalanceMapResult MapToSnapshotItems(
            string json,
            DateOnly baseDate,
            DateTimeOffset syncedAtUtc,
            string sourceSystem = "E-Count")
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("InventoryBalance 응답 JSON이 비어 있습니다.", nameof(json));

            var dto = Deserialize(json);

            if (!string.Equals(dto.Status, "200", StringComparison.OrdinalIgnoreCase))
            {
                var msg = dto.Error?.Message
                          ?? dto.Error?.MessageDetail
                          ?? "E-Count InventoryBalance 응답 Status가 200이 아닙니다.";

                throw new InvalidOperationException(
                    $"E-Count InventoryBalance 실패: Status={dto.Status ?? "null"} / Message={msg}");
            }

            var rows = dto.Data?.Result;
            if (rows is null || rows.Count == 0)
            {
                return new InventoryBalanceMapResult(
                    Array.Empty<InventorySnapshotItem>(),
                    new[] { "InventoryBalance 결과(Result)가 비어 있습니다." });
            }

            var items = new List<InventorySnapshotItem>(rows.Count);
            var errors = new List<string>();

            foreach (var r in rows)
            {
                var wh = r.WH_CD?.Trim();
                var prod = r.PROD_CD?.Trim();
                var prodName = r.PROD_DES?.Trim();

                if (string.IsNullOrWhiteSpace(wh))
                {
                    errors.Add($"Row 스킵: WH_CD 누락 (PROD_CD={prod ?? "?"})");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(prod))
                {
                    errors.Add($"Row 스킵: PROD_CD 누락 (WH_CD={wh})");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(prodName))
                {
                    errors.Add($"Row 스킵: PROD_DES 누락 (WH_CD={wh}, PROD_CD={prod})");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(r.BAL_QTY) ||
                    !decimal.TryParse(r.BAL_QTY, NumberStyles.Any, CultureInfo.InvariantCulture, out var qty))
                {
                    if (string.IsNullOrWhiteSpace(r.BAL_QTY) ||
                        !decimal.TryParse(r.BAL_QTY, NumberStyles.Any, CultureInfo.CurrentCulture, out qty))
                    {
                        errors.Add($"Row 스킵: BAL_QTY 파싱 실패 (WH_CD={wh}, PROD_CD={prod}, BAL_QTY={r.BAL_QTY ?? "null"})");
                        continue;
                    }
                }

                if (qty < 0)
                {
                    errors.Add($"Row 스킵: BAL_QTY 음수 (WH_CD={wh}, PROD_CD={prod}, BAL_QTY={qty})");
                    continue;
                }

                var key = new InventorySnapshotKey(baseDate, wh, prod);

                var item = new InventorySnapshotItem(
                    key: key,
                    productName: prodName,
                    quantity: qty,
                    sourceSystem: sourceSystem,
                    syncedAtUtc: syncedAtUtc,
                    unit: null,
                    reservedQuantity: null,
                    note: null);

                items.Add(item);
            }

            if (items.Count == 0)
                errors.Add("InventoryBalance 변환 결과가 0건입니다. (모든 Row가 스킵됨)");

            return new InventoryBalanceMapResult(items, errors);
        }

        private static InventoryBalanceStatusByLocationResponse Deserialize(string json)
        {
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var dto = JsonSerializer.Deserialize<InventoryBalanceStatusByLocationResponse>(json, options);
            if (dto is null)
                throw new InvalidOperationException("InventoryBalance DTO 역직렬화에 실패했습니다. (dto=null)");

            return dto;
        }
    }

    public sealed record InventoryBalanceMapResult(
        IReadOnlyList<InventorySnapshotItem> Items,
        IReadOnlyList<string> Errors);
}