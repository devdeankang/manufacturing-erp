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
    public sealed class CommonFileExportService
    {
        private readonly IReadOnlyList<IFileFormatHandler> _handlers;

        public CommonFileExportService(IEnumerable<IFileFormatHandler> handlers)
        {
            if (handlers is null)
                throw new ArgumentNullException(nameof(handlers));

            _handlers = handlers.ToArray();
        }

        public async Task<FileExportResult> ExportAsync<TRecord>(
            FileExportRequest<TRecord> request,
            CancellationToken ct = default)
        {
            if (request is null)
                throw new ArgumentNullException(nameof(request));

            if (string.IsNullOrWhiteSpace(request.FilePath))
                throw new ArgumentException("FilePath is required.", nameof(request));

            if (request.Columns is null || request.Columns.Count == 0)
                throw new ArgumentException("At least one export column is required.", nameof(request));

            var format = ResolveFormat(request.FilePath, request.Format);
            var handler = ResolveHandler(format);

            var headers = request.Columns
                .Select(x => x.Header)
                .ToArray();

            var rows = request.Records
                .Select(record => (IReadOnlyList<string?>)request.Columns
                    .Select(column => column.ValueSelector(record))
                    .ToArray())
                .ToArray();

            await handler.WriteAsync(
                new FileWriteOptions
                {
                    FilePath = request.FilePath,
                    WorksheetName = request.WorksheetName,
                    Headers = headers,
                    Rows = rows
                },
                ct).ConfigureAwait(false);

            return new FileExportResult(
                filePath: request.FilePath,
                format: format,
                rowCount: rows.Length);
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