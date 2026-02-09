using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PaperGreen.Wpf.ViewModels.Inventory
{
    public class InventoryRow : INotifyPropertyChanged
    {
        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set { if (_isSelected == value) return; _isSelected = value; OnPropertyChanged(); }
        }

        private bool _isManual;
        public bool IsManual
        {
            get => _isManual;
            set
            {
                if (_isManual == value) return;
                _isManual = value;
                if (_isManual) IsEdited = false; // 편집상태와 분리
                OnPropertyChanged();
                OnPropertyChanged(nameof(SourceText));
                OnPropertyChanged(nameof(SourceIcon));
            }
        }

        private bool _isEdited;
        public bool IsEdited
        {
            get => _isEdited;
            set
            {
                if (_isEdited == value) return;
                _isEdited = value;
                if (_isEdited) IsManual = false; // 수기 데이터와 분리
                OnPropertyChanged();
                OnPropertyChanged(nameof(SourceText));
                OnPropertyChanged(nameof(SourceIcon));
            }
        }

        public string SourceText => IsManual ? "수기" : (IsEdited ? "편집" : "ERP");
        public string SourceIcon => IsManual ? "📝" : (IsEdited ? "✏️" : "☁");

        private string _date = "";
        public string Date
        {
            get => _date;
            set { if (_date == value) return; _date = value; OnPropertyChanged(); }
        }

        private string _warehouseCode = "";
        public string WarehouseCode
        {
            get => _warehouseCode;
            set { if (_warehouseCode == value) return; _warehouseCode = value; OnPropertyChanged(); }
        }

        private int _no;
        public int No
        {
            get => _no;
            set { if (_no == value) return; _no = value; OnPropertyChanged(); }
        }

        private string _itemName = "";
        public string ItemName
        {
            get => _itemName;
            set { if (_itemName == value) return; _itemName = value; OnPropertyChanged(); }
        }

        private string _itemCode = "";
        public string ItemCode
        {
            get => _itemCode;
            set { if (_itemCode == value) return; _itemCode = value; OnPropertyChanged(); }
        }

        private decimal _qty;
        public decimal Qty
        {
            get => _qty;
            set { if (_qty == value) return; _qty = value; OnPropertyChanged(); }
        }

        private string _note = "";
        public string Note
        {
            get => _note;
            set { if (_note == value) return; _note = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}