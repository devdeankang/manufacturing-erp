#nullable enable
using PaperGreen.Application.CommonFiles;
using PaperGreen.Application.CommonFiles.Services;
using PaperGreen.Application.Inventory;
using PaperGreen.Application.Inventory.Import;
using PaperGreen.Infrastructure.InventoryApi;
using PaperGreen.Wpf.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace PaperGreen.Wpf.ViewModels.Inventory
{
    public sealed class InventoryManualInputViewModel : INotifyPropertyChanged
    {
        private readonly IInventoryCentralRepository _centralRepository;
        private readonly InventoryWorkflowContext _context;
        private readonly CommonFileImportService _fileImportService;
        private readonly OpeningStockImportRowParser _openingStockImportRowParser;

        public ObservableCollection<InventoryManualEntryRow> Rows { get; } = new();
        public ObservableCollection<string> ItemOptions { get; } = new();
        public ObservableCollection<InventoryWarehouseOption> WarehouseOptions { get; } = new();

        private bool _isSubmitting;
        public bool IsSubmitting
        {
            get => _isSubmitting;
            private set
            {
                if (_isSubmitting == value) return;
                _isSubmitting = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsBusy));
            }
        }

        public bool IsBusy => IsSubmitting || _context.IsBusy;

        public string StatusText
        {
            get => _context.StatusText;
            set
            {
                if (_context.StatusText == value) return;
                _context.StatusText = value;
                OnPropertyChanged();
            }
        }

        public event EventHandler? SaveCompleted;

        public InventoryManualInputViewModel(
            IInventoryCentralRepository centralRepository,
            InventoryWorkflowContext context,
            CommonFileImportService fileImportService,
            OpeningStockImportRowParser openingStockImportRowParser)
        {
            _centralRepository = centralRepository ?? throw new ArgumentNullException(nameof(centralRepository));
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _fileImportService = fileImportService ?? throw new ArgumentNullException(nameof(fileImportService));
            _openingStockImportRowParser = openingStockImportRowParser ?? throw new ArgumentNullException(nameof(openingStockImportRowParser));

            _context.PropertyChanged += OnWorkflowContextPropertyChanged;

            LoadWarehouseOptions();

            if (string.IsNullOrWhiteSpace(_context.ClientId))
                _context.ClientId = (Environment.GetEnvironmentVariable("PG_CLIENT_ID") ?? "").Trim();

            if (string.IsNullOrWhiteSpace(_context.ClientId))
                _context.ClientId = Environment.MachineName;

            if (string.IsNullOrWhiteSpace(_context.WorkerName))
                _context.WorkerName = (Environment.GetEnvironmentVariable("PG_WORKER") ?? "").Trim();

            if (string.IsNullOrWhiteSpace(_context.WorkerName))
                _context.WorkerName = Environment.UserName;
        }

        private void OnWorkflowContextPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(InventoryWorkflowContext.StatusText):
                    OnPropertyChanged(nameof(StatusText));
                    break;
                case nameof(InventoryWorkflowContext.IsBusy):
                    OnPropertyChanged(nameof(IsBusy));
                    break;
            }
        }

        private void LoadWarehouseOptions()
        {
            InventoryWarehouseCatalogLoader.EnsureSeedFileExists();

            WarehouseOptions.Clear();

            foreach (var option in InventoryWarehouseCatalogLoader.Load())
                WarehouseOptions.Add(option);

            if (string.IsNullOrWhiteSpace(_context.SelectedWarehouseCode))
                _context.SelectedWarehouseCode = WarehouseOptions.FirstOrDefault()?.Code ?? "";
        }

        public void AddRow(InventoryEntryType entryType = InventoryEntryType.OpeningStock)
        {
            var baseDate = (_context.BaseDate ?? _context.DateFrom ?? DateTime.Today).Date;

            Rows.Add(new InventoryManualEntryRow
            {
                BaseDate = baseDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                WarehouseCode = string.IsNullOrWhiteSpace(_context.SelectedWarehouseCode)
                    ? (WarehouseOptions.FirstOrDefault()?.Code ?? "")
                    : _context.SelectedWarehouseCode,
                EntryType = entryType,
                Qty = 0m,
                Note = ""
            });
        }

        public void RemoveSelectedRows()
        {
            var selected = Rows.Where(x => x.IsSelected).ToList();
            foreach (var row in selected)
                Rows.Remove(row);
        }

        public void ClearRows()
        {
            Rows.Clear();
        }

        public int CountConflictRows()
        {
            return Rows.Count(x => x.HasConflict);
        }

        public void ApplyServerQtyToConflictRows()
        {
            foreach (var row in Rows.Where(x => x.HasConflict && x.ServerQty.HasValue))
            {
                row.Qty = Math.Abs(row.ServerQty.Value);
                row.ExpectedVersion = row.ServerVersion;
                row.ClearConflict();
            }
        }

        public void ClearConflictRows()
        {
            foreach (var row in Rows.Where(x => x.HasConflict))
                row.ClearConflict();
        }

        public Task RetryConflictRowsAsync(CancellationToken ct = default)
        {
            var conflictRows = Rows.Where(x => x.HasConflict).ToList();
            return SubmitCoreAsync(conflictRows, ct);
        }

        public Task SubmitAsync(CancellationToken ct = default)
        {
            var allRows = Rows.ToList();
            return SubmitCoreAsync(allRows, ct);
        }

        public async Task<FileImportResult<OpeningStockImportRecordDto>> ImportOpeningStockFromFileAsync(
            string filePath,
            bool replaceExistingOpeningStockRows,
            CancellationToken ct = default)
        {
            if (IsSubmitting || _context.IsBusy)
                throw new InvalidOperationException("다른 작업이 진행 중입니다.");

            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("filePath is required.", nameof(filePath));

            if (!File.Exists(filePath))
                throw new FileNotFoundException("Import 파일을 찾을 수 없습니다.", filePath);

            _context.IsBusy = true;
            StatusText = "기초재고 Import 처리 중..";

            try
            {
                var result = await _fileImportService.ImportAsync(
                    new FileImportRequest<OpeningStockImportRecordDto>
                    {
                        FilePath = filePath,
                        RowParser = _openingStockImportRowParser.Parse
                    },
                    ct).ConfigureAwait(false);

                if (replaceExistingOpeningStockRows)
                {
                    var existingOpeningRows = Rows
                        .Where(x => x.EntryType == InventoryEntryType.OpeningStock)
                        .ToList();

                    foreach (var row in existingOpeningRows)
                        Rows.Remove(row);
                }

                foreach (var record in result.Records)
                {
                    ct.ThrowIfCancellationRequested();
                    Rows.Add(ToOpeningStockRow(record));
                }

                StatusText =
                    $"기초재고 Import 완료 (성공 {result.SuccessRowCount}, 실패 {result.FailedRowCount}, 이슈 {result.Issues.Count})";

                return result;
            }
            finally
            {
                _context.IsBusy = false;
            }
        }

        private InventoryManualEntryRow ToOpeningStockRow(OpeningStockImportRecordDto record)
        {
            var baseDate = string.IsNullOrWhiteSpace(record.BaseDate)
                ? (_context.BaseDate ?? _context.DateFrom ?? DateTime.Today).Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : record.BaseDate!.Trim();

            var warehouseCode = string.IsNullOrWhiteSpace(record.WhCd)
                ? _context.SelectedWarehouseCode
                : record.WhCd!.Trim();

            return new InventoryManualEntryRow
            {
                BaseDate = baseDate,
                WarehouseCode = warehouseCode,
                EntryType = InventoryEntryType.OpeningStock,
                ItemCode = record.ItemCode.Trim(),
                ItemName = (record.ItemName ?? "").Trim(),
                Qty = record.Qty,
                Note = string.IsNullOrWhiteSpace(record.Note)
                    ? "FILE_IMPORT_OPENING_STOCK"
                    : record.Note!.Trim(),
                RequestId = Guid.NewGuid().ToString("N")
            };
        }

        private async Task SubmitCoreAsync(IReadOnlyList<InventoryManualEntryRow> targetRows, CancellationToken ct)
        {
            if (IsSubmitting || _context.IsBusy)
                return;

            if (targetRows.Count == 0)
                throw new InvalidOperationException("저장할 수기입력 행이 없습니다.");

            NormalizeRows(targetRows);
            ValidateRows(targetRows);

            IsSubmitting = true;
            _context.IsBusy = true;
            StatusText = "수기입력 저장 중..";

            try
            {
                var successCount = 0;
                var duplicateCount = 0;
                var conflictCount = 0;
                var failedCount = 0;

                foreach (var row in targetRows)
                    row.ClearConflict();

                foreach (var row in targetRows)
                {
                    ct.ThrowIfCancellationRequested();

                    try
                    {
                        if (row.IsActualStockType)
                        {
                            var actualResult = await SaveActualStockAsync(row, ct).ConfigureAwait(false);

                            if (actualResult.Duplicated)
                                duplicateCount++;
                            else
                                successCount++;

                            ApplySuccess(row, actualResult.SnapshotId, actualResult.Version);
                            continue;
                        }

                        var adjustResult = await SaveManualAdjustAsync(row, ct).ConfigureAwait(false);

                        if (adjustResult.Duplicated)
                            duplicateCount++;
                        else
                            successCount++;

                        ApplySuccess(row, adjustResult.SnapshotId, adjustResult.Version);
                    }
                    catch (InventoryApiConflictException ex)
                    {
                        conflictCount++;
                        row.SetConflict(
                            "버전 충돌",
                            ex.Current?.Qty,
                            ex.Current?.Version);

                        row.ExpectedVersion = ex.Current?.Version;
                    }
                    catch (Exception ex)
                    {
                        failedCount++;
                        row.SetConflict(ex.Message, null, null);
                    }
                }

                StatusText =
                    $"수기입력 처리 완료 (성공 {successCount}, 중복 {duplicateCount}, 충돌 {conflictCount}, 실패 {failedCount})";

                SaveCompleted?.Invoke(this, EventArgs.Empty);
            }
            finally
            {
                IsSubmitting = false;
                _context.IsBusy = false;
            }
        }

        private async Task<ManualAdjustResultDto> SaveManualAdjustAsync(
            InventoryManualEntryRow row,
            CancellationToken ct)
        {
            var deltaQty = row.EntryType switch
            {
                InventoryEntryType.ManualSalesDeduct => -Math.Abs(row.Qty),
                InventoryEntryType.StockAdjust => row.Qty,
                _ => throw new InvalidOperationException($"지원하지 않는 수기조정 타입입니다. EntryType={row.EntryType}")
            };

            var adjustmentType = row.EntryType switch
            {
                InventoryEntryType.ManualSalesDeduct => InventoryAdjustmentType.ManualSaleDeduct,
                InventoryEntryType.StockAdjust => InventoryAdjustmentType.ManualStockAdjust,
                _ => throw new InvalidOperationException($"지원하지 않는 수기조정 타입입니다. EntryType={row.EntryType}")
            };

            var command = new ManualAdjustCommandDto
            {
                BaseDate = row.BaseDate,
                WhCd = row.WarehouseCode,
                ItemCode = row.ItemCode,
                ItemName = string.IsNullOrWhiteSpace(row.ItemName) ? null : row.ItemName.Trim(),
                DeltaQty = deltaQty,
                Worker = _context.WorkerName,
                ExpectedVersion = row.ExpectedVersion ?? row.Version,
                Note = string.IsNullOrWhiteSpace(row.Note) ? null : row.Note.Trim(),
                ClientId = string.IsNullOrWhiteSpace(_context.ClientId) ? null : _context.ClientId,
                RequestId = row.RequestId,
                AdjustmentType = adjustmentType,
                Reason = row.EntryType switch
                {
                    InventoryEntryType.ManualSalesDeduct => "WPF_MANUAL_SALES_DEDUCT",
                    InventoryEntryType.StockAdjust => "WPF_MANUAL_STOCK_ADJUST",
                    _ => null
                }
            };

            return await _centralRepository.ManualAdjustAsync(command, ct).ConfigureAwait(false);
        }

        private async Task<ActualStockResultDto> SaveActualStockAsync(
            InventoryManualEntryRow row,
            CancellationToken ct)
        {
            var command = new ActualStockCommandDto
            {
                BaseDate = row.BaseDate,
                WhCd = row.WarehouseCode,
                ItemCode = row.ItemCode,
                ItemName = string.IsNullOrWhiteSpace(row.ItemName) ? null : row.ItemName.Trim(),
                ActualQty = row.Qty,
                Worker = _context.WorkerName,
                ExpectedVersion = row.ExpectedVersion ?? row.Version,
                Note = string.IsNullOrWhiteSpace(row.Note) ? null : row.Note.Trim(),
                ClientId = string.IsNullOrWhiteSpace(_context.ClientId) ? null : _context.ClientId,
                RequestId = row.RequestId
            };

            return await _centralRepository.SaveActualStockAsync(command, ct).ConfigureAwait(false);
        }

        private static void ApplySuccess(InventoryManualEntryRow row, string? snapshotId, int? version)
        {
            row.ClearConflict();
            row.SnapshotId = snapshotId ?? row.SnapshotId;
            row.Version = version ?? row.Version;
            row.ExpectedVersion = version ?? row.ExpectedVersion;
            row.RequestId = Guid.NewGuid().ToString("N");
        }

        private void NormalizeRows(IEnumerable<InventoryManualEntryRow> rows)
        {
            foreach (var row in rows)
            {
                if (string.IsNullOrWhiteSpace(row.BaseDate))
                {
                    row.BaseDate = (_context.BaseDate ?? _context.DateFrom ?? DateTime.Today)
                        .Date
                        .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                }

                if (string.IsNullOrWhiteSpace(row.WarehouseCode))
                    row.WarehouseCode = _context.SelectedWarehouseCode;

                row.ItemCode = (row.ItemCode ?? string.Empty).Trim();
                row.ItemName = (row.ItemName ?? string.Empty).Trim();
                row.Note = (row.Note ?? string.Empty).Trim();
                row.RequestId = string.IsNullOrWhiteSpace(row.RequestId)
                    ? Guid.NewGuid().ToString("N")
                    : row.RequestId.Trim();
            }
        }

        private void ValidateRows(IEnumerable<InventoryManualEntryRow> rows)
        {
            if (string.IsNullOrWhiteSpace(_context.WorkerName))
                throw new InvalidOperationException("작업자명이 비어 있습니다.");

            foreach (var row in rows)
            {
                if (string.IsNullOrWhiteSpace(row.BaseDate))
                    throw new InvalidOperationException("기준일은 필수입니다.");

                if (!DateTime.TryParseExact(
                        row.BaseDate,
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out _))
                {
                    throw new InvalidOperationException($"기준일 형식이 올바르지 않습니다. BaseDate={row.BaseDate}");
                }

                if (string.IsNullOrWhiteSpace(row.WarehouseCode))
                    throw new InvalidOperationException("창고코드는 필수입니다.");

                if (string.IsNullOrWhiteSpace(row.ItemCode))
                    throw new InvalidOperationException("품목코드는 필수입니다.");

                if (row.Qty < 0 && row.EntryType is InventoryEntryType.OpeningStock or InventoryEntryType.ActualStock)
                    throw new InvalidOperationException("기초재고/실재고 입력 수량은 0 이상이어야 합니다.");

                if (row.Qty < 0 && row.EntryType == InventoryEntryType.ManualSalesDeduct)
                    throw new InvalidOperationException("누락 판매 차감 수량은 0 이상으로 입력해주세요. 저장 시 자동으로 차감 처리됩니다.");
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}