#nullable enable
using ClosedXML.Excel;
using PaperGreen.Application.CommonFiles;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Infrastructure.FileIO
{
    public sealed class XlsxFileFormatHandler : IFileFormatHandler
    {
        public bool CanHandle(FileDataFormat format) => format == FileDataFormat.Xlsx;

        public Task<FileTableData> ReadAsync(
            FileReadOptions options,
            CancellationToken ct = default)
        {
            if (options is null)
                throw new ArgumentNullException(nameof(options));

            if (string.IsNullOrWhiteSpace(options.FilePath))
                throw new ArgumentException("FilePath is required.", nameof(options));

            ct.ThrowIfCancellationRequested();

            using var workbook = new XLWorkbook(options.FilePath);

            var worksheet = string.IsNullOrWhiteSpace(options.WorksheetName)
                ? workbook.Worksheets.First()
                : workbook.Worksheet(options.WorksheetName);

            var usedRange = worksheet.RangeUsed();
            if (usedRange is null)
                return Task.FromResult(new FileTableData(Array.Empty<string>(), Array.Empty<FileTableRow>()));

            var firstRow = usedRange.RangeAddress.FirstAddress.RowNumber;
            var lastRow = usedRange.RangeAddress.LastAddress.RowNumber;
            var firstColumn = usedRange.RangeAddress.FirstAddress.ColumnNumber;
            var lastColumn = usedRange.RangeAddress.LastAddress.ColumnNumber;

            var rawRows = new List<List<string?>>();

            for (var rowNo = firstRow; rowNo <= lastRow; rowNo++)
            {
                ct.ThrowIfCancellationRequested();

                var row = new List<string?>();
                for (var colNo = firstColumn; colNo <= lastColumn; colNo++)
                {
                    row.Add(worksheet.Cell(rowNo, colNo).GetValue<string?>());
                }

                rawRows.Add(row);
            }

            if (rawRows.Count == 0)
                return Task.FromResult(new FileTableData(Array.Empty<string>(), Array.Empty<FileTableRow>()));

            IReadOnlyList<string> headers;
            var tableRows = new List<FileTableRow>();

            if (options.HasHeaderRow)
            {
                headers = NormalizeHeaders(rawRows[0]);

                for (var i = 1; i < rawRows.Count; i++)
                {
                    tableRows.Add(new FileTableRow(
                        rowNumber: firstRow + i,
                        values: NormalizeRow(rawRows[i], headers.Count)));
                }
            }
            else
            {
                var columnCount = rawRows.Max(x => x.Count);
                headers = Enumerable.Range(1, columnCount)
                    .Select(x => $"Col{x}")
                    .ToArray();

                for (var i = 0; i < rawRows.Count; i++)
                {
                    tableRows.Add(new FileTableRow(
                        rowNumber: firstRow + i,
                        values: NormalizeRow(rawRows[i], headers.Count)));
                }
            }

            return Task.FromResult(new FileTableData(headers, tableRows));
        }

        public Task WriteAsync(
            FileWriteOptions options,
            CancellationToken ct = default)
        {
            if (options is null)
                throw new ArgumentNullException(nameof(options));

            if (string.IsNullOrWhiteSpace(options.FilePath))
                throw new ArgumentException("FilePath is required.", nameof(options));

            ct.ThrowIfCancellationRequested();

            var dir = Path.GetDirectoryName(options.FilePath);
            if (!string.IsNullOrWhiteSpace(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add(
                string.IsNullOrWhiteSpace(options.WorksheetName) ? "Sheet1" : options.WorksheetName.Trim());

            for (var i = 0; i < options.Headers.Count; i++)
            {
                worksheet.Cell(1, i + 1).Value = options.Headers[i];
                worksheet.Cell(1, i + 1).Style.Font.Bold = true;
            }

            for (var rowIndex = 0; rowIndex < options.Rows.Count; rowIndex++)
            {
                ct.ThrowIfCancellationRequested();

                var row = options.Rows[rowIndex];

                for (var colIndex = 0; colIndex < row.Count; colIndex++)
                {
                    worksheet.Cell(rowIndex + 2, colIndex + 1).Value = row[colIndex] ?? "";
                }
            }

            worksheet.Columns().AdjustToContents();
            workbook.SaveAs(options.FilePath);

            return Task.CompletedTask;
        }

        private static IReadOnlyList<string> NormalizeHeaders(IReadOnlyList<string?> headerRow)
        {
            var headers = new string[headerRow.Count];

            for (var i = 0; i < headerRow.Count; i++)
            {
                var value = (headerRow[i] ?? "").Trim();
                headers[i] = string.IsNullOrWhiteSpace(value)
                    ? $"Col{i + 1}"
                    : value;
            }

            return headers;
        }

        private static IReadOnlyList<string?> NormalizeRow(IReadOnlyList<string?> row, int requiredCount)
        {
            var values = new string?[requiredCount];

            for (var i = 0; i < requiredCount; i++)
                values[i] = i < row.Count ? row[i] : null;

            return values;
        }
    }
}