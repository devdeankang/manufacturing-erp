#nullable enable
using PaperGreen.Wpf.ViewModels.Inventory;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace PaperGreen.Wpf.Views.Pages
{
    public partial class InventoryCalculationPage : Page
    {
        private readonly InventoryCalculationViewModel _vm;
        private bool _initialLoadRequested;

        public InventoryCalculationPage(InventoryCalculationViewModel vm)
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
                await _vm.LoadAsync(showErrorDialog: false);
            }
            catch
            {
            }
        }

        private async void OnClickSearch(object sender, RoutedEventArgs e)
        {
            await _vm.LoadAsync(showErrorDialog: true);
        }
    }
}