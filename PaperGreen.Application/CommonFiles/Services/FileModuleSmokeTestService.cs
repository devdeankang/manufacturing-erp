#nullable enable
using PaperGreen.Application.CommonFiles;
using PaperGreen.Application.CommonFiles.Services;
using PaperGreen.Application.Sales;
using PaperGreen.Application.Sales.Import;
using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Application.CommonFiles.Services
{
    public sealed class FileModuleSmokeTestService
    {
        private readonly CommonFileImportService _importService;
        private readonly CommonFileExportService _exportService;
        private readonly SalesDailyImportRowParser _salesParser;

        public FileModuleSmokeTestService(
            CommonFileImportService importService,
            CommonFileExportService exportService,
            SalesDailyImportRowParser salesParser)
        {
            _importService = importService ?? throw new ArgumentNullException(nameof(importService));
            _exportService = exportService ?? throw new ArgumentNullException(nameof(exportService));
            _salesParser = salesParser ?? throw new ArgumentNullException(nameof(salesParser));
        }

        public async Task<string> RunImportSmokeTestAsync(
            string filePath,
            CancellationToken ct = default)
        {
            var result = await _importService.ImportAsync(
                new FileImportRequest<SalesDailyRecordDto>
                {
                    FilePath = filePath,
                    RowParser = _salesParser.Parse
                },
                ct);

            var sb = new StringBuilder();
            sb.AppendLine("[Import Test Result]");
            sb.AppendLine($"FilePath: {result.FilePath}");
            sb.AppendLine($"Format: {result.Format}");
            sb.AppendLine($"TotalRowCount: {result.TotalRowCount}");
            sb.AppendLine($"SuccessRowCount: {result.SuccessRowCount}");
            sb.AppendLine($"FailedRowCount: {result.FailedRowCount}");
            sb.AppendLine($"WarningCount: {result.WarningCount}");
            sb.AppendLine();

            if (result.Records.Count > 0)
            {
                sb.AppendLine("[Imported Records]");
                foreach (var r in result.Records)
                {
                    sb.AppendLine(
                        $"{r.SalesDate:yyyy-MM-dd} / {r.WhCd} / {r.ItemCode} / {r.ItemName} / Qty={r.Qty}");
                }

                sb.AppendLine();
            }

            if (result.Issues.Count > 0)
            {
                sb.AppendLine("[Issues]");
                foreach (var issue in result.Issues)
                {
                    sb.AppendLine(
                        $"Severity={issue.Severity}, Code={issue.Code}, Row={issue.RowNumber}, Column={issue.ColumnName}, Message={issue.Message}");
                }
            }

            return sb.ToString();
        }

        public async Task<string> RunExportSmokeTestAsync(
            string filePath,
            CancellationToken ct = default)
        {
            var records = new[]
            {
                new SalesDailyRecordDto
                {
                    SalesDate = new DateOnly(2026, 3, 18),
                    WhCd = "WH01",
                    ItemCode = "ITEM001",
                    ItemName = "종이컵A",
                    Qty = 120,
                    SourceSystem = "TEST",
                    SyncCorrelationId = "TEST001",
                    SyncedAtUtc = DateTimeOffset.UtcNow
                },
                new SalesDailyRecordDto
                {
                    SalesDate = new DateOnly(2026, 3, 18),
                    WhCd = "WH01",
                    ItemCode = "ITEM002",
                    ItemName = "종이컵B",
                    Qty = 50,
                    SourceSystem = "TEST",
                    SyncCorrelationId = "TEST002",
                    SyncedAtUtc = DateTimeOffset.UtcNow
                }
            };

            var result = await _exportService.ExportAsync(
                new FileExportRequest<SalesDailyRecordDto>
                {
                    FilePath = filePath,
                    Records = records,
                    Columns =
                    [
                        new FileColumnDefinition<SalesDailyRecordDto>("SalesDate", x => x.SalesDate.ToString("yyyy-MM-dd")),
                        new FileColumnDefinition<SalesDailyRecordDto>("WhCd", x => x.WhCd),
                        new FileColumnDefinition<SalesDailyRecordDto>("ItemCode", x => x.ItemCode),
                        new FileColumnDefinition<SalesDailyRecordDto>("ItemName", x => x.ItemName),
                        new FileColumnDefinition<SalesDailyRecordDto>("Qty", x => x.Qty.ToString())
                    ]
                },
                ct);

            return
                "[Export Test Result]" + Environment.NewLine +
                $"FilePath: {result.FilePath}" + Environment.NewLine +
                $"Format: {result.Format}" + Environment.NewLine +
                $"RowCount: {result.RowCount}";
        }
    }
}