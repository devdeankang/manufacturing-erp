#nullable enable
using PaperGreen.Wpf.ViewModels.Inventory;
using PaperGreen.Wpf.Views.Pages;
using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;

namespace PaperGreen.Wpf
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        private bool _navCollapsed = false;
        private bool _inventoryExpanded = true;

        private Action<string>? _inventoryTabChangedHandler;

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
        private InventoryMainPage? _inventoryPage;

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        public MainWindow(InventoryMainViewModel inventoryVm)
        {
            InitializeComponent();
            DataContext = this;

            _inventoryVm = inventoryVm;

            NavigateAndSelect("inventory/table");

            ApplyNavCollapsedState();
            ApplyInventoryExpandedState();
        }

        private void HamburgerButton_Click(object sender, RoutedEventArgs e)
        {
            _navCollapsed = !_navCollapsed;
            IsNavCollapsed = _navCollapsed;
            ApplyNavCollapsedState();
        }

        private void ApplyNavCollapsedState()
        {
            NavColumn.Width = _navCollapsed ? new GridLength(84) : new GridLength(260);

            var textVisibility = _navCollapsed ? Visibility.Collapsed : Visibility.Visible;

            NavTitle.Visibility = textVisibility;

            DashboardLabel.Visibility = textVisibility;
            InventoryLabel.Visibility = textVisibility;
            InventoryTableLabel.Visibility = textVisibility;
            InventoryManualLabel.Visibility = textVisibility;
            SettingsLabel.Visibility = textVisibility;

            InventoryChevron.Visibility = _navCollapsed ? Visibility.Collapsed : Visibility.Visible;
            InventoryChildrenPanel.Visibility = _navCollapsed
                ? Visibility.Collapsed
                : (_inventoryExpanded ? Visibility.Visible : Visibility.Collapsed);
        }

        private void InventoryToggleButton_Click(object sender, RoutedEventArgs e)
        {
            if (_navCollapsed) return;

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
        private void Settings_Click(object sender, RoutedEventArgs e) => NavigateAndSelect("settings");

        private void NavigateAndSelect(string tag)
        {
            SelectedNavTag = tag;

            switch (tag)
            {
                case "dashboard":
                    DetachInventoryPageEventsIfNeeded();

                    CurrentBreadcrumbText = "대시보드";
                    MainFrame.Content = new System.Windows.Controls.TextBlock
                    {
                        Text = "대시보드(미구현)",
                        Margin = new Thickness(24)
                    };
                    break;

                case "inventory/table":
                case "inventory/manual":
                    {
                        _inventoryExpanded = true;
                        ApplyInventoryExpandedState();

                        DetachInventoryPageEventsIfNeeded();

                        _inventoryPage = new InventoryMainPage
                        {
                            DataContext = _inventoryVm
                        };

                        _inventoryTabChangedHandler = tab =>
                        {
                            if (tab == "table")
                                ApplyInventoryTabToUi(InventoryTab.Table);
                            else
                                ApplyInventoryTabToUi(InventoryTab.Manual);
                        };
                        _inventoryPage.TabChanged += _inventoryTabChangedHandler;

                        ApplyInventoryTabToUi(tag == "inventory/table" ? InventoryTab.Table : InventoryTab.Manual);
                        MainFrame.Navigate(_inventoryPage);

                        break;
                    }

                case "settings":
                    DetachInventoryPageEventsIfNeeded();

                    CurrentBreadcrumbText = "설정";
                    MainFrame.Content = new System.Windows.Controls.TextBlock
                    {
                        Text = "설정(미구현)",
                        Margin = new Thickness(24)
                    };
                    break;
            }
        }

        private void OnInventoryTabChanged(InventoryTab tab)
        {
            ApplyInventoryTabToUi(tab);
        }

        private void ApplyInventoryTabToUi(InventoryTab tab)
        {
            if (tab == InventoryTab.Table)
            {
                CurrentBreadcrumbText = "재고관리 > 재고표";
                SelectedNavTag = "inventory/table";
            }
            else
            {
                CurrentBreadcrumbText = "재고관리 > 수기입력";
                SelectedNavTag = "inventory/manual";
            }
        }

        private void DetachInventoryPageEventsIfNeeded()
        {
            if (_inventoryPage == null) return;

            if (_inventoryTabChangedHandler != null)
                _inventoryPage.TabChanged -= _inventoryTabChangedHandler;

            _inventoryTabChangedHandler = null;
            _inventoryPage = null;
        }
    }
}