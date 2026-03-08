#nullable enable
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

                if (_isManual && IsEdited) IsEdited = false;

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

                if (_isEdited && IsManual) IsManual = false;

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

        private string? _snapshotId;
        public string? SnapshotId
        {
            get => _snapshotId;
            set { if (_snapshotId == value) return; _snapshotId = value; OnPropertyChanged(); }
        }

        private int? _version;
        public int? Version
        {
            get => _version;
            set { if (_version == value) return; _version = value; OnPropertyChanged(); }
        }

        private string? _requestId;
        public string? RequestId
        {
            get => _requestId;
            set { if (_requestId == value) return; _requestId = value; OnPropertyChanged(); }
        }

        private int? _expectedVersion;
        public int? ExpectedVersion
        {
            get => _expectedVersion;
            set { if (_expectedVersion == value) return; _expectedVersion = value; OnPropertyChanged(); }
        }

        private string _note = "";
        public string Note
        {
            get => _note;
            set { if (_note == value) return; _note = value; OnPropertyChanged(); }
        }

        private string? _manualLastBy;
        public string? ManualLastBy
        {
            get => _manualLastBy;
            set { if (_manualLastBy == value) return; _manualLastBy = value; OnPropertyChanged(); }
        }

        private string? _manualLastAt;
        public string? ManualLastAt
        {
            get => _manualLastAt;
            set { if (_manualLastAt == value) return; _manualLastAt = value; OnPropertyChanged(); }
        }

        private bool _hasConflict;
        public bool HasConflict
        {
            get => _hasConflict;
            set { if (_hasConflict == value) return; _hasConflict = value; OnPropertyChanged(); }
        }

        private string _conflictMessage = "";
        public string ConflictMessage
        {
            get => _conflictMessage;
            set { if (_conflictMessage == value) return; _conflictMessage = value; OnPropertyChanged(); }
        }

        private decimal? _serverQty;
        public decimal? ServerQty
        {
            get => _serverQty;
            set { if (_serverQty == value) return; _serverQty = value; OnPropertyChanged(); }
        }

        private int? _serverVersion;
        public int? ServerVersion
        {
            get => _serverVersion;
            set { if (_serverVersion == value) return; _serverVersion = value; OnPropertyChanged(); }
        }

        public void ClearConflict()
        {
            HasConflict = false;
            ConflictMessage = "";
            ServerQty = null;
            ServerVersion = null;
        }

        public void SetConflict(string message, decimal? serverQty, int? serverVersion)
        {
            HasConflict = true;
            ConflictMessage = message;
            ServerQty = serverQty;
            ServerVersion = serverVersion;
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}