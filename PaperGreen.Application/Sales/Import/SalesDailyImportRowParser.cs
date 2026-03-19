#nullable enable
using PaperGreen.Application.CommonFiles;
using PaperGreen.Application.Sales;
using System;
using System.Globalization;

namespace PaperGreen.Application.Sales.Import
{
    /// <summary>
    /// 공통 ImportService에 연결해서 판매 행을 SalesDailyRecordDto로 매핑할 때 사용하는 예시 파서.
    /// CSV / XLSX 모두에서 날짜 셀 형식 차이를 최대한 허용하도록 처리한다.
    /// </summary>
    public sealed class SalesDailyImportRowParser
    {
        public FileImportRowParseResult<SalesDailyRecordDto> Parse(FileImportRowContext row)
        {
            var salesDateText = row.Get("SalesDate") ?? row.Get("판매일자");
            var whCd = (row.Get("WhCd") ?? row.Get("창고코드") ?? "").Trim();
            var itemCode = (row.Get("ItemCode") ?? row.Get("품목코드") ?? "").Trim();
            var itemName = (row.Get("ItemName") ?? row.Get("품목명") ?? "").Trim();
            var qtyText = row.Get("Qty") ?? row.Get("수량");

            if (string.IsNullOrWhiteSpace(salesDateText))
            {
                return FileImportRowParseResult<SalesDailyRecordDto>.Fail(
                    new FileProcessIssue(
                        FileProcessIssueSeverity.Error,
                        "SALES_DATE_REQUIRED",
                        "판매일자가 비어 있습니다.",
                        row.RowNumber,
                        "SalesDate"));
            }

            if (!TryParseSalesDate(salesDateText, out var salesDate))
            {
                return FileImportRowParseResult<SalesDailyRecordDto>.Fail(
                    new FileProcessIssue(
                        FileProcessIssueSeverity.Error,
                        "SALES_DATE_INVALID",
                        $"판매일자 형식이 올바르지 않습니다: {salesDateText}",
                        row.RowNumber,
                        "SalesDate"));
            }

            if (string.IsNullOrWhiteSpace(whCd))
            {
                return FileImportRowParseResult<SalesDailyRecordDto>.Fail(
                    new FileProcessIssue(
                        FileProcessIssueSeverity.Error,
                        "WH_CD_REQUIRED",
                        "창고코드가 비어 있습니다.",
                        row.RowNumber,
                        "WhCd"));
            }

            if (string.IsNullOrWhiteSpace(itemCode))
            {
                return FileImportRowParseResult<SalesDailyRecordDto>.Fail(
                    new FileProcessIssue(
                        FileProcessIssueSeverity.Error,
                        "ITEM_CODE_REQUIRED",
                        "품목코드가 비어 있습니다.",
                        row.RowNumber,
                        "ItemCode"));
            }

            if (!decimal.TryParse(qtyText, NumberStyles.Any, CultureInfo.InvariantCulture, out var qty) &&
                !decimal.TryParse(qtyText, NumberStyles.Any, CultureInfo.CurrentCulture, out qty))
            {
                return FileImportRowParseResult<SalesDailyRecordDto>.Fail(
                    new FileProcessIssue(
                        FileProcessIssueSeverity.Error,
                        "QTY_INVALID",
                        $"수량 형식이 올바르지 않습니다: {qtyText ?? "(null)"}",
                        row.RowNumber,
                        "Qty"));
            }

            var dto = new SalesDailyRecordDto
            {
                SalesDate = salesDate,
                WhCd = whCd,
                ItemCode = itemCode,
                ItemName = string.IsNullOrWhiteSpace(itemName) ? null : itemName,
                Qty = qty,
                SourceSystem = "FILE_IMPORT",
                SyncCorrelationId = Guid.NewGuid().ToString("N"),
                SyncedAtUtc = DateTimeOffset.UtcNow
            };

            return FileImportRowParseResult<SalesDailyRecordDto>.Success(dto);
        }

        private static bool TryParseSalesDate(string text, out DateOnly salesDate)
        {
            salesDate = default;

            if (string.IsNullOrWhiteSpace(text))
                return false;

            var value = text.Trim();

            // 1) DateOnly 직접 파싱
            if (DateOnly.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces,
                out salesDate))
            {
                return true;
            }

            if (DateOnly.TryParse(
                value,
                CultureInfo.CurrentCulture,
                DateTimeStyles.AllowWhiteSpaces,
                out salesDate))
            {
                return true;
            }

            // 2) 정확한 포맷 우선 시도
            var dateOnlyFormats = new[]
            {
                "yyyy-MM-dd",
                "yyyy/M/d",
                "yyyy.MM.dd",
                "M/d/yyyy",
                "MM/dd/yyyy"
            };

            foreach (var format in dateOnlyFormats)
            {
                if (DateOnly.TryParseExact(
                    value,
                    format,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AllowWhiteSpaces,
                    out salesDate))
                {
                    return true;
                }

                if (DateOnly.TryParseExact(
                    value,
                    format,
                    CultureInfo.CurrentCulture,
                    DateTimeStyles.AllowWhiteSpaces,
                    out salesDate))
                {
                    return true;
                }
            }

            // 3) DateTime으로 파싱 후 DateOnly 변환
            if (DateTime.TryParse(
                value,
                CultureInfo.CurrentCulture,
                DateTimeStyles.AllowWhiteSpaces,
                out var dateTime))
            {
                salesDate = DateOnly.FromDateTime(dateTime);
                return true;
            }

            if (DateTime.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces,
                out dateTime))
            {
                salesDate = DateOnly.FromDateTime(dateTime);
                return true;
            }

            var dateTimeFormats = new[]
            {
                "yyyy-MM-dd HH:mm:ss",
                "yyyy-MM-dd tt h:mm:ss",
                "yyyy-MM-dd h:mm:ss tt",
                "yyyy-MM-ddTHH:mm:ss",
                "M/d/yyyy h:mm:ss tt",
                "MM/dd/yyyy h:mm:ss tt"
            };

            foreach (var format in dateTimeFormats)
            {
                if (DateTime.TryParseExact(
                    value,
                    format,
                    CultureInfo.CurrentCulture,
                    DateTimeStyles.AllowWhiteSpaces,
                    out dateTime))
                {
                    salesDate = DateOnly.FromDateTime(dateTime);
                    return true;
                }

                if (DateTime.TryParseExact(
                    value,
                    format,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AllowWhiteSpaces,
                    out dateTime))
                {
                    salesDate = DateOnly.FromDateTime(dateTime);
                    return true;
                }
            }

            return false;
        }
    }
}