#nullable enable
using PaperGreen.Wpf.ViewModels.Inventory;
using System;
using System.Windows;
using System.Windows.Controls;

namespace PaperGreen.Wpf.Views.Pages
{
    public partial class InventoryMainPage : Page
    {
        private readonly InventoryMainViewModel _vm;
        private bool _initialLoadRequested;

        public InventoryMainPage(InventoryMainViewModel vm)
        {
            InitializeComponent();
            _vm = vm ?? throw new ArgumentNullException(nameof(vm));
            DataContext = _vm;
            Loaded += OnLoaded;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_initialLoadRequested)
                return;

            _initialLoadRequested = true;

            try
            {
                await _vm.ReloadBaseDateAsync(showErrorDialog: false);
            }
            catch
            {
            }
        }

        private async void OnClickSearch(object sender, RoutedEventArgs e)
        {
            await _vm.ReloadBaseDateAsync(showErrorDialog: true);
        }

        private void OnClickDeleteSelected(object sender, RoutedEventArgs e)
        {
            var cnt = _vm.SelectedCount();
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

            if (ok != MessageBoxResult.Yes)
                return;

            _vm.DeleteSelectedRows();
        }

        private async void OnClickSync(object sender, RoutedEventArgs e)
        {
            if (_vm.IsBusy)
                return;

            try
            {
                await _vm.RunErpSyncAsync();
            }
            catch
            {
            }
        }

        private void OnContextEdit(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "재고표 탭은 현재 조회 전용입니다.\n\n실제 수정은 수기입력 탭에서 진행해주세요.",
                "조회 전용",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }
}