using PaperGreen.Wpf.ViewModels.Inventory;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;

namespace PaperGreen.Wpf.Views.Pages
{
    public partial class InventoryMainPage : Page
    {
        public event Action<InventoryTab>? TabChanged;
        private readonly InventoryMainViewModel _vm;
        private readonly InventoryManualInputPage _manualPage;
        private readonly Dictionary<(InventoryRow row, string prop), string> _oldValueMap = new();
        public InventoryMainPage(InventoryMainViewModel vm) : this(vm, InventoryTab.Table) { }

        public InventoryMainPage(InventoryMainViewModel vm, InventoryTab initialTab)
        {
            InitializeComponent();

            _vm = vm;
            DataContext = _vm;

            DateFromPicker.SelectedDate = _vm.DateFrom ?? DateTime.Today;
            DateToPicker.SelectedDate = _vm.DateTo ?? DateTime.Today;
            AllDatesCheckBox.IsChecked = _vm.IsAllDates;

            ItemComboBox.ItemsSource = _vm.ItemOptions;
            ItemComboBox.SelectedItem = _vm.SelectedItem;

            _manualPage = new InventoryManualInputPage(_vm);
            ManualInputFrame.Navigate(_manualPage);

            ApplyTab(initialTab);
        }

        public string SelectedTab
        {
            get => (string)GetValue(SelectedTabProperty);
            set => SetValue(SelectedTabProperty, value);
        }

        public static readonly DependencyProperty SelectedTabProperty =
            DependencyProperty.Register(nameof(SelectedTab), typeof(string), typeof(InventoryMainPage),
                new PropertyMetadata("table"));

        private void OnClickTabTable(object sender, RoutedEventArgs e) => ApplyTab(InventoryTab.Table);
        private void OnClickTabManual(object sender, RoutedEventArgs e) => ApplyTab(InventoryTab.Manual);

        private void ApplyTab(InventoryTab tab)
        {
            SelectedTab = tab == InventoryTab.Table ? "table" : "manual";

            if (tab == InventoryTab.Table)
            {
                InventoryTablePanel.Visibility = Visibility.Visible;
                ManualInputFrame.Visibility = Visibility.Collapsed;
            }
            else
            {
                InventoryTablePanel.Visibility = Visibility.Collapsed;
                ManualInputFrame.Visibility = Visibility.Visible;
            }

            TabChanged?.Invoke(tab);
        }

        private void OnAllDatesChanged(object sender, RoutedEventArgs e)
        {
            _vm.IsAllDates = AllDatesCheckBox.IsChecked == true;
            UpdateDatePickerVisualState();
        }

        private void OnDateFromChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DateFromPicker.SelectedDate is DateTime dt)
                _vm.DateFrom = dt;
        }

        private void OnDateToChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DateToPicker.SelectedDate is DateTime dt)
                _vm.DateTo = dt;
        }

        private void UpdateDatePickerVisualState()
        {
            bool all = _vm.IsAllDates;

            DateFromPicker.IsEnabled = !all;
            DateToPicker.IsEnabled = !all;

            DateFromPicker.Opacity = all ? 0.55 : 1.0;
            DateToPicker.Opacity = all ? 0.55 : 1.0;
        }

        private void OnClickPresetToday(object sender, RoutedEventArgs e)
        {
            _vm.IsAllDates = false;
            AllDatesCheckBox.IsChecked = false;

            var d = DateTime.Today;
            _vm.DateFrom = d;
            _vm.DateTo = d;
            DateFromPicker.SelectedDate = d;
            DateToPicker.SelectedDate = d;

            UpdateDatePickerVisualState();
        }

        private void OnClickPreset7(object sender, RoutedEventArgs e)
        {
            _vm.IsAllDates = false;
            AllDatesCheckBox.IsChecked = false;

            var to = DateTime.Today;
            var from = to.AddDays(-6);
            _vm.DateFrom = from;
            _vm.DateTo = to;
            DateFromPicker.SelectedDate = from;
            DateToPicker.SelectedDate = to;

            UpdateDatePickerVisualState();
        }

        private void OnClickPreset30(object sender, RoutedEventArgs e)
        {
            _vm.IsAllDates = false;
            AllDatesCheckBox.IsChecked = false;

            var to = DateTime.Today;
            var from = to.AddDays(-29);
            _vm.DateFrom = from;
            _vm.DateTo = to;
            DateFromPicker.SelectedDate = from;
            DateToPicker.SelectedDate = to;

            UpdateDatePickerVisualState();
        }

        private void OnClickPresetThisMonth(object sender, RoutedEventArgs e)
        {
            _vm.IsAllDates = false;
            AllDatesCheckBox.IsChecked = false;

            var now = DateTime.Today;
            var from = new DateTime(now.Year, now.Month, 1);
            var to = now;
            _vm.DateFrom = from;
            _vm.DateTo = to;
            DateFromPicker.SelectedDate = from;
            DateToPicker.SelectedDate = to;

            UpdateDatePickerVisualState();
        }

        private void OnItemChanged(object sender, SelectionChangedEventArgs e)
        {
            _vm.SelectedItem = ItemComboBox.SelectedItem?.ToString() ?? "전체품목";
        }

        private void OnClickRefresh(object sender, RoutedEventArgs e)
        {
            _vm.ApplyFilter();
        }

        private void OnClickDeleteSelected(object sender, RoutedEventArgs e)
        {
            int cnt = _vm.SelectedCount();
            if (cnt <= 0)
            {
                MessageBox.Show("정리할 항목이 없습니다. (체크박스로 선택 후 다시 시도)", "안내",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show($"선택된 {cnt}건을 삭제할까요?", "확인",
                MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            _vm.DeleteSelectedRows();
        }

        private void OnClickSync(object sender, RoutedEventArgs e)
        {
            var plan = _vm.BuildStubSyncPlan();

            if (plan.Conflicts.Count == 0)
            {
                _vm.ApplyStubSyncPlan(plan, new Dictionary<string, ConflictChoice>());
                return;
            }

            var win = new PaperGreen.Wpf.Views.Dialogs.InventoryMergeConflictWindow(plan.Conflicts)
            {
                Owner = Window.GetWindow(this)
            };

            win.ShowDialog();

            if (win.IsApplied)
            {
                _vm.ApplyStubSyncPlan(plan, win.Result);
            }
        }

        private void OnContextEdit(object sender, RoutedEventArgs e)
        {
            InventoryGrid?.BeginEdit();
        }

        
        private void InventoryGrid_BeginningEdit(object sender, DataGridBeginningEditEventArgs e)
        {
            if (e.Row?.Item is not InventoryRow row) return;

            var prop = GetBoundPropertyPath(e.Column);
            if (string.IsNullOrWhiteSpace(prop)) return;

            var oldVal = GetPropertyString(row, prop);
            _oldValueMap[(row, prop)] = oldVal;
        }

        private void InventoryGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.Row?.Item is not InventoryRow row) return;

            var prop = GetBoundPropertyPath(e.Column);
            if (string.IsNullOrWhiteSpace(prop)) return;

            Dispatcher.BeginInvoke(new Action(() =>
            {
                var newVal = GetPropertyString(row, prop);

                _oldValueMap.TryGetValue((row, prop), out var oldVal);
                oldVal ??= "";

                var fieldName = e.Column.Header?.ToString() ?? prop;

                if (!string.Equals(oldVal, newVal, StringComparison.Ordinal))
                {
                    if (!row.IsManual && !row.IsEdited)
                        row.IsEdited = true;

                    _vm.AddEditLog(row, fieldName, oldVal, newVal);
                }

                _oldValueMap.Remove((row, prop));
            }), DispatcherPriority.Background);
        }

        private static string GetBoundPropertyPath(DataGridColumn col)
        {
            if (col is DataGridBoundColumn bc && bc.Binding is Binding b && b.Path != null)
                return b.Path.Path;

            return "";
        }

        private static string GetPropertyString(object target, string propName)
        {
            var pi = target.GetType().GetProperty(propName, BindingFlags.Public | BindingFlags.Instance);
            if (pi == null) return "";

            var val = pi.GetValue(target);
            if (val == null) return "";

            if (val is decimal d) return d.ToString("0.##");
            return val.ToString() ?? "";
        }
    }

    public enum InventoryTab
    {
        Table,
        Manual
    }
}