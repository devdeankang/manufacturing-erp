#nullable enable
using PaperGreen.Application.CommonFiles;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Infrastructure.FileIO
{
    public sealed class CsvFileFormatHandler : IFileFormatHandler
    {
        public bool CanHandle(FileDataFormat format) => format == FileDataFormat.Csv;

        public async Task<FileTableData> ReadAsync(
            FileReadOptions options,
            CancellationToken ct = default)
        {
            if (options is null)
                throw new ArgumentNullException(nameof(options));

            if (string.IsNullOrWhiteSpace(options.FilePath))
                throw new ArgumentException("FilePath is required.", nameof(options));

            var text = await File.ReadAllTextAsync(options.FilePath, Encoding.UTF8, ct).ConfigureAwait(false);
            var rawRows = ParseCsv(text);

            if (rawRows.Count == 0)
                return new FileTableData(Array.Empty<string>(), Array.Empty<FileTableRow>());

            IReadOnlyList<string> headers;
            var tableRows = new List<FileTableRow>();

            if (options.HasHeaderRow)
            {
                headers = NormalizeHeaders(rawRows[0]);

                for (var i = 1; i < rawRows.Count; i++)
                {
                    tableRows.Add(new FileTableRow(
                        rowNumber: i + 1,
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
                        rowNumber: i + 1,
                        values: NormalizeRow(rawRows[i], headers.Count)));
                }
            }

            return new FileTableData(headers, tableRows);
        }

        public async Task WriteAsync(
            FileWriteOptions options,
            CancellationToken ct = default)
        {
            if (options is null)
                throw new ArgumentNullException(nameof(options));

            if (string.IsNullOrWhiteSpace(options.FilePath))
                throw new ArgumentException("FilePath is required.", nameof(options));

            var sb = new StringBuilder();

            WriteRow(sb, options.Headers);

            foreach (var row in options.Rows)
                WriteRow(sb, row);

            var dir = Path.GetDirectoryName(options.FilePath);
            if (!string.IsNullOrWhiteSpace(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            await File.WriteAllTextAsync(options.FilePath, sb.ToString(), new UTF8Encoding(true), ct)
                .ConfigureAwait(false);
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

        private static void WriteRow(StringBuilder sb, IReadOnlyList<string?> row)
        {
            for (var i = 0; i < row.Count; i++)
            {
                if (i > 0)
                    sb.Append(',');

                sb.Append(Escape(row[i]));
            }

            sb.AppendLine();
        }

        private static string Escape(string? value)
        {
            if (value is null)
                return "";

            var needsQuotes =
                value.Contains(',') ||
                value.Contains('"') ||
                value.Contains('\r') ||
                value.Contains('\n');

            if (!needsQuotes)
                return value;

            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        private static List<List<string?>> ParseCsv(string text)
        {
            var rows = new List<List<string?>>();
            var row = new List<string?>();
            var field = new StringBuilder();

            var inQuotes = false;

            for (var i = 0; i < text.Length; i++)
            {
                var ch = text[i];

                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"')
                        {
                            field.Append('"');
                            i++;
                            continue;
                        }

                        inQuotes = false;
                        continue;
                    }

                    field.Append(ch);
                    continue;
                }

                if (ch == '"')
                {
                    inQuotes = true;
                    continue;
                }

                if (ch == ',')
                {
                    row.Add(field.ToString());
                    field.Clear();
                    continue;
                }

                if (ch == '\r')
                    continue;

                if (ch == '\n')
                {
                    row.Add(field.ToString());
                    field.Clear();
                    rows.Add(row);
                    row = new List<string?>();
                    continue;
                }

                field.Append(ch);
            }

            row.Add(field.ToString());

            if (row.Count > 1 || !string.IsNullOrEmpty(row[0]))
                rows.Add(row);

            return rows;
        }
    }
}