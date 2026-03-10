#nullable enable
using PaperGreen.Application.Inventory;
using PaperGreen.Infrastructure.InventoryApi;
using PaperGreen.Wpf.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Threading;
using WpfApplication = System.Windows.Application;

namespace PaperGreen.Wpf.ViewModels.Inventory
{
    public enum ManualInputMode
    {
        SaleDeduct = 0,
        AddStockAdjust = 1
    }

    public class InventoryMainViewModel : INotifyPropertyChanged
    {
        private bool _isInitializing;
        private bool _isReloading;
        private bool _isSubmitting;

        private readonly IInventoryCentralRepository _central;

        public ObservableCollection<InventoryRow> Rows { get; } = new();
        public ObservableCollection<InventoryRow> ManualRows { get; } = new();
        public ObservableCollection<string> ItemOptions { get; } = new();
        public ObservableCollection<InventoryWarehouseOption> WarehouseOptions { get; } = new();
        public ObservableCollection<InventoryEditLog> EditLogs { get; } = new();

        public ICollectionView RowsView { get; private set; } = null!;

        private bool _isAllDates = false;
        public bool IsAllDates
        {
            get => _isAllDates;
            set
            {
                if (_isAllDates == value) return;
                _isAllDates = value;
                OnPropertyChanged();
            }
        }

        private DateTime? _dateFrom = DateTime.Today;
        public DateTime? DateFrom
        {
            get => _dateFrom;
            set
            {
                if (_dateFrom?.Date == value?.Date) return;
                _dateFrom = value?.Date;
                OnPropertyChanged();
            }
        }

        private DateTime? _dateTo = DateTime.Today;
        public DateTime? DateTo
        {
            get => _dateTo;
            set
            {
                if (_dateTo?.Date == value?.Date) return;
                _dateTo = value?.Date;
                OnPropertyChanged();
            }
        }

        private string _selectedItem = "전체품목";
        public string SelectedItem
        {
            get => _selectedItem;
            set
            {
                if (_selectedItem == value) return;
                _selectedItem = value;
                OnPropertyChanged();

                if (_isInitializing) return;
                ApplyFilter();
            }
        }

        public bool IsBusy => _isReloading || _isSubmitting;

        private string _statusText = "";
        public string StatusText
        {
            get => _statusText;
            set
            {
                if (_statusText == value) return;
                _statusText = value;
                OnPropertyChanged();
            }
        }

        private double _zoom = 1.0;
        public double Zoom
        {
            get => _zoom;
            set
            {
                var clamped = Math.Clamp(value, 0.7, 1.6);
                if (Math.Abs(_zoom - clamped) < 0.0001) return;
                _zoom = clamped;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ZoomText));
            }
        }

        public string ZoomText => $"{(int)(Zoom * 100)}%";

        public string ClientId { get; private set; } =
            (Environment.GetEnvironmentVariable("PG_CLIENT_ID") ?? "").Trim();

        public string WorkerName { get; set; } =
            (Environment.GetEnvironmentVariable("PG_WORKER") ?? "").Trim();

        private ManualInputMode _manualMode = ManualInputMode.SaleDeduct;
        public ManualInputMode ManualMode
        {
            get => _manualMode;
            set
            {
                if (_manualMode == value) return;
                _manualMode = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ManualModeText));
            }
        }

        public string ManualModeText =>
            ManualMode == ManualInputMode.SaleDeduct
                ? "미등록 판매 차감 (저장 시 음수 반영)"
                : "수기 재고 증감 (입력값이 현재 재고에 가감됨)";

        public InventoryMainViewModel(IInventoryCentralRepository central)
        {
            _central = central ?? throw new ArgumentNullException(nameof(central));

            if (string.IsNullOrWhiteSpace(ClientId))
                ClientId = Environment.MachineName;

            if (string.IsNullOrWhiteSpace(WorkerName))
                WorkerName = Environment.UserName;

            _isInitializing = true;

            ItemOptions.Clear();
            ItemOptions.Add("전체품목");
            _selectedItem = "전체품목";

            LoadWarehouseOptions();

            _isAllDates = false;
            _dateFrom = DateTime.Today;
            _dateTo = DateTime.Today;

            RowsView = CollectionViewSource.GetDefaultView(Rows);

            _isInitializing = false;

            ApplyFilter();
            StatusText = "초기화 완료";
        }

        public void LoadWarehouseOptions()
        {
            InventoryWarehouseCatalogLoader.EnsureSeedFileExists();

            WarehouseOptions.Clear();

            foreach (var option in InventoryWarehouseCatalogLoader.Load())
                WarehouseOptions.Add(option);

            OnPropertyChanged(nameof(WarehouseOptions));
        }

        private static string ToBaseDateString(DateTime dt)
            => dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static string ToRowDateString(DateTime dt)
            => dt.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

        private void RefreshBusyState()
        {
            OnPropertyChanged(nameof(IsBusy));
        }

        private async Task SetReloadingAsync(bool value)
        {
            await RunOnUiAsync(() =>
            {
                if (_isReloading == value) return;
                _isReloading = value;
                RefreshBusyState();
            }).ConfigureAwait(false);
        }

        private async Task SetSubmittingAsync(bool value)
        {
            await RunOnUiAsync(() =>
            {
                if (_isSubmitting == value) return;
                _isSubmitting = value;
                RefreshBusyState();
            }).ConfigureAwait(false);
        }

        public Task ReloadBaseDateAsync(CancellationToken ct = default)
        {
            return ReloadBaseDateAsync(showErrorDialog: true, ct: ct);
        }

        public async Task ReloadBaseDateAsync(bool showErrorDialog, CancellationToken ct = default)
        {
            if (_isReloading) return;

            var fromDt = (DateFrom ?? DateTime.Today).Date;
            var toDt = (DateTo ?? fromDt).Date;

            if (fromDt > toDt)
            {
                await RunOnUiAsync(() =>
                {
                    StatusText = "조회 실패 (기간 오류)";

                    if (!showErrorDialog) return;

                    MessageBox.Show(
                        "조회 시작일은 종료일보다 클 수 없습니다.",
                        "기간 입력 오류",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }).ConfigureAwait(false);

                return;
            }

            var dateFrom = ToBaseDateString(fromDt);
            var dateTo = ToBaseDateString(toDt);

            await SetReloadingAsync(true).ConfigureAwait(false);
            await RunOnUiAsync(() => StatusText = $"중앙DB 조회 중.. ({dateFrom} ~ {dateTo})").ConfigureAwait(false);

            try
            {
                var rows = await _central.QueryAsync(dateFrom, dateTo, whCd: null, itemCode: null, ct: ct).ConfigureAwait(false);

                await RunOnUiAsync(() =>
                {
                    Rows.Clear();
                    ItemOptions.Clear();
                    ItemOptions.Add("전체품목");

                    var i = 1;
                    foreach (var r in rows)
                    {
                        var mapped = MapSnapshotToRow(r, i++);
                        Rows.Add(mapped);
                        AddItemOptionIfMissing(mapped.ItemCode);
                    }

                    ApplyFilter();
                    StatusText = $"조회 완료 (기간: {dateFrom} ~ {dateTo}, 행: {Rows.Count})";
                }).ConfigureAwait(false);
            }
            catch (InventoryApiTimeoutException tex)
            {
                await RunOnUiAsync(() =>
                {
                    StatusText = $"조회 시간 초과 ({tex.TimeoutSeconds}초)";
                    if (!showErrorDialog) return;

                    MessageBox.Show(
                        "중앙DB 조회 시간이 초과되었습니다.\n\n" +
                        $"요청 경로: {tex.Path}\n" +
                        $"타임아웃: {tex.TimeoutSeconds}초\n\n" +
                        "1. Inventory API 서버 실행 여부\n" +
                        "2. API 서버의 Supabase/Postgres 연결 여부\n" +
                        "3. 필요 시 PG_INVENTORY_API_TIMEOUT_SECONDS 확대",
                        "중앙DB 조회 시간 초과",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                await RunOnUiAsync(() =>
                {
                    StatusText = "조회 취소됨";
                }).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                await RunOnUiAsync(() =>
                {
                    StatusText = "조회 실패 (오류 발생)";
                    if (!showErrorDialog) return;

                    MessageBox.Show(ex.ToString(), "중앙DB 조회 실패", MessageBoxButton.OK, MessageBoxImage.Error);
                }).ConfigureAwait(false);
            }
            finally
            {
                await SetReloadingAsync(false).ConfigureAwait(false);
            }
        }

        private InventoryRow MapSnapshotToRow(InventorySnapshotDto dto, int no)
        {
            var dt = DateTime.TryParse(dto.BaseDate, out var parsed)
                ? parsed.Date
                : (DateFrom ?? DateTime.Today).Date;

            var isManual = dto.IsManual == true
                           || string.Equals(dto.Source, "manual", StringComparison.OrdinalIgnoreCase);

            return new InventoryRow
            {
                No = no,
                Date = ToRowDateString(dt),
                WarehouseCode = dto.WhCd ?? "",
                ItemCode = dto.ItemCode ?? "",
                ItemName = dto.ItemCode ?? "",// TODO: 현재 API 응답에 ItemName이 없어 임시로 ItemCode를 표시함.추후 품목마스터 또는 계산 조회 DTO에 ItemName을 포함시켜 교체해야함.
                Qty = dto.Qty,
                Note = dto.Remark ?? "",
                IsManual = isManual,
                IsEdited = false,
                IsSelected = false,
                SnapshotId = dto.SnapshotId,
                Version = dto.Version,
                ManualLastBy = dto.ManualLastBy,
                ManualLastAt = dto.ManualLastAt
            };
        }

        public void AddEmptyManualRow()
        {
            var defaultWarehouseCode = WarehouseOptions.FirstOrDefault()?.Code ?? "";

            ManualRows.Add(new InventoryRow
            {
                IsSelected = false,
                IsManual = true,
                Date = ToRowDateString((DateFrom ?? DateTime.Today).Date),
                WarehouseCode = defaultWarehouseCode,
                ItemName = "",
                ItemCode = "",
                Qty = 0,
                Note = "",
                RequestId = Guid.NewGuid().ToString("N")
            });
        }

        public void RemoveSelectedManualRows()
        {
            var selected = ManualRows.Where(x => x.IsSelected).ToList();
            if (selected.Count == 0) return;

            foreach (var row in selected)
                ManualRows.Remove(row);
        }

        public void ClearManualRows()
        {
            ManualRows.Clear();
        }

        public int CountManualConflictRows()
        {
            return ManualRows.Count(x => x.HasConflict);
        }

        public void ClearConflictRows()
        {
            foreach (var row in ManualRows.Where(x => x.HasConflict))
                row.ClearConflict();
        }

        public void ApplyServerQtyToConflictRows()
        {
            foreach (var row in ManualRows.Where(x => x.HasConflict && x.ServerQty.HasValue))
            {
                row.Qty = Math.Abs(row.ServerQty.Value);
                row.ExpectedVersion = row.ServerVersion;
                row.ClearConflict();
            }
        }

        public Task SubmitManualRowsAsync(CancellationToken ct = default)
        {
            var snapshot = ManualRows.ToArray();
            return SubmitManualRowsCoreAsync(snapshot, ct);
        }

        public Task RetryConflictRowsAsync(CancellationToken ct = default)
        {
            var snapshot = ManualRows.Where(x => x.HasConflict).ToArray();
            return SubmitManualRowsCoreAsync(snapshot, ct);
        }

        private async Task SubmitManualRowsCoreAsync(InventoryRow[] snapshot, CancellationToken ct)
        {
            if (_isSubmitting || _isReloading) return;

            if (snapshot.Length == 0)
            {
                MessageBox.Show("처리할 수기입력 행이 없습니다.", "안내", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var baseDt = (DateFrom ?? DateTime.Today).Date;
            var baseDate = ToBaseDateString(baseDt);

            NormalizeManualRows(snapshot);
            ClearManualConflicts(snapshot);

            var validationError = ValidateManualRows(snapshot);
            if (!string.IsNullOrWhiteSpace(validationError))
            {
                MessageBox.Show(validationError, "입력 오류", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            await SetSubmittingAsync(true).ConfigureAwait(false);
            await RunOnUiAsync(() => StatusText = "수기입력 저장 중..").ConfigureAwait(false);

            try
            {
                var successCount = 0;
                var duplicateCount = 0;
                var conflictCount = 0;
                var failedCount = 0;

                foreach (var row in snapshot)
                {
                    ct.ThrowIfCancellationRequested();

                    var deltaQty = ManualMode == ManualInputMode.AddStockAdjust
                        ? row.Qty
                        : -Math.Abs(row.Qty);

                    var command = new ManualAdjustCommandDto
                    {
                        BaseDate = baseDate,
                        WhCd = row.WarehouseCode,
                        ItemCode = row.ItemCode,
                        DeltaQty = deltaQty,
                        Worker = WorkerName,
                        ExpectedVersion = row.ExpectedVersion ?? row.Version,
                        Reason = ManualMode == ManualInputMode.AddStockAdjust ? "WPF_STOCK_DELTA_ADJUST" : "WPF_SALE_DEDUCT",
                        Note = string.IsNullOrWhiteSpace(row.Note) ? null : row.Note.Trim(),
                        ClientId = ClientId,
                        RequestId = string.IsNullOrWhiteSpace(row.RequestId)
                            ? Guid.NewGuid().ToString("N")
                            : row.RequestId
                    };

                    try
                    {
                        var result = await _central.ManualAdjustAsync(command, ct).ConfigureAwait(false);

                        if (result.Duplicated)
                        {
                            duplicateCount++;
                            ApplyManualAdjustSuccess(row, result);
                            continue;
                        }

                        successCount++;
                        ApplyManualAdjustSuccess(row, result);
                    }
                    catch (InventoryApiConflictException cex)
                    {
                        conflictCount++;
                        MarkConflict(row, cex, "버전 충돌");
                    }
                    catch (Exception ex)
                    {
                        failedCount++;
                        row.SetConflict(ex.Message, null, null);
                    }
                }

                var needReload = successCount > 0 || duplicateCount > 0;
                if (needReload)
                {
                    await ReloadBaseDateAsync(showErrorDialog: true, ct: ct).ConfigureAwait(false);
                }

                await RunOnUiAsync(() =>
                {
                    StatusText = $"수기입력 처리 완료 (성공 {successCount}, 중복 {duplicateCount}, 충돌 {conflictCount}, 실패 {failedCount})";

                    MessageBox.Show(
                        $"성공: {successCount}\n중복: {duplicateCount}\n충돌: {conflictCount}\n실패: {failedCount}",
                        "수기입력 결과",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                await RunOnUiAsync(() =>
                {
                    StatusText = "수기입력 취소됨";
                }).ConfigureAwait(false);
            }
            finally
            {
                await SetSubmittingAsync(false).ConfigureAwait(false);
            }
        }

        private void NormalizeManualRows(IEnumerable<InventoryRow> rows)
        {
            foreach (var row in rows)
            {
                row.ItemCode = (row.ItemCode ?? string.Empty).Trim();
                row.ItemName = (row.ItemName ?? string.Empty).Trim();
                row.WarehouseCode = (row.WarehouseCode ?? string.Empty).Trim();
                row.Note = (row.Note ?? string.Empty).Trim();
                row.RequestId = string.IsNullOrWhiteSpace(row.RequestId)
                    ? Guid.NewGuid().ToString("N")
                    : row.RequestId!.Trim();
            }
        }

        private static void ClearManualConflicts(IEnumerable<InventoryRow> rows)
        {
            foreach (var row in rows)
                row.ClearConflict();
        }

        private string? ValidateManualRows(IEnumerable<InventoryRow> rows)
        {
            var list = rows.ToList();
            if (list.Count == 0) return null;

            foreach (var row in list)
            {
                if (string.IsNullOrWhiteSpace(row.WarehouseCode))
                    return "창고코드는 필수입니다.";

                if (string.IsNullOrWhiteSpace(row.ItemCode))
                    return "품목코드는 필수입니다.";

                if (row.Qty < 0)
                    return "수량은 0 이상으로 입력해주세요.";
            }

            return null;
        }

        public async Task RunErpSyncAsync(CancellationToken ct = default)
        {
            if (_isReloading || _isSubmitting) return;

            await SetReloadingAsync(true).ConfigureAwait(false);
            await RunOnUiAsync(() => StatusText = "E-count 동기화는 아직 연결 전입니다.").ConfigureAwait(false);

            try
            {
                await Task.Delay(400, ct).ConfigureAwait(false);

                await RunOnUiAsync(() =>
                {
                    MessageBox.Show(
                        "현재 빌드에서는 E-count 동기화가 아직 연결되지 않았습니다.\n조회/수기입력 UI와 중앙DB 연동이 우선 구현 대상입니다.",
                        "안내",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }).ConfigureAwait(false);
            }
            finally
            {
                await SetReloadingAsync(false).ConfigureAwait(false);
            }
        }

        private static void ApplyManualAdjustSuccess(InventoryRow row, ManualAdjustResultDto result)
        {
            row.ClearConflict();
            row.SnapshotId = result.SnapshotId ?? row.SnapshotId;
            row.Version = result.Version ?? row.Version;
            row.ExpectedVersion = result.Version ?? row.ExpectedVersion;
        }

        private static void MarkConflict(InventoryRow row, InventoryApiConflictException ex, string fallbackMessage)
        {
            var current = ex.Current;

            row.SetConflict(fallbackMessage, current?.Qty, current?.Version);

            if (current != null)
            {
                row.Version = current.Version;
                row.ExpectedVersion = current.Version;
            }
        }

        private async Task<InventorySnapshotDto?> GetCurrentSnapshotAsync(string baseDate, string whCd, string itemCode, CancellationToken ct)
        {
            var rows = await _central.QueryAsync(
                baseDate,
                baseDate,
                whCd: string.IsNullOrWhiteSpace(whCd) ? null : whCd,
                itemCode: itemCode,
                ct: ct).ConfigureAwait(false);

            return rows.FirstOrDefault();
        }

        public void ApplyFilter()
        {
            if (RowsView == null) return;
            var itemFilter = SelectedItem ?? "전체품목";

            RowsView.Filter = obj =>
            {
                if (obj is not InventoryRow r) return false;

                if (string.IsNullOrWhiteSpace(itemFilter) || itemFilter == "전체품목")
                    return true;

                return (r.ItemName?.Contains(itemFilter, StringComparison.OrdinalIgnoreCase) ?? false)
                       || (r.ItemCode?.Contains(itemFilter, StringComparison.OrdinalIgnoreCase) ?? false);
            };

            RowsView.Refresh();
        }

        private void AddItemOptionIfMissing(string? itemCodeOrName)
        {
            var name = (itemCodeOrName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(name)) return;
            if (name == "전체품목") return;
            if (ItemOptions.Contains(name)) return;
            ItemOptions.Add(name);
        }

        public int SelectedCount() => Rows.Count(r => r.IsSelected);

        public void DeleteSelectedRows()
        {
            var targets = Rows.Where(r => r.IsSelected).ToList();
            if (targets.Count == 0) return;

            foreach (var r in targets)
                Rows.Remove(r);

            ReindexRows();
            ApplyFilter();
            StatusText = $"선택된 {targets.Count}개 행을 정리했습니다.";
        }

        private void ReindexRows()
        {
            for (int i = 0; i < Rows.Count; i++)
                Rows[i].No = i + 1;
        }

        private Task RunOnUiAsync(Action action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));

            var app = WpfApplication.Current;
            var dispatcher = app?.Dispatcher ?? Dispatcher.CurrentDispatcher;

            if (dispatcher.CheckAccess())
            {
                action();
                return Task.CompletedTask;
            }

            return dispatcher.InvokeAsync(action).Task;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}