#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace PaperGreen.Application.CommonFiles
{
    public enum FileDataFormat
    {
        Csv = 0,
        Xlsx = 1
    }

    public enum FileProcessIssueSeverity
    {
        Info = 0,
        Warning = 1,
        Error = 2
    }

    public sealed class FileProcessIssue
    {
        public FileProcessIssue(
            FileProcessIssueSeverity severity,
            string code,
            string message,
            int? rowNumber = null,
            string? columnName = null)
        {
            Severity = severity;
            Code = string.IsNullOrWhiteSpace(code) ? "UNKNOWN" : code.Trim();
            Message = string.IsNullOrWhiteSpace(message) ? "Unknown file processing issue." : message.Trim();
            RowNumber = rowNumber;
            ColumnName = string.IsNullOrWhiteSpace(columnName) ? null : columnName.Trim();
        }

        public FileProcessIssueSeverity Severity { get; }
        public string Code { get; }
        public string Message { get; }
        public int? RowNumber { get; }
        public string? ColumnName { get; }
    }

    public sealed class FileReadOptions
    {
        public string FilePath { get; init; } = "";
        public string? WorksheetName { get; init; }
        public bool HasHeaderRow { get; init; } = true;
    }

    public sealed class FileWriteOptions
    {
        public string FilePath { get; init; } = "";
        public string? WorksheetName { get; init; }
        public IReadOnlyList<string> Headers { get; init; } = Array.Empty<string>();
        public IReadOnlyList<IReadOnlyList<string?>> Rows { get; init; } = Array.Empty<IReadOnlyList<string?>>();
    }

    public sealed class FileTableRow
    {
        public FileTableRow(int rowNumber, IReadOnlyList<string?> values)
        {
            if (rowNumber <= 0)
                throw new ArgumentOutOfRangeException(nameof(rowNumber));

            RowNumber = rowNumber;
            Values = values ?? throw new ArgumentNullException(nameof(values));
        }

        public int RowNumber { get; }
        public IReadOnlyList<string?> Values { get; }
    }

    public sealed class FileTableData
    {
        public FileTableData(IReadOnlyList<string> headers, IReadOnlyList<FileTableRow> rows)
        {
            Headers = headers ?? throw new ArgumentNullException(nameof(headers));
            Rows = rows ?? throw new ArgumentNullException(nameof(rows));
        }

        public IReadOnlyList<string> Headers { get; }
        public IReadOnlyList<FileTableRow> Rows { get; }
    }

    public sealed class FileImportRowContext
    {
        private readonly IReadOnlyDictionary<string, int> _headerIndexMap;

        public FileImportRowContext(
            IReadOnlyList<string> headers,
            int rowNumber,
            IReadOnlyList<string?> values)
        {
            Headers = headers ?? throw new ArgumentNullException(nameof(headers));
            RowNumber = rowNumber;
            Values = values ?? throw new ArgumentNullException(nameof(values));

            var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < Headers.Count; i++)
            {
                var key = (Headers[i] ?? "").Trim();
                if (string.IsNullOrWhiteSpace(key))
                    continue;

                if (!map.ContainsKey(key))
                    map[key] = i;
            }

            _headerIndexMap = new ReadOnlyDictionary<string, int>(map);
        }

        public IReadOnlyList<string> Headers { get; }
        public int RowNumber { get; }
        public IReadOnlyList<string?> Values { get; }

        public bool TryGet(string headerName, out string? value)
        {
            value = null;

            if (string.IsNullOrWhiteSpace(headerName))
                return false;

            if (!_headerIndexMap.TryGetValue(headerName.Trim(), out var index))
                return false;

            value = index >= 0 && index < Values.Count
                ? Values[index]
                : null;

            return true;
        }

        public string? Get(string headerName)
        {
            return TryGet(headerName, out var value)
                ? value
                : null;
        }

        public string? Get(int index)
        {
            if (index < 0 || index >= Values.Count)
                return null;

            return Values[index];
        }
    }

    public sealed class FileImportRowParseResult<TRecord>
    {
        private FileImportRowParseResult(
            bool isSuccess,
            TRecord? record,
            IReadOnlyCollection<FileProcessIssue> issues)
        {
            IsSuccess = isSuccess;
            Record = record;
            Issues = issues ?? Array.Empty<FileProcessIssue>();
        }

        public bool IsSuccess { get; }
        public TRecord? Record { get; }
        public IReadOnlyCollection<FileProcessIssue> Issues { get; }

        public static FileImportRowParseResult<TRecord> Success(
            TRecord record,
            params FileProcessIssue[] issues)
        {
            if (record is null)
                throw new ArgumentNullException(nameof(record));

            return new FileImportRowParseResult<TRecord>(true, record, issues ?? Array.Empty<FileProcessIssue>());
        }

        public static FileImportRowParseResult<TRecord> Fail(
            params FileProcessIssue[] issues)
        {
            return new FileImportRowParseResult<TRecord>(false, default, issues ?? Array.Empty<FileProcessIssue>());
        }
    }

    public sealed class FileImportRequest<TRecord>
    {
        public string FilePath { get; init; } = "";
        public FileDataFormat? Format { get; init; }
        public string? WorksheetName { get; init; }
        public bool HasHeaderRow { get; init; } = true;
        public Func<FileImportRowContext, FileImportRowParseResult<TRecord>> RowParser { get; init; } = null!;
    }

    public sealed class FileColumnDefinition<TRecord>
    {
        public FileColumnDefinition(string header, Func<TRecord, string?> valueSelector)
        {
            Header = string.IsNullOrWhiteSpace(header)
                ? throw new ArgumentException("Header is required.", nameof(header))
                : header.Trim();

            ValueSelector = valueSelector ?? throw new ArgumentNullException(nameof(valueSelector));
        }

        public string Header { get; }
        public Func<TRecord, string?> ValueSelector { get; }
    }

    public sealed class FileExportRequest<TRecord>
    {
        public string FilePath { get; init; } = "";
        public FileDataFormat? Format { get; init; }
        public string? WorksheetName { get; init; }
        public IReadOnlyCollection<TRecord> Records { get; init; } = Array.Empty<TRecord>();
        public IReadOnlyList<FileColumnDefinition<TRecord>> Columns { get; init; } = Array.Empty<FileColumnDefinition<TRecord>>();
    }

    public sealed class FileImportResult<TRecord>
    {
        public FileImportResult(
            string filePath,
            FileDataFormat format,
            IReadOnlyList<TRecord> records,
            IReadOnlyList<FileProcessIssue> issues,
            int totalRowCount,
            int successRowCount,
            int failedRowCount)
        {
            FilePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
            Format = format;
            Records = records ?? throw new ArgumentNullException(nameof(records));
            Issues = issues ?? throw new ArgumentNullException(nameof(issues));
            TotalRowCount = totalRowCount;
            SuccessRowCount = successRowCount;
            FailedRowCount = failedRowCount;
        }

        public string FilePath { get; }
        public FileDataFormat Format { get; }
        public IReadOnlyList<TRecord> Records { get; }
        public IReadOnlyList<FileProcessIssue> Issues { get; }
        public int TotalRowCount { get; }
        public int SuccessRowCount { get; }
        public int FailedRowCount { get; }
        public int WarningCount => Issues.Count(x => x.Severity == FileProcessIssueSeverity.Warning);
        public bool HasErrors => FailedRowCount > 0 || Issues.Any(x => x.Severity == FileProcessIssueSeverity.Error);
    }

    public sealed class FileExportResult
    {
        public FileExportResult(
            string filePath,
            FileDataFormat format,
            int rowCount,
            IReadOnlyList<FileProcessIssue>? issues = null)
        {
            FilePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
            Format = format;
            RowCount = rowCount;
            Issues = issues ?? Array.Empty<FileProcessIssue>();
        }

        public string FilePath { get; }
        public FileDataFormat Format { get; }
        public int RowCount { get; }
        public IReadOnlyList<FileProcessIssue> Issues { get; }
        public bool HasErrors => Issues.Any(x => x.Severity == FileProcessIssueSeverity.Error);
    }
}