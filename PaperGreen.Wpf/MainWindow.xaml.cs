#nullable enable
using PaperGreen.Wpf.ViewModels.Inventory;
using PaperGreen.Wpf.Views.Pages;
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PaperGreen.Wpf
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        private bool _navCollapsed;
        private bool _inventoryExpanded = true;

        private bool _isNavCollapsed;
        public bool IsNavCollapsed
        {
            get => _isNavCollapsed;
            set
            {
                if (_isNavCollapsed == value) return;
                _isNavCollapsed = value;
                OnPropertyChanged();
            }
        }

        private string? _selectedNavTag;
        public string? SelectedNavTag
        {
            get => _selectedNavTag;
            set
            {
                if (_selectedNavTag == value) return;
                _selectedNavTag = value;
                OnPropertyChanged();
            }
        }

        private string _currentBreadcrumbText = "";
        public string CurrentBreadcrumbText
        {
            get => _currentBreadcrumbText;
            set
            {
                if (_currentBreadcrumbText == value) return;
                _currentBreadcrumbText = value;
                OnPropertyChanged();
            }
        }

        private readonly InventoryMainViewModel _inventoryVm;
        private readonly InventoryManualInputViewModel _inventoryManualVm;
        private readonly InventoryCalculationViewModel _inventoryCalculationVm;

        public MainWindow(
            InventoryMainViewModel inventoryVm,
            InventoryManualInputViewModel inventoryManualVm,
            InventoryCalculationViewModel inventoryCalculationVm)
        {
            InitializeComponent();
            DataContext = this;

            _inventoryVm = inventoryVm ?? throw new ArgumentNullException(nameof(inventoryVm));
            _inventoryManualVm = inventoryManualVm ?? throw new ArgumentNullException(nameof(inventoryManualVm));
            _inventoryCalculationVm = inventoryCalculationVm ?? throw new ArgumentNullException(nameof(inventoryCalculationVm));

            _inventoryManualVm.SaveCompleted += OnManualSaveCompleted;

            NavigateAndSelect("inventory/table");

            ApplyNavCollapsedState();
            ApplyInventoryExpandedState();
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
             
        private async void OnManualSaveCompleted(object? sender, EventArgs e)
        {
            try
            {
                await _inventoryVm.ReloadBaseDateAsync(showErrorDialog: false);
                await _inventoryCalculationVm.LoadAsync(showErrorDialog: false);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.ToString(),
                    "자동 갱신 실패",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private void HamburgerButton_Click(object sender, RoutedEventArgs e)
        {
            _navCollapsed = !_navCollapsed;
            IsNavCollapsed = _navCollapsed;
            ApplyNavCollapsedState();
        }

        private void ApplyNavCollapsedState()
        {
            NavColumn.Width = _navCollapsed ? new GridLength(84) : new GridLength(280);

            var textVisibility = _navCollapsed ? Visibility.Collapsed : Visibility.Visible;

            NavTitle.Visibility = textVisibility;

            DashboardLabel.Visibility = textVisibility;
            InventoryLabel.Visibility = textVisibility;
            InventoryTableLabel.Visibility = textVisibility;
            InventoryManualLabel.Visibility = textVisibility;
            InventoryCalculationLabel.Visibility = textVisibility;
            SettingsLabel.Visibility = textVisibility;

            InventoryChevron.Visibility = _navCollapsed ? Visibility.Collapsed : Visibility.Visible;
            InventoryChildrenPanel.Visibility = _navCollapsed
                ? Visibility.Collapsed
                : (_inventoryExpanded ? Visibility.Visible : Visibility.Visible);
        }

        private void InventoryToggleButton_Click(object sender, RoutedEventArgs e)
        {
            if (_navCollapsed)
                return;

            _inventoryExpanded = !_inventoryExpanded;
            ApplyInventoryExpandedState();
        }

        private void ApplyInventoryExpandedState()
        {
            if (_navCollapsed)
            {
                InventoryChildrenPanel.Visibility = Visibility.Collapsed;
                InventoryChevron.Text = "▸";
                return;
            }

            InventoryChildrenPanel.Visibility = _inventoryExpanded ? Visibility.Visible : Visibility.Collapsed;
            InventoryChevron.Text = _inventoryExpanded ? "▾" : "▸";
        }

        private void Dashboard_Click(object sender, RoutedEventArgs e) => NavigateAndSelect("dashboard");
        private void InventoryTable_Click(object sender, RoutedEventArgs e) => NavigateAndSelect("inventory/table");
        private void InventoryManual_Click(object sender, RoutedEventArgs e) => NavigateAndSelect("inventory/manual");
        private void InventoryCalculation_Click(object sender, RoutedEventArgs e) => NavigateAndSelect("inventory/calculation");
        private void Settings_Click(object sender, RoutedEventArgs e) => NavigateAndSelect("settings");

        private void NavigateAndSelect(string tag)
        {
            SelectedNavTag = tag;

            _inventoryExpanded = true;
            ApplyInventoryExpandedState();

            switch (tag)
            {
                case "dashboard":
                    CurrentBreadcrumbText = "대시보드";
                    MainFrame.Navigate(CreatePlaceholderPage("대시보드(미구현)"));
                    break;

                case "inventory/table":
                    CurrentBreadcrumbText = "재고관리 > 재고표";
                    MainFrame.Navigate(new InventoryMainPage(_inventoryVm));
                    break;

                case "inventory/manual":
                    CurrentBreadcrumbText = "재고관리 > 수기입력";
                    MainFrame.Navigate(new InventoryManualInputPage(_inventoryManualVm));
                    break;

                case "inventory/calculation":
                    CurrentBreadcrumbText = "재고관리 > 재고계산";
                    MainFrame.Navigate(new InventoryCalculationPage(_inventoryCalculationVm));
                    break;

                case "settings":
                    CurrentBreadcrumbText = "설정";
                    MainFrame.Navigate(CreatePlaceholderPage("설정(미구현)"));
                    break;
            }

            ApplySelectedNavVisual();
        }

        private Page CreatePlaceholderPage(string text)
        {
            return new Page
            {
                Content = new TextBlock
                {
                    Text = text,
                    Margin = new Thickness(24),
                    FontSize = 18
                }
            };
        }

        private void ApplySelectedNavVisual()
        {
            ResetNavButtonVisual(DashboardNavButton);
            ResetNavButtonVisual(InventoryTableNavButton);
            ResetNavButtonVisual(InventoryManualNavButton);
            ResetNavButtonVisual(InventoryCalculationNavButton);
            ResetNavButtonVisual(SettingsNavButton);

            switch (SelectedNavTag)
            {
                case "dashboard":
                    ApplySelectedNavButtonVisual(DashboardNavButton);
                    break;
                case "inventory/table":
                    ApplySelectedNavButtonVisual(InventoryTableNavButton);
                    break;
                case "inventory/manual":
                    ApplySelectedNavButtonVisual(InventoryManualNavButton);
                    break;
                case "inventory/calculation":
                    ApplySelectedNavButtonVisual(InventoryCalculationNavButton);
                    break;
                case "settings":
                    ApplySelectedNavButtonVisual(SettingsNavButton);
                    break;
            }
        }

        private void ResetNavButtonVisual(Button button)
        {
            button.Background = Brushes.Transparent;
            button.BorderBrush = Brushes.Transparent;
            button.BorderThickness = new Thickness(0);
        }

        private void ApplySelectedNavButtonVisual(Button button)
        {
            button.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#BFD8CF"));
            button.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#A8C7BC"));
            button.BorderThickness = new Thickness(1);
        }
    }
}