#nullable enable
using PaperGreen.Wpf.ViewModels.Inventory;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace PaperGreen.Wpf.Views.Pages
{
    public partial class InventoryMainPage : Page, INotifyPropertyChanged
    {
        private InventoryMainViewModel Vm => (InventoryMainViewModel)DataContext;
        public event Action<string>? TabChanged;

        private string _selectedTab = "table";
        public string SelectedTab
        {
            get => _selectedTab;
            set
            {
                if (_selectedTab == value) return;
                _selectedTab = value;
                OnPropertyChanged();
            }
        }

        private (object? Row, string? Path, string? OldValue) _editCache;
        private CancellationTokenSource? _syncCts;

        public InventoryMainPage()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            ApplyTabUi("table");
        }

        private void OnClickTabTable(object sender, RoutedEventArgs e)
            => ApplyTabUi("table");

        private void OnClickTabManual(object sender, RoutedEventArgs e)
            => ApplyTabUi("manual");

        private void ApplyTabUi(string tab)
        {
            SelectedTab = tab;

            if (tab == "table")
            {
                InventoryTablePanel.Visibility = Visibility.Visible;
                ManualInputFrame.Visibility = Visibility.Collapsed;
                ManualInputFrame.Content = null;

                TabChanged?.Invoke(tab);
                return;
            }

            InventoryTablePanel.Visibility = Visibility.Collapsed;
            ManualInputFrame.Visibility = Visibility.Visible;

            EnsureManualPageLoaded();
            TabChanged?.Invoke(tab);
        }

        private void EnsureManualPageLoaded()
        {
            if (ManualInputFrame.Content != null) return;

            var t = Type.GetType("PaperGreen.Wpf.Views.Pages.InventoryManualInputPage, PaperGreen.Wpf");
            if (t == null)
            {
                ManualInputFrame.Content = new TextBlock
                {
                    Text = "수기입력 페이지를 찾을 수 없습니다. (InventoryManualInputPage)",
                    Margin = new Thickness(20),
                    Opacity = 0.7
                };
                return;
            }
            object? page = null;

            var ctorWithVm = t.GetConstructor(new[] { typeof(InventoryMainViewModel) });
            if (ctorWithVm != null)
            {
                page = ctorWithVm.Invoke(new object[] { Vm });
            }
            else
            {
                var ctorDefault = t.GetConstructor(Type.EmptyTypes);
                if (ctorDefault != null)
                    page = ctorDefault.Invoke(null);
            }

            ManualInputFrame.Content = page ?? new TextBlock
            {
                Text = "수기입력 페이지 생성에 실패했습니다.",
                Margin = new Thickness(20),
                Opacity = 0.7
            };
        }

        private void OnClickRefresh(object sender, RoutedEventArgs e)
        {
            Vm.ApplyFilter();
        }

        private void OnClickDeleteSelected(object sender, RoutedEventArgs e)
        {
            var cnt = Vm.SelectedCount();
            if (cnt <= 0)
            {
                MessageBox.Show("선택된 행이 없습니다.", "안내", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var ok = MessageBox.Show(
                $"선택된 {cnt}개 행을 정리(삭제)할까요?",
                "정리",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (ok != MessageBoxResult.Yes) return;

            Vm.DeleteSelectedRows();
        }

        private async void OnClickSync(object sender, RoutedEventArgs e)
        {
            if (Vm.IsBusy) return;

            try
            {
                InventoryGrid.CommitEdit(DataGridEditingUnit.Cell, true);
                InventoryGrid.CommitEdit(DataGridEditingUnit.Row, true);
                InventoryGrid.UnselectAllCells();
            }
            catch { /* ignore */ }

            _syncCts?.Cancel();
            _syncCts = new CancellationTokenSource();

            try
            {
                await Vm.RunErpSyncAsync(_syncCts.Token);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void InventoryGrid_BeginningEdit(object sender, DataGridBeginningEditEventArgs e)
        {
            var rowItem = e.Row.Item;
            var path = TryGetBindingPath(e.Column);
            var oldValue = TryReadValueAsString(rowItem, path);

            _editCache = (rowItem, path, oldValue);
        }

        private void InventoryGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            Dispatcher.InvokeAsync(() =>
            {
                var rowItem = e.Row.Item;
                var path = TryGetBindingPath(e.Column);

                var oldValue = (_editCache.Row == rowItem && _editCache.Path == path)
                    ? _editCache.OldValue
                    : TryReadValueAsString(rowItem, path);

                var newValue = TryReadValueAsString(rowItem, path);

                if (rowItem is PaperGreen.Wpf.ViewModels.Inventory.InventoryRow row)
                {
                    var field = path ?? e.Column.Header?.ToString() ?? "Unknown";
                    Vm.AddEditLog(row, field, oldValue ?? "", newValue ?? "");
                }

                _editCache = (null, null, null);
            });
        }

        private void OnContextEdit(object sender, RoutedEventArgs e)
        {
            if (InventoryGrid.CurrentCell.Item == null) return;

            InventoryGrid.Focus();
            InventoryGrid.BeginEdit();
        }

        private static string? TryGetBindingPath(DataGridColumn? col)
        {
            if (col is DataGridBoundColumn bc)
            {
                if (bc.Binding is Binding b)
                    return b.Path?.Path;
            }
            return null;
        }

        private static string TryReadValueAsString(object rowItem, string? path)
        {
            if (rowItem == null) return "";
            if (string.IsNullOrWhiteSpace(path)) return "";

            var prop = rowItem.GetType().GetProperty(path, BindingFlags.Public | BindingFlags.Instance);
            if (prop == null) return "";

            var v = prop.GetValue(rowItem);
            if (v == null) return "";

            if (v is double d) return d.ToString("N2");
            if (v is float f) return f.ToString("N2");

            return v.ToString() ?? "";
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}