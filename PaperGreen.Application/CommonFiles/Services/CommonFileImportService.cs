#nullable enable
using PaperGreen.Application.CommonFiles;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Application.CommonFiles.Services
{
    public sealed class CommonFileImportService
    {
        private readonly IReadOnlyList<IFileFormatHandler> _handlers;

        public CommonFileImportService(IEnumerable<IFileFormatHandler> handlers)
        {
            if (handlers is null)
                throw new ArgumentNullException(nameof(handlers));

            _handlers = handlers.ToArray();
        }

        public async Task<FileImportResult<TRecord>> ImportAsync<TRecord>(
            FileImportRequest<TRecord> request,
            CancellationToken ct = default)
        {
            if (request is null)
                throw new ArgumentNullException(nameof(request));

            if (string.IsNullOrWhiteSpace(request.FilePath))
                throw new ArgumentException("FilePath is required.", nameof(request));

            if (request.RowParser is null)
                throw new ArgumentException("RowParser is required.", nameof(request));

            var format = ResolveFormat(request.FilePath, request.Format);
            var handler = ResolveHandler(format);

            var table = await handler.ReadAsync(
                new FileReadOptions
                {
                    FilePath = request.FilePath,
                    WorksheetName = request.WorksheetName,
                    HasHeaderRow = request.HasHeaderRow
                },
                ct).ConfigureAwait(false);

            var records = new List<TRecord>();
            var issues = new List<FileProcessIssue>();
            var failedRowCount = 0;

            foreach (var row in table.Rows)
            {
                ct.ThrowIfCancellationRequested();

                var context = new FileImportRowContext(table.Headers, row.RowNumber, row.Values);

                try
                {
                    var parsed = request.RowParser(context);

                    if (parsed is null)
                    {
                        failedRowCount++;
                        issues.Add(new FileProcessIssue(
                            FileProcessIssueSeverity.Error,
                            "ROW_PARSER_NULL",
                            "Row parser returned null.",
                            row.RowNumber));
                        continue;
                    }

                    if (parsed.Issues.Count > 0)
                        issues.AddRange(parsed.Issues);

                    if (!parsed.IsSuccess || parsed.Record is null)
                    {
                        failedRowCount++;
                        continue;
                    }

                    records.Add(parsed.Record);
                }
                catch (Exception ex)
                {
                    failedRowCount++;
                    issues.Add(new FileProcessIssue(
                        FileProcessIssueSeverity.Error,
                        "ROW_PARSE_EXCEPTION",
                        ex.Message,
                        row.RowNumber));
                }
            }

            return new FileImportResult<TRecord>(
                filePath: request.FilePath,
                format: format,
                records: records,
                issues: issues,
                totalRowCount: table.Rows.Count,
                successRowCount: records.Count,
                failedRowCount: failedRowCount);
        }

        private IFileFormatHandler ResolveHandler(FileDataFormat format)
        {
            var handler = _handlers.FirstOrDefault(x => x.CanHandle(format));
            if (handler is null)
                throw new InvalidOperationException($"No file format handler is registered for '{format}'.");

            return handler;
        }

        private static FileDataFormat ResolveFormat(string filePath, FileDataFormat? explicitFormat)
        {
            if (explicitFormat.HasValue)
                return explicitFormat.Value;

            var ext = Path.GetExtension(filePath)?.Trim().ToLowerInvariant();

            return ext switch
            {
                ".csv" => FileDataFormat.Csv,
                ".xlsx" => FileDataFormat.Xlsx,
                _ => throw new NotSupportedException($"Unsupported file extension: {ext ?? "(null)"}")
            };
        }
    }
}