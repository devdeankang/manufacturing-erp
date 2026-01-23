using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using System.Linq;

namespace PaperGreen.Wpf.ViewModels.Inventory
{
    public class InventoryMainViewModel : INotifyPropertyChanged
    {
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

                if (_isInitializing) return;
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

                if (_isInitializing) return;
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
                if (_isInitializing) return;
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

                if (_isInitializing) return;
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

        public InventoryMainViewModel()
        {
            _isInitializing = true;

            ItemOptions.Clear();
            ItemOptions.Add("전체품목");

            foreach (var item in InventoryStubService.GetItemList())
            {
                if (string.IsNullOrWhiteSpace(item)) continue;

                var trimmed = item.Trim();

                if (string.Equals(trimmed, "전체품목", StringComparison.OrdinalIgnoreCase)) continue;
                if (string.Equals(trimmed, "품목", StringComparison.OrdinalIgnoreCase)) continue;

                AddItemOptionIfMissing(trimmed);
            }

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

            RowsView.Refresh();
        }

        private (DateTime from, DateTime to) GetDateRangeOrFallbackToday()
        {
            var from = (DateFrom ?? DateTime.Today).Date;
            var to = (DateTo ?? from).Date;

            if (from > to)
            {
                (from, to) = (to, from);
            }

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

        public void LoadStubRowsReplace()
        {
            IsBusy = true;
            StatusText = "동기화 중.. (Stub)";

            Rows.Clear();

            const int STUB_ALL_DAYS = 14;

            if (IsAllDates)
            {
                var start = DateTime.Today.AddDays(-(STUB_ALL_DAYS - 1));
                for (int i = 0; i < STUB_ALL_DAYS; i++)
                {
                    var day = start.AddDays(i);
                    AppendStubRowsForDay(day, SelectedItem);
                }
            }
            else
            {
                var (from, to) = GetDateRangeOrFallbackToday();
                for (var day = from; day <= to; day = day.AddDays(1))
                {
                    AppendStubRowsForDay(day, SelectedItem);
                }
            }

            ReNumberRows();
            ApplyFilter();

            StatusText = $"동기화 완료 (Stub {Rows.Count}건)";
            IsBusy = false;
        }

        private void AppendStubRowsForDay(DateTime day, string? selectedItem)
        {
            var filter = string.IsNullOrWhiteSpace(selectedItem) ? "전체품목" : selectedItem;

            var stubRows = InventoryStubService.GetRows(day, filter);

            foreach (var r in stubRows)
            {
                AddItemOptionIfMissing(r.ItemName);

                r.IsManual = false;
                r.Date = NormalizeDate(r.Date);
                Rows.Add(r);
            }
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

        public void LoadStubRowsReplacePreserveManual()
        {
            IsBusy = true;
            StatusText = "동기화 중... (Stub)";

            var manualKeep = Rows
                .Where(r => r.IsManual)
                .Select(r => new InventoryRow
                {
                    IsManual = true,
                    Date = r.Date,
                    ItemName = r.ItemName,
                    ItemCode = r.ItemCode,
                    Qty = r.Qty,
                    Note = r.Note,
                    IsSelected = false
                })
                .ToList();

            Rows.Clear();

            var stubRows = InventoryStubService.GetRows(DateTime.Today, SelectedItem ?? "전체품목");
            foreach (var r in stubRows)
            {
                AddItemOptionIfMissing(r.ItemName);

                r.IsManual = false;
                r.Date = NormalizeDate(r.Date);
                Rows.Add(r);
            }

            foreach (var m in manualKeep)
            {
                AddItemOptionIfMissing(m.ItemName);

                m.Date = NormalizeDate(m.Date);
                Rows.Add(m);
            }

            ReNumberRows();
            ApplyFilter();

            StatusText = $"동기화 완료 (Stub {stubRows.Count}건 + 수기 {manualKeep.Count}건 유지)";
            IsBusy = false;
        }

        public ErpSyncPlan BuildStubSyncPlan()
        {
            var plan = new ErpSyncPlan();

            var incoming = new List<InventoryRow>();

            if (IsAllDates)
            {
                const int DAYS = 14;
                var start = System.DateTime.Today.AddDays(-(DAYS - 1));
                for (int i = 0; i < DAYS; i++)
                {
                    var day = start.AddDays(i);
                    incoming.AddRange(InventoryStubService.GetRows(day, SelectedItem ?? "전체품목"));
                }
            }
            else
            {
                var (from, to) = GetDateRangeOrFallbackToday();
                for (var day = from; day <= to; day = day.AddDays(1))
                    incoming.AddRange(InventoryStubService.GetRows(day, SelectedItem ?? "전체품목"));
            }

            foreach (var r in incoming)
            {
                r.IsManual = false;
                r.IsEdited = false;
                r.Date = NormalizeDate(r.Date);

                var key = MakeKey(r);
                plan.IncomingKeys.Add(key);
                plan.IncomingErpRows.Add(r);
            }

            var localByKey = Rows
                .Where(x => x.IsManual || x.IsEdited)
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

        public void ApplyStubSyncPlan(ErpSyncPlan plan, Dictionary<string, ConflictChoice> choiceByKey)
        {
            IsBusy = true;
            StatusText = "동기화 적용 중..";

            for (int i = Rows.Count - 1; i >= 0; i--)
            {
                var r = Rows[i];
                if (!r.IsManual && !r.IsEdited)
                {
                    var key = MakeKey(r);
                    if (plan.IncomingKeys.Contains(key))
                    {
                        Rows.RemoveAt(i);
                    }
                }
            }

            foreach (var conflict in plan.Conflicts)
            {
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

            var conflictKeys = plan.Conflicts.Select(c => c.Key).ToHashSet();
            foreach (var erp in plan.IncomingErpRows)
            {
                var key = MakeKey(erp);
                if (conflictKeys.Contains(key)) continue;

                AddItemOptionIfMissing(erp.ItemName);
                Rows.Add(CloneAsErp(erp));
            }

            ReNumberRows();
            ApplyFilter();

            StatusText = $"동기화 완료 (ERP 반영: {plan.IncomingErpRows.Count} / 충돌: {plan.Conflicts.Count})";
            IsBusy = false;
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
    }
}