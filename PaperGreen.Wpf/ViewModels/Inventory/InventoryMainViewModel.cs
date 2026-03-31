#nullable enable
using PaperGreen.Application.Inventory;
using PaperGreen.Infrastructure.InventoryApi;
using PaperGreen.Wpf.Services;
using System;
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
    public class InventoryMainViewModel : INotifyPropertyChanged
    {
        private bool _isInitializing;
        private bool _isReloading;

        private readonly IInventoryCentralRepository _central;
        private readonly InventoryWorkflowContext _context;

        public ObservableCollection<InventoryRow> Rows { get; } = new();
        public ObservableCollection<string> ItemOptions { get; } = new();
        public ObservableCollection<InventoryWarehouseOption> WarehouseOptions { get; } = new();
        public ObservableCollection<InventoryEditLog> EditLogs { get; } = new();

        public ICollectionView RowsView { get; private set; } = null!;

        private bool _isAllDates;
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

        public DateTime? DateFrom
        {
            get => _context.DateFrom;
            set
            {
                if (_context.DateFrom?.Date == value?.Date) return;

                _context.DateFrom = value?.Date;
                _context.BaseDate = value?.Date;
                OnPropertyChanged();
            }
        }

        public DateTime? DateTo
        {
            get => _context.DateTo;
            set
            {
                if (_context.DateTo?.Date == value?.Date) return;

                _context.DateTo = value?.Date;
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

        public bool IsBusy => _isReloading || _context.IsBusy;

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

        public string ClientId
        {
            get => _context.ClientId;
            private set
            {
                if (_context.ClientId == value) return;
                _context.ClientId = value;
                OnPropertyChanged();
            }
        }

        public string WorkerName
        {
            get => _context.WorkerName;
            set
            {
                if (_context.WorkerName == value) return;
                _context.WorkerName = value;
                OnPropertyChanged();
            }
        }

        public InventoryMainViewModel(
            IInventoryCentralRepository central,
            InventoryWorkflowContext context)
        {
            _central = central ?? throw new ArgumentNullException(nameof(central));
            _context = context ?? throw new ArgumentNullException(nameof(context));

            _context.PropertyChanged += OnWorkflowContextPropertyChanged;

            if (string.IsNullOrWhiteSpace(_context.ClientId))
                _context.ClientId = (Environment.GetEnvironmentVariable("PG_CLIENT_ID") ?? "").Trim();

            if (string.IsNullOrWhiteSpace(_context.ClientId))
                _context.ClientId = Environment.MachineName;

            if (string.IsNullOrWhiteSpace(_context.WorkerName))
                _context.WorkerName = (Environment.GetEnvironmentVariable("PG_WORKER") ?? "").Trim();

            if (string.IsNullOrWhiteSpace(_context.WorkerName))
                _context.WorkerName = Environment.UserName;

            _isInitializing = true;

            ItemOptions.Clear();
            ItemOptions.Add("전체품목");
            _selectedItem = "전체품목";

            LoadWarehouseOptions();

            _isAllDates = false;

            _context.DateFrom ??= DateTime.Today;
            _context.DateTo ??= DateTime.Today;
            _context.BaseDate ??= _context.DateFrom ?? DateTime.Today;

            RowsView = CollectionViewSource.GetDefaultView(Rows);

            _isInitializing = false;

            ApplyFilter();
            StatusText = "초기화 완료";
        }

        private void OnWorkflowContextPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(InventoryWorkflowContext.DateFrom):
                    OnPropertyChanged(nameof(DateFrom));
                    break;
                case nameof(InventoryWorkflowContext.DateTo):
                    OnPropertyChanged(nameof(DateTo));
                    break;
                case nameof(InventoryWorkflowContext.StatusText):
                    OnPropertyChanged(nameof(StatusText));
                    break;
                case nameof(InventoryWorkflowContext.IsBusy):
                    OnPropertyChanged(nameof(IsBusy));
                    break;
                case nameof(InventoryWorkflowContext.WorkerName):
                    OnPropertyChanged(nameof(WorkerName));
                    break;
                case nameof(InventoryWorkflowContext.ClientId):
                    OnPropertyChanged(nameof(ClientId));
                    break;
            }
        }

        public void LoadWarehouseOptions()
        {
            InventoryWarehouseCatalogLoader.EnsureSeedFileExists();

            WarehouseOptions.Clear();

            foreach (var option in InventoryWarehouseCatalogLoader.Load())
                WarehouseOptions.Add(option);

            if (string.IsNullOrWhiteSpace(_context.SelectedWarehouseCode))
                _context.SelectedWarehouseCode = WarehouseOptions.FirstOrDefault()?.Code ?? "";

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
                _context.IsBusy = value;
                RefreshBusyState();
            }).ConfigureAwait(false);
        }

        public Task ReloadBaseDateAsync(CancellationToken ct = default)
        {
            return ReloadBaseDateAsync(showErrorDialog: true, ct: ct);
        }

        public async Task ReloadBaseDateAsync(bool showErrorDialog, CancellationToken ct = default)
        {
            if (_isReloading || _context.IsBusy) return;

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
                        AddItemOptionIfMissing(!string.IsNullOrWhiteSpace(mapped.ItemName) ? mapped.ItemName : mapped.ItemCode);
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
                ItemName = string.IsNullOrWhiteSpace(dto.ItemName) ? (dto.ItemCode ?? "") : dto.ItemName.Trim(),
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

        public async Task RunErpSyncAsync(CancellationToken ct = default)
        {
            if (_isReloading || _context.IsBusy) return;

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