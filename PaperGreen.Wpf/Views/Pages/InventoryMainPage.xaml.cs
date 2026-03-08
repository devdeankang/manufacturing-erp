#nullable enable
using PaperGreen.Wpf.ViewModels.Inventory;
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;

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

        private CancellationTokenSource? _syncCts;
        private bool _initialLoadRequested;

        public InventoryMainPage()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            ApplyTabUi("table");

            if (_initialLoadRequested)
                return;

            _initialLoadRequested = true;

            try
            {
                await Vm.ReloadBaseDateAsync(showErrorDialog: false);
            }
            catch
            {
            }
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

        private async void OnClickSearch(object sender, RoutedEventArgs e)
        {
            await Vm.ReloadBaseDateAsync(showErrorDialog: true);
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

        private void OnContextEdit(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "재고표 탭은 현재 조회 전용입니다.\n\n실제 수정은 수기입력 탭에서 진행해주세요.",
                "조회 전용",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}