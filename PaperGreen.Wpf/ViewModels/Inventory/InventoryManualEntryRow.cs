#nullable enable
using PaperGreen.Wpf.ViewModels.Common;
using System;

namespace PaperGreen.Wpf.ViewModels.Inventory
{
    public sealed class InventoryManualEntryRow : ObservableObject
    {
        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }

        private string _baseDate = "";
        public string BaseDate
        {
            get => _baseDate;
            set => SetProperty(ref _baseDate, value ?? string.Empty);
        }

        private string _warehouseCode = "";
        public string WarehouseCode
        {
            get => _warehouseCode;
            set => SetProperty(ref _warehouseCode, (value ?? string.Empty).Trim());
        }

        private string _itemCode = "";
        public string ItemCode
        {
            get => _itemCode;
            set => SetProperty(ref _itemCode, (value ?? string.Empty).Trim());
        }

        private string _itemName = "";
        public string ItemName
        {
            get => _itemName;
            set => SetProperty(ref _itemName, (value ?? string.Empty).Trim());
        }

        private decimal _qty;
        public decimal Qty
        {
            get => _qty;
            set => SetProperty(ref _qty, value);
        }

        private string _note = "";
        public string Note
        {
            get => _note;
            set => SetProperty(ref _note, value ?? string.Empty);
        }

        private InventoryEntryType _entryType = InventoryEntryType.ManualSalesDeduct;
        public InventoryEntryType EntryType
        {
            get => _entryType;
            set
            {
                if (!SetProperty(ref _entryType, value))
                    return;

                OnPropertyChanged(nameof(EntryTypeText));
                OnPropertyChanged(nameof(IsActualStockType));
                OnPropertyChanged(nameof(IsManualAdjustType));
            }
        }

        public string EntryTypeText => EntryType switch
        {
            InventoryEntryType.OpeningStock => "기초재고 입력",
            InventoryEntryType.ManualSalesDeduct => "누락 판매 차감",
            InventoryEntryType.StockAdjust => "수기 증감",
            InventoryEntryType.ActualStock => "실재고 입력",
            _ => "미정"
        };

        public bool IsActualStockType =>
            EntryType == InventoryEntryType.OpeningStock ||
            EntryType == InventoryEntryType.ActualStock;

        public bool IsManualAdjustType =>
            EntryType == InventoryEntryType.ManualSalesDeduct ||
            EntryType == InventoryEntryType.StockAdjust;

        private string? _snapshotId;
        public string? SnapshotId
        {
            get => _snapshotId;
            set => SetProperty(ref _snapshotId, value);
        }

        private int? _version;
        public int? Version
        {
            get => _version;
            set => SetProperty(ref _version, value);
        }

        private int? _expectedVersion;
        public int? ExpectedVersion
        {
            get => _expectedVersion;
            set => SetProperty(ref _expectedVersion, value);
        }

        private string _requestId = Guid.NewGuid().ToString("N");
        public string RequestId
        {
            get => _requestId;
            set => SetProperty(ref _requestId, string.IsNullOrWhiteSpace(value) ? Guid.NewGuid().ToString("N") : value.Trim());
        }

        private bool _hasConflict;
        public bool HasConflict
        {
            get => _hasConflict;
            set => SetProperty(ref _hasConflict, value);
        }

        private string _conflictMessage = "";
        public string ConflictMessage
        {
            get => _conflictMessage;
            set => SetProperty(ref _conflictMessage, value ?? string.Empty);
        }

        private decimal? _serverQty;
        public decimal? ServerQty
        {
            get => _serverQty;
            set => SetProperty(ref _serverQty, value);
        }

        private int? _serverVersion;
        public int? ServerVersion
        {
            get => _serverVersion;
            set => SetProperty(ref _serverVersion, value);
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
            ConflictMessage = message ?? string.Empty;
            ServerQty = serverQty;
            ServerVersion = serverVersion;
        }
    }
}