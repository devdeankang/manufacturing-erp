#nullable enable
using Microsoft.Win32;
using PaperGreen.Wpf.ViewModels.Inventory;
using System;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace PaperGreen.Wpf.Views.Pages
{
    public partial class InventoryManualInputPage : Page
    {
        private readonly InventoryManualInputViewModel _vm;
        private CancellationTokenSource? _submitCts;

        public InventoryManualInputPage(InventoryManualInputViewModel vm)
        {
            InitializeComponent();
            _vm = vm ?? throw new ArgumentNullException(nameof(vm));
            DataContext = _vm;
        }

        public InventoryManualInputPage()
        {
            InitializeComponent();
            _vm = null!;
        }

        private InventoryManualInputViewModel Vm
        {
            get
            {
                if (DataContext is InventoryManualInputViewModel vm)
                    return vm;

                if (_vm != null)
                    return _vm;

                throw new InvalidOperationException("InventoryManualInputViewModel이 설정되지 않았습니다.");
            }
        }

        private void CommitPendingGridEdits()
        {
            Keyboard.ClearFocus();
            ManualGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            ManualGrid.CommitEdit(DataGridEditingUnit.Row, true);
        }

        private void OnClickAddOpeningStock(object sender, RoutedEventArgs e)
        {
            CommitPendingGridEdits();
            Vm.AddRow(InventoryEntryType.OpeningStock);
        }

        private void OnClickAddManualSalesDeduct(object sender, RoutedEventArgs e)
        {
            CommitPendingGridEdits();
            Vm.AddRow(InventoryEntryType.ManualSalesDeduct);
        }

        private void OnClickAddStockAdjust(object sender, RoutedEventArgs e)
        {
            CommitPendingGridEdits();
            Vm.AddRow(InventoryEntryType.StockAdjust);
        }

        private void OnClickAddActualStock(object sender, RoutedEventArgs e)
        {
            CommitPendingGridEdits();
            Vm.AddRow(InventoryEntryType.ActualStock);
        }

        private async void OnClickImportOpeningStock(object sender, RoutedEventArgs e)
        {
            if (Vm.IsBusy)
                return;

            CommitPendingGridEdits();

            var dialog = new OpenFileDialog
            {
                Title = "기초재고 Import 파일 선택",
                Filter = "지원 파일 (*.xlsx;*.csv)|*.xlsx;*.csv|Excel 파일 (*.xlsx)|*.xlsx|CSV 파일 (*.csv)|*.csv",
                CheckFileExists = true,
                Multiselect = false
            };

            if (dialog.ShowDialog() != true)
                return;

            var existingOpeningRows = Vm.Rows.Count(x => x.EntryType == InventoryEntryType.OpeningStock);
            var replaceExistingOpeningRows = false;

            if (existingOpeningRows > 0)
            {
                var replaceResult = MessageBox.Show(
                    "현재 그리드에 기존 기초재고 입력 행이 있습니다.\n\n" +
                    "예: 기존 기초재고 입력 행을 지우고 파일 내용으로 교체\n" +
                    "아니오: 기존 행을 유지한 채 뒤에 추가\n" +
                    "취소: Import 중단",
                    "기초재고 Import 방식 선택",
                    MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Question);

                if (replaceResult == MessageBoxResult.Cancel)
                    return;

                replaceExistingOpeningRows = replaceResult == MessageBoxResult.Yes;
            }

            try
            {
                var result = await Vm.ImportOpeningStockFromFileAsync(
                    dialog.FileName,
                    replaceExistingOpeningRows,
                    CancellationToken.None);

                var issuePreview = result.Issues.Count == 0
                    ? ""
                    : "\n\n대표 이슈:\n" + string.Join(
                        "\n",
                        result.Issues
                            .Take(5)
                            .Select(x => $"- [{x.Severity}] Row={x.RowNumber}, Column={x.ColumnName}, {x.Message}"));

                MessageBox.Show(
                    "기초재고 Import가 완료되었습니다.\n" +
                    "아직 중앙DB에는 저장되지 않았습니다.\n" +
                    "그리드 내용을 검토한 뒤 '반영(중앙DB)' 버튼을 눌러주세요.\n\n" +
                    $"파일: {dialog.FileName}\n" +
                    $"성공 행: {result.SuccessRowCount}\n" +
                    $"실패 행: {result.FailedRowCount}\n" +
                    $"이슈 수: {result.Issues.Count}" +
                    issuePreview,
                    "기초재고 Import 완료",
                    MessageBoxButton.OK,
                    result.FailedRowCount > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "기초재고 Import 실패",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private void OnClickRemoveSelected(object sender, RoutedEventArgs e)
        {
            CommitPendingGridEdits();
            Vm.RemoveSelectedRows();
        }

        private async void OnClickSubmit(object sender, RoutedEventArgs e)
        {
            if (Vm.IsBusy)
                return;

            CommitPendingGridEdits();

            _submitCts?.Cancel();
            _submitCts = new CancellationTokenSource();

            try
            {
                await Vm.SubmitAsync(_submitCts.Token);

                MessageBox.Show(
                    "수기입력 저장이 완료되었습니다.\n재고표/재고계산은 자동 새로고침됩니다.",
                    "저장 완료",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "수기입력 저장 실패",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private void OnClickClear(object sender, RoutedEventArgs e)
        {
            if (Vm.Rows.Count == 0)
                return;

            var result = MessageBox.Show(
                "수기입력 행 전체를 초기화할까요?",
                "초기화",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            Vm.ClearRows();
        }

        private async void OnClickRetryConflictRows(object sender, RoutedEventArgs e)
        {
            var count = Vm.CountConflictRows();
            if (count <= 0)
            {
                MessageBox.Show("재시도할 충돌 행이 없습니다.", "안내", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            CommitPendingGridEdits();

            _submitCts?.Cancel();
            _submitCts = new CancellationTokenSource();

            try
            {
                await Vm.RetryConflictRowsAsync(_submitCts.Token);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "충돌행 재시도 실패",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private void OnClickApplyServerQty(object sender, RoutedEventArgs e)
        {
            var count = Vm.CountConflictRows();
            if (count <= 0)
            {
                MessageBox.Show("서버수량을 복사할 충돌 행이 없습니다.", "안내", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            CommitPendingGridEdits();
            Vm.ApplyServerQtyToConflictRows();

            MessageBox.Show(
                "충돌 행의 서버 최신 수량을 현재 입력수량으로 복사했습니다.\n\n이후 '충돌행 재시도' 또는 '반영(중앙DB)'를 눌러 다시 저장해주세요.",
                "서버수량 복사",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void OnClickClearConflictState(object sender, RoutedEventArgs e)
        {
            var count = Vm.CountConflictRows();
            if (count <= 0)
            {
                MessageBox.Show("해제할 충돌 표시가 없습니다.", "안내", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            CommitPendingGridEdits();
            Vm.ClearConflictRows();
        }
    }
}