#nullable enable
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PaperGreen.Wpf.ViewModels.Inventory
{
    public sealed class InventoryCalculationRow : INotifyPropertyChanged
    {
        private string _baseDate = "";
        public string BaseDate
        {
            get => _baseDate;
            set
            {
                if (_baseDate == value) return;
                _baseDate = value;
                OnPropertyChanged();
            }
        }

        private string _warehouseCode = "";
        public string WarehouseCode
        {
            get => _warehouseCode;
            set
            {
                if (_warehouseCode == value) return;
                _warehouseCode = value;
                OnPropertyChanged();
            }
        }

        private string _itemCode = "";
        public string ItemCode
        {
            get => _itemCode;
            set
            {
                if (_itemCode == value) return;
                _itemCode = value;
                OnPropertyChanged();
            }
        }

        private string _itemName = "";
        public string ItemName
        {
            get => _itemName;
            set
            {
                if (_itemName == value) return;
                _itemName = value;
                OnPropertyChanged();
            }
        }

        private decimal _openingStockQty;
        public decimal OpeningStockQty
        {
            get => _openingStockQty;
            set
            {
                if (_openingStockQty == value) return;
                _openingStockQty = value;
                OnPropertyChanged();
            }
        }

        private decimal _erpSalesQty;
        public decimal ErpSalesQty
        {
            get => _erpSalesQty;
            set
            {
                if (_erpSalesQty == value) return;
                _erpSalesQty = value;
                OnPropertyChanged();
            }
        }

        private decimal _manualSalesDeductQty;
        public decimal ManualSalesDeductQty
        {
            get => _manualSalesDeductQty;
            set
            {
                if (_manualSalesDeductQty == value) return;
                _manualSalesDeductQty = value;
                OnPropertyChanged();
            }
        }

        private decimal _totalSalesDeductQty;
        public decimal TotalSalesDeductQty
        {
            get => _totalSalesDeductQty;
            set
            {
                if (_totalSalesDeductQty == value) return;
                _totalSalesDeductQty = value;
                OnPropertyChanged();
            }
        }

        private decimal _expectedStockQty;
        public decimal ExpectedStockQty
        {
            get => _expectedStockQty;
            set
            {
                if (_expectedStockQty == value) return;
                _expectedStockQty = value;
                OnPropertyChanged();
            }
        }

        private decimal? _actualStockQty;
        public decimal? ActualStockQty
        {
            get => _actualStockQty;
            set
            {
                if (_actualStockQty == value) return;
                _actualStockQty = value;
                OnPropertyChanged();
            }
        }

        private decimal? _estimatedProductionQty;
        public decimal? EstimatedProductionQty
        {
            get => _estimatedProductionQty;
            set
            {
                if (_estimatedProductionQty == value) return;
                _estimatedProductionQty = value;
                OnPropertyChanged();
            }
        }

        private decimal _closingStockQty;
        public decimal ClosingStockQty
        {
            get => _closingStockQty;
            set
            {
                if (_closingStockQty == value) return;
                _closingStockQty = value;
                OnPropertyChanged();
            }
        }

        private bool _isInitialRegistration;
        public bool IsInitialRegistration
        {
            get => _isInitialRegistration;
            set
            {
                if (_isInitialRegistration == value) return;
                _isInitialRegistration = value;
                OnPropertyChanged();
            }
        }

        private bool _hasWarning;
        public bool HasWarning
        {
            get => _hasWarning;
            set
            {
                if (_hasWarning == value) return;
                _hasWarning = value;
                OnPropertyChanged();
            }
        }

        private string? _warningMessage;
        public string? WarningMessage
        {
            get => _warningMessage;
            set
            {
                if (_warningMessage == value) return;
                _warningMessage = value;
                OnPropertyChanged();
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}