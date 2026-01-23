using PaperGreen.Wpf.ViewModels.Inventory;
using System.Windows;
using System.Windows.Controls;

namespace PaperGreen.Wpf.Views.Pages
{
    public partial class InventoryManualInputPage : Page
    {
        private readonly InventoryMainViewModel _vm;

        public InventoryManualInputPage(InventoryMainViewModel vm)
        {
            InitializeComponent();
            _vm = vm;
            DataContext = _vm;
        }

        private void OnClickAddRow(object sender, RoutedEventArgs e)
        {
            _vm.AddEmptyManualRow();
        }

        private void OnClickRemoveSelected(object sender, RoutedEventArgs e)
        {
            for (int i = _vm.ManualRows.Count - 1; i >= 0; i--)
            {
                if (_vm.ManualRows[i].IsSelected)
                    _vm.ManualRows.RemoveAt(i);
            }
        }

        private void OnClickSaveToTable(object sender, RoutedEventArgs e)
        {
            ManualGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            ManualGrid.CommitEdit(DataGridEditingUnit.Row, true);

            if (_vm.ManualRows.Count == 0)
            {
                MessageBox.Show("반영할 수기입력 데이터가 없습니다.", "안내",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            _vm.AddManualRowsToTableAndClear();

            MessageBox.Show("수기입력 데이터가 재고표에 반영되었습니다.", "완료",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OnClickClear(object sender, RoutedEventArgs e)
        {
            _vm.ManualRows.Clear();
        }
    }
}