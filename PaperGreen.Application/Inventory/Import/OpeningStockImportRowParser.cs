#nullable enable
using PaperGreen.Application.CommonFiles;
using System;
using System.Globalization;

namespace PaperGreen.Application.Inventory.Import
{
    public sealed class OpeningStockImportRowParser
    {
        public FileImportRowParseResult<OpeningStockImportRecordDto> Parse(FileImportRowContext row)
        {
            var baseDateText = (row.Get("BaseDate") ?? row.Get("기준일") ?? "").Trim();
            var whCd = (row.Get("WhCd") ?? row.Get("WarehouseCode") ?? row.Get("창고코드") ?? "").Trim();
            var itemCode = (row.Get("ItemCode") ?? row.Get("품목코드") ?? "").Trim();
            var itemName = (row.Get("ItemName") ?? row.Get("품목명") ?? "").Trim();
            var qtyText = (row.Get("Qty") ?? row.Get("OpeningStockQty") ?? row.Get("기초재고") ?? row.Get("수량") ?? "").Trim();
            var note = (row.Get("Note") ?? row.Get("비고") ?? "").Trim();

            if (string.IsNullOrWhiteSpace(itemCode))
            {
                return FileImportRowParseResult<OpeningStockImportRecordDto>.Fail(
                    new FileProcessIssue(
                        FileProcessIssueSeverity.Error,
                        "ITEM_CODE_REQUIRED",
                        "품목코드는 필수입니다.",
                        row.RowNumber,
                        "ItemCode"));
            }

            if (string.IsNullOrWhiteSpace(qtyText))
            {
                return FileImportRowParseResult<OpeningStockImportRecordDto>.Fail(
                    new FileProcessIssue(
                        FileProcessIssueSeverity.Error,
                        "QTY_REQUIRED",
                        "기초재고 수량은 필수입니다.",
                        row.RowNumber,
                        "Qty"));
            }

            if (!decimal.TryParse(qtyText, NumberStyles.Any, CultureInfo.InvariantCulture, out var qty) &&
                !decimal.TryParse(qtyText, NumberStyles.Any, CultureInfo.CurrentCulture, out qty))
            {
                return FileImportRowParseResult<OpeningStockImportRecordDto>.Fail(
                    new FileProcessIssue(
                        FileProcessIssueSeverity.Error,
                        "QTY_INVALID",
                        $"기초재고 수량 형식이 올바르지 않습니다: {qtyText}",
                        row.RowNumber,
                        "Qty"));
            }

            if (qty < 0)
            {
                return FileImportRowParseResult<OpeningStockImportRecordDto>.Fail(
                    new FileProcessIssue(
                        FileProcessIssueSeverity.Error,
                        "QTY_NEGATIVE",
                        "기초재고 수량은 0 이상이어야 합니다.",
                        row.RowNumber,
                        "Qty"));
            }

            string? normalizedBaseDate = null;

            if (!string.IsNullOrWhiteSpace(baseDateText))
            {
                if (!TryNormalizeBaseDate(baseDateText, out var parsedBaseDate))
                {
                    return FileImportRowParseResult<OpeningStockImportRecordDto>.Fail(
                        new FileProcessIssue(
                            FileProcessIssueSeverity.Error,
                            "BASE_DATE_INVALID",
                            $"기준일 형식이 올바르지 않습니다: {baseDateText}",
                            row.RowNumber,
                            "BaseDate"));
                }

                normalizedBaseDate = parsedBaseDate;
            }

            var dto = new OpeningStockImportRecordDto
            {
                BaseDate = normalizedBaseDate,
                WhCd = string.IsNullOrWhiteSpace(whCd) ? null : whCd,
                ItemCode = itemCode,
                ItemName = string.IsNullOrWhiteSpace(itemName) ? null : itemName,
                Qty = qty,
                Note = string.IsNullOrWhiteSpace(note) ? null : note
            };

            return FileImportRowParseResult<OpeningStockImportRecordDto>.Success(dto);
        }

        private static bool TryNormalizeBaseDate(string text, out string normalized)
        {
            normalized = "";

            if (string.IsNullOrWhiteSpace(text))
                return false;

            var value = text.Trim();

            if (DateTime.TryParseExact(
                    value,
                    new[]
                    {
                        "yyyy-MM-dd",
                        "yyyy/MM/dd",
                        "yyyy.MM.dd",
                        "yyyyMMdd",
                        "M/d/yyyy",
                        "MM/dd/yyyy"
                    },
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AllowWhiteSpaces,
                    out var dt))
            {
                normalized = dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                return true;
            }

            if (DateTime.TryParse(
                    value,
                    CultureInfo.CurrentCulture,
                    DateTimeStyles.AllowWhiteSpaces,
                    out dt))
            {
                normalized = dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                return true;
            }

            if (DateTime.TryParse(
                    value,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AllowWhiteSpaces,
                    out dt))
            {
                normalized = dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                return true;
            }

            return false;
        }
    }
}