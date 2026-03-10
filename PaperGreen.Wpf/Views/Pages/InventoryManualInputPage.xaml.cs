#nullable enable
using PaperGreen.Wpf.ViewModels.Inventory;
using System;
using System.Threading;
using System.Windows;
using System.Windows.Controls;

namespace PaperGreen.Wpf.Views.Pages
{
    public partial class InventoryManualInputPage : Page
    {
        private readonly InventoryMainViewModel _vm;
        private CancellationTokenSource? _submitCts;

        public InventoryManualInputPage(InventoryMainViewModel vm)
        {
            InitializeComponent();
            _vm = vm ?? throw new ArgumentNullException(nameof(vm));
            DataContext = _vm;

            Loaded += OnLoaded;
        }

        public InventoryManualInputPage()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            _vm = null!;
        }

        private InventoryMainViewModel Vm
        {
            get
            {
                if (DataContext is InventoryMainViewModel vm)
                    return vm;

                if (_vm != null)
                    return _vm;

                throw new InvalidOperationException("InventoryMainViewModel이 설정되지 않았습니다.");
            }
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (DataContext == null && _vm != null)
                DataContext = _vm;

            SyncModeButtons();
        }

        private void SyncModeButtons()
        {
            var vm = Vm;

            if (vm.ManualMode == ManualInputMode.SaleDeduct)
            {
                if (ModeSaleDeduct != null) ModeSaleDeduct.IsChecked = true;
                if (ModeSetStock != null) ModeSetStock.IsChecked = false;
            }
            else
            {
                if (ModeSaleDeduct != null) ModeSaleDeduct.IsChecked = false;
                if (ModeSetStock != null) ModeSetStock.IsChecked = true;
            }
        }

        private void OnCheckedModeSaleDeduct(object sender, RoutedEventArgs e)
        {
            if (DataContext is InventoryMainViewModel vm)
                vm.ManualMode = ManualInputMode.SaleDeduct;
        }

        private void OnCheckedModeSetStock(object sender, RoutedEventArgs e)
        {
            if (DataContext is InventoryMainViewModel vm)
                vm.ManualMode = ManualInputMode.AddStockAdjust;
        }

        private void OnClickAddRow(object sender, RoutedEventArgs e)
        {
            Vm.AddEmptyManualRow();
        }

        private void OnClickRemoveSelected(object sender, RoutedEventArgs e)
        {
            Vm.RemoveSelectedManualRows();
        }

        private async void OnClickSubmit(object sender, RoutedEventArgs e)
        {
            if (Vm.IsBusy) return;

            _submitCts?.Cancel();
            _submitCts = new CancellationTokenSource();

            try
            {
                await Vm.SubmitManualRowsAsync(_submitCts.Token);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void OnClickClear(object sender, RoutedEventArgs e)
        {
            if (Vm.ManualRows.Count == 0)
                return;

            var result = MessageBox.Show(
                "수기입력 행 전체를 초기화할까요?",
                "초기화",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            Vm.ClearManualRows();
        }

        private async void OnClickRetryConflictRows(object sender, RoutedEventArgs e)
        {
            var count = Vm.CountManualConflictRows();
            if (count <= 0)
            {
                MessageBox.Show("재시도할 충돌 행이 없습니다.", "안내", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            _submitCts?.Cancel();
            _submitCts = new CancellationTokenSource();

            try
            {
                await Vm.RetryConflictRowsAsync(_submitCts.Token);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void OnClickApplyServerQty(object sender, RoutedEventArgs e)
        {
            var count = Vm.CountManualConflictRows();
            if (count <= 0)
            {
                MessageBox.Show("서버수량을 복사할 충돌 행이 없습니다.", "안내", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            Vm.ApplyServerQtyToConflictRows();

            MessageBox.Show(
                "충돌 행의 서버 최신 수량을 현재 입력수량으로 복사했습니다.\n\n이후 '충돌행 재시도' 또는 '반영(중앙DB)'를 눌러 다시 저장해주세요.",
                "서버수량 복사",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void OnClickClearConflictState(object sender, RoutedEventArgs e)
        {
            var count = Vm.CountManualConflictRows();
            if (count <= 0)
            {
                MessageBox.Show("해제할 충돌 표시가 없습니다.", "안내", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            Vm.ClearConflictRows();
        }
    }
}