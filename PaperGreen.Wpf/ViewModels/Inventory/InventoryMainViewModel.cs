#nullable enable
using PaperGreen.Domain.Inventory;
using PaperGreen.Infrastructure.ECount;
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

namespace PaperGreen.Wpf.ViewModels.Inventory
{
    public class InventoryMainViewModel : INotifyPropertyChanged
    {
        private bool _isApplyingSync;
        private readonly IInventoryErpProvider _erpProvider;

        public ObservableCollection<InventoryRow> Rows { get; } = new();
        public ObservableCollection<InventoryRow> ManualRows { get; } = new();
        public ObservableCollection<string> ItemOptions { get; } = new();
        public ObservableCollection<InventoryEditLog> EditLogs { get; } = new();

        private bool _isInitializing;

        private bool _isAllDates = false;
        public bool IsAllDates
        {
            get => _isAllDates;
            set
            {
                if (_isAllDates == value) return;
                _isAllDates = value;
                OnPropertyChanged();

                if (_isInitializing || _isApplyingSync) return;
                ApplyFilter();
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

                if (_isInitializing || _isApplyingSync) return;
                if (!IsAllDates) ApplyFilter();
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

                if (_isInitializing || _isApplyingSync) return;
                if (!IsAllDates) ApplyFilter();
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

                if (_isInitializing || _isApplyingSync) return;
                ApplyFilter();
            }
        }

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set { if (_isBusy == value) return; _isBusy = value; OnPropertyChanged(); }
        }

        private string _statusText = "";
        public string StatusText
        {
            get => _statusText;
            set { if (_statusText == value) return; _statusText = value; OnPropertyChanged(); }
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

        public ICollectionView RowsView { get; private set; } = null!;

        public InventoryMainViewModel(IInventoryErpProvider erpProvider)
        {
            _erpProvider = erpProvider;

            _isInitializing = true;

            ItemOptions.Clear();
            ItemOptions.Add("전체품목");

            _selectedItem = "전체품목";
            _isAllDates = false;
            _dateFrom = DateTime.Today;
            _dateTo = DateTime.Today;

            RowsView = CollectionViewSource.GetDefaultView(Rows);

            _isInitializing = false;

            ApplyFilter();
        }

        public void ApplyFilter()
        {
            if (_isApplyingSync) return;
            if (RowsView == null) return;

            ApplyFilter_NoRefresh();
            RowsView.Refresh();
        }

        public void ApplyFilter_NoRefresh()
        {
            if (RowsView == null) return;

            var itemFilter = SelectedItem ?? "전체품목";

            RowsView.Filter = obj =>
            {
                if (obj is not InventoryRow r) return false;

                if (!IsAllDates)
                {
                    var (from, to) = GetDateRangeOrFallbackToday();

                    if (!TryParseRowDate(r.Date, out var rowDate))
                        return false;

                    if (rowDate < from || rowDate > to)
                        return false;
                }

                if (string.IsNullOrWhiteSpace(itemFilter) || itemFilter == "전체품목")
                    return true;

                return (r.ItemName?.Contains(itemFilter, StringComparison.OrdinalIgnoreCase) ?? false)
                       || (r.ItemCode?.Contains(itemFilter, StringComparison.OrdinalIgnoreCase) ?? false);
            };
        }

        private (DateTime from, DateTime to) GetDateRangeOrFallbackToday()
        {
            var from = (DateFrom ?? DateTime.Today).Date;
            var to = (DateTo ?? from).Date;

            if (from > to)
                (from, to) = (to, from);

            return (from, to);
        }

        private bool TryParseRowDate(string? yyyymmdd, out DateTime dt)
        {
            dt = default;
            if (string.IsNullOrWhiteSpace(yyyymmdd)) return false;

            if (DateTime.TryParseExact(yyyymmdd.Trim(), "yyyyMMdd", null, DateTimeStyles.None, out var exact))
            {
                dt = exact.Date;
                return true;
            }

            if (DateTime.TryParse(yyyymmdd.Trim(), out var parsed))
            {
                dt = parsed.Date;
                return true;
            }

            return false;
        }

        public async Task RunErpSyncAsync(CancellationToken ct = default)
        {
            if (IsBusy) return;

            IsBusy = true;
            StatusText = "E-Count 동기화 중..";

            try
            {
                var plan = await BuildErpSyncPlanAsync(ct).ConfigureAwait(false);

                var choiceByKey = new Dictionary<string, ConflictChoice>();
                foreach (var c in plan.Conflicts)
                    choiceByKey[c.Key] = c.DefaultChoice;

                await ApplyErpSyncPlanAsync(plan, choiceByKey, ct).ConfigureAwait(false);

                await RunOnUiAsync(() =>
                {
                    StatusText = $"동기화 완료 (ERP 반영: {plan.IncomingErpRows.Count} / 충돌: {plan.Conflicts.Count})";
                }).ConfigureAwait(false);
            }
            catch (ECountApiException ex)
            {
                var msg =
                    "E-Count 동기화에 실패했습니다.\n\n" +
                    $"Message: {ex.Message}\n" +
                    (string.IsNullOrWhiteSpace(ex.TraceId) ? "" : $"TraceId: {ex.TraceId}\n") +
                    "\n" +
                    (string.IsNullOrWhiteSpace(ex.RawJson) ? "" : $"Response:\n{ex.RawJson}");

                await RunOnUiAsync(() =>
                {
                    StatusText = "동기화 실패 (오류 발생)";
                    ShowSyncFailDialog(msg);
                }).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                await RunOnUiAsync(() =>
                {
                    StatusText = "동기화 실패 (오류 발생)";
                    ShowSyncFailDialog(ex.ToString());
                }).ConfigureAwait(false);
            }
            finally
            {
                await RunOnUiAsync(() => IsBusy = false).ConfigureAwait(false);
            }
        }

        private void ShowSyncFailDialog(string message)
        {
            MessageBox.Show(message, "동기화 실패", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        public async Task<ErpSyncPlan> BuildErpSyncPlanAsync(CancellationToken ct = default)
        {
            var plan = new ErpSyncPlan();

            var incoming = await FetchErpRowsByDateRangeAsync(ct).ConfigureAwait(false);

            foreach (var r in incoming)
            {
                r.IsManual = false;
                r.IsEdited = false;
                r.Date = NormalizeDate(r.Date);

                var key = MakeKey(r);
                plan.IncomingKeys.Add(key);
                plan.IncomingErpRows.Add(r);
            }

            var localSnapshot = await RunOnUiAsync(() =>
            {
                return Rows
                    .Where(x => x.IsManual || x.IsEdited)
                    .ToList();
            }).ConfigureAwait(false);

            var localByKey = localSnapshot
                .GroupBy(MakeKey)
                .ToDictionary(g => g.Key, g => g.First());

            foreach (var erpRow in plan.IncomingErpRows)
            {
                var key = MakeKey(erpRow);
                if (localByKey.TryGetValue(key, out var local))
                {
                    plan.Conflicts.Add(new SyncConflict
                    {
                        Key = key,
                        Erp = erpRow,
                        Local = local
                    });
                }
            }

            return plan;
        }

        public async Task ApplyErpSyncPlanAsync(
            ErpSyncPlan plan,
            Dictionary<string, ConflictChoice> choiceByKey,
            CancellationToken ct = default)
        {
            await RunOnUiAsync(() => ApplyErpSyncPlanCoreAsync(plan, choiceByKey, ct)).ConfigureAwait(false);
        }

        private async Task ApplyErpSyncPlanCoreAsync(
            ErpSyncPlan plan,
            Dictionary<string, ConflictChoice> choiceByKey,
            CancellationToken ct)
        {
            _isApplyingSync = true;

            try
            {
                StatusText = "동기화 적용 중..";

                if (RowsView == null)
                    RowsView = CollectionViewSource.GetDefaultView(Rows);

                var incomingKeys = plan.IncomingKeys is HashSet<string> hs
                    ? hs
                    : new HashSet<string>(plan.IncomingKeys);

                var conflictKeys = plan.Conflicts.Select(c => c.Key).ToHashSet();
                ApplyFilter_NoRefresh();

                for (int i = Rows.Count - 1; i >= 0; i--)
                {
                    ct.ThrowIfCancellationRequested();

                    var r = Rows[i];
                    if (!r.IsManual && !r.IsEdited)
                    {
                        var key = MakeKey(r);
                        if (incomingKeys.Contains(key))
                            Rows.RemoveAt(i);
                    }
                }

                foreach (var conflict in plan.Conflicts)
                {
                    ct.ThrowIfCancellationRequested();

                    if (!choiceByKey.TryGetValue(conflict.Key, out var ch))
                        ch = conflict.DefaultChoice;

                    if (ch == ConflictChoice.UseErp)
                    {
                        RemoveLocalByKey(conflict.Key);
                        Rows.Add(CloneAsErp(conflict.Erp));
                    }
                    else if (ch == ConflictChoice.KeepManual)
                    {
                        ForceLocalSource(conflict.Key, manual: true, edited: false);
                    }
                    else
                    {
                        ForceLocalSource(conflict.Key, manual: false, edited: true);
                    }
                }

                foreach (var erp in plan.IncomingErpRows)
                {
                    ct.ThrowIfCancellationRequested();

                    var key = MakeKey(erp);
                    if (conflictKeys.Contains(key)) continue;

                    AddItemOptionIfMissing(erp.ItemName);
                    Rows.Add(CloneAsErp(erp));
                }

                ReNumberRows();
                await Task.CompletedTask;
            }
            finally
            {
                _isApplyingSync = false;

                ApplyFilter_NoRefresh();
                RowsView?.Refresh();
            }
        }

        private static Task RunOnUiAsync(Action action)
        {
            var dispatcher = System.Windows.Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;

            if (dispatcher.CheckAccess())
            {
                action();
                return Task.CompletedTask;
            }

            return dispatcher.InvokeAsync(action).Task;
        }

        private static Task<T> RunOnUiAsync<T>(Func<T> func)
        {
            var dispatcher = System.Windows.Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;

            if (dispatcher.CheckAccess())
                return Task.FromResult(func());

            return dispatcher.InvokeAsync(func).Task;
        }

        private static Task RunOnUiAsync(Func<Task> action)
        {
            var dispatcher = System.Windows.Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;

            if (dispatcher.CheckAccess())
                return action();

            return dispatcher.InvokeAsync(action).Task.Unwrap();
        }

        private async Task<List<InventoryRow>> FetchErpRowsByDateRangeAsync(CancellationToken ct)
        {
            const int ALL_DAYS = 14;
            const int MAX_RANGE_DAYS = 31;

            var days = new List<DateOnly>();

            if (IsAllDates)
            {
                var start = DateTime.Today.AddDays(-(ALL_DAYS - 1));
                for (int i = 0; i < ALL_DAYS; i++)
                {
                    var d = start.AddDays(i);
                    days.Add(DateOnly.FromDateTime(d));
                }
            }
            else
            {
                var (from, to) = GetDateRangeOrFallbackToday();

                var total = (to - from).Days + 1;
                if (total > MAX_RANGE_DAYS)
                    from = to.AddDays(-(MAX_RANGE_DAYS - 1));

                for (var day = from; day <= to; day = day.AddDays(1))
                    days.Add(DateOnly.FromDateTime(day));
            }

            await UpdateProgressAsync("ERP 데이터 요청 중", 0, days.Count).ConfigureAwait(false);

            var result = new List<InventoryRow>();
            int done = 0;

            foreach (var baseDate in days)
            {
                ct.ThrowIfCancellationRequested();

                var snapshot = await _erpProvider.GetInventorySnapshotAsync(
                    baseDate: baseDate,
                    locationCodes: null,
                    productCodes: null,
                    cancellationToken: ct).ConfigureAwait(false);

                var byProd = snapshot
                    .GroupBy(x => new { x.Key.ProductCode, x.ProductName })
                    .Select(g => new InventoryRow
                    {
                        IsManual = false,
                        IsEdited = false,
                        Date = baseDate.ToString("yyyyMMdd", CultureInfo.InvariantCulture),
                        ItemCode = g.Key.ProductCode,
                        ItemName = g.Key.ProductName ?? "",
                        Qty = g.Sum(x => x.Quantity),
                        Note = ""
                    });

                foreach (var r in byProd)
                {
                    await RunOnUiAsync(() => AddItemOptionIfMissing(r.ItemName)).ConfigureAwait(false);
                    result.Add(r);
                }

                done++;
                await UpdateProgressAsync("ERP 데이터 요청 중", done, days.Count).ConfigureAwait(false);
            }

            return result;
        }

        public void AddManualRowsToTableAndClear()
        {
            var snapshot = new InventoryRow[ManualRows.Count];
            ManualRows.CopyTo(snapshot, 0);

            ManualRows.Clear();

            foreach (var r in snapshot)
            {
                AddItemOptionIfMissing(r.ItemName);

                Rows.Add(new InventoryRow
                {
                    IsManual = true,
                    Date = NormalizeDate(r.Date),
                    ItemName = r.ItemName ?? "",
                    ItemCode = r.ItemCode ?? "",
                    Qty = r.Qty,
                    Note = r.Note ?? "",
                    IsSelected = false
                });
            }

            ReNumberRows();
            ApplyFilter();
        }

        private void AddItemOptionIfMissing(string? itemName)
        {
            var name = (itemName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(name)) return;

            if (ItemOptions.Count == 0 || !string.Equals(ItemOptions[0], "전체품목", StringComparison.Ordinal))
            {
                for (int i = ItemOptions.Count - 1; i >= 0; i--)
                {
                    if (string.Equals(ItemOptions[i], "전체품목", StringComparison.Ordinal))
                        ItemOptions.RemoveAt(i);
                }
                ItemOptions.Insert(0, "전체품목");
            }

            foreach (var existing in ItemOptions)
            {
                if (string.Equals(existing?.Trim(), name, StringComparison.OrdinalIgnoreCase))
                    return;
            }

            ItemOptions.Add(name);
        }

        public void AddEmptyManualRow()
        {
            var baseDate = IsAllDates ? DateTime.Today : (DateFrom ?? DateTime.Today);

            ManualRows.Add(new InventoryRow
            {
                IsManual = true,
                Date = baseDate.ToString("yyyyMMdd", CultureInfo.InvariantCulture),
                ItemName = "",
                ItemCode = "",
                Qty = 0,
                Note = ""
            });
        }

        public void DeleteSelectedRows()
        {
            for (int i = Rows.Count - 1; i >= 0; i--)
            {
                if (Rows[i].IsSelected)
                    Rows.RemoveAt(i);
            }

            ReNumberRows();
            ApplyFilter();
        }

        public int SelectedCount()
        {
            int c = 0;
            foreach (var r in Rows)
                if (r.IsSelected) c++;
            return c;
        }

        private void ReNumberRows()
        {
            for (int i = 0; i < Rows.Count; i++)
                Rows[i].No = i + 1;
        }

        private string NormalizeDate(string? input)
        {
            var fallback = IsAllDates ? DateTime.Today : (DateFrom ?? DateTime.Today);

            if (string.IsNullOrWhiteSpace(input))
                return fallback.ToString("yyyyMMdd");

            if (DateTime.TryParseExact(input, "yyyyMMdd", null, DateTimeStyles.None, out var exact))
                return exact.ToString("yyyyMMdd");

            if (DateTime.TryParse(input, out var parsed))
                return parsed.ToString("yyyyMMdd");

            return fallback.ToString("yyyyMMdd");
        }

        public void AddEditLog(InventoryRow row, string field, string oldValue, string newValue)
        {
            if (string.Equals(oldValue, newValue, StringComparison.Ordinal))
                return;

            EditLogs.Insert(0, new InventoryEditLog
            {
                EditedAt = DateTime.Now,
                RowNo = row.No,
                ItemName = row.ItemName ?? "",
                ItemCode = row.ItemCode ?? "",
                Field = field,
                OldValue = oldValue ?? "",
                NewValue = newValue ?? "",
                WasManualRow = row.IsManual
            });

            const int MAX = 500;
            while (EditLogs.Count > MAX)
                EditLogs.RemoveAt(EditLogs.Count - 1);
        }

        private InventoryRow CloneAsErp(InventoryRow r)
        {
            return new InventoryRow
            {
                IsManual = false,
                IsEdited = false,
                Date = NormalizeDate(r.Date),
                ItemName = r.ItemName ?? "",
                ItemCode = r.ItemCode ?? "",
                Qty = r.Qty,
                Note = r.Note ?? "",
                IsSelected = false
            };
        }

        private void RemoveLocalByKey(string key)
        {
            for (int i = Rows.Count - 1; i >= 0; i--)
            {
                var r = Rows[i];
                if ((r.IsManual || r.IsEdited) && MakeKey(r) == key)
                {
                    Rows.RemoveAt(i);
                    return;
                }
            }
        }

        private void ForceLocalSource(string key, bool manual, bool edited)
        {
            foreach (var r in Rows)
            {
                if ((r.IsManual || r.IsEdited) && MakeKey(r) == key)
                {
                    r.IsManual = manual;
                    r.IsEdited = edited;
                    return;
                }
            }
        }

        private string MakeKey(InventoryRow r)
        {
            var date = NormalizeDate(r.Date);
            var code = (r.ItemCode ?? "").Trim();
            var name = (r.ItemName ?? "").Trim();

            var itemKey = !string.IsNullOrWhiteSpace(code) ? code : name;
            return $"{date}|{itemKey}";
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        private int _progressCurrent;
        public int ProgressCurrent
        {
            get => _progressCurrent;
            set
            {
                if (_progressCurrent == value) return;
                _progressCurrent = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ProgressText));
                OnPropertyChanged(nameof(ProgressPercent));
            }
        }

        private int _progressTotal;
        public int ProgressTotal
        {
            get => _progressTotal;
            set
            {
                if (_progressTotal == value) return;
                _progressTotal = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ProgressText));
                OnPropertyChanged(nameof(ProgressPercent));
            }
        }

        private string _progressPhase = "";
        public string ProgressPhase
        {
            get => _progressPhase;
            set
            {
                if (_progressPhase == value) return;
                _progressPhase = value;
                OnPropertyChanged();
            }
        }

        public string ProgressText =>
            (ProgressTotal <= 0) ? "" : $"{ProgressCurrent:N0} / {ProgressTotal:N0}";

        public int ProgressPercent =>
            (ProgressTotal <= 0) ? 0
            : (int)Math.Round((double)ProgressCurrent * 100.0 / ProgressTotal);

        private Task UpdateProgressAsync(string phase, int current, int total)
        {
            return RunOnUiAsync(() =>
            {
                ProgressPhase = phase;
                ProgressTotal = total;
                ProgressCurrent = current;
            });
        }
    }
}