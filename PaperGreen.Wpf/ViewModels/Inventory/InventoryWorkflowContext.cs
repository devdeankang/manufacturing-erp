#nullable enable
using PaperGreen.Wpf.ViewModels.Common;
using System;

namespace PaperGreen.Wpf.ViewModels.Inventory
{
    public sealed class InventoryWorkflowContext : ObservableObject
    {
        private DateTime? _baseDate = DateTime.Today;
        public DateTime? BaseDate
        {
            get => _baseDate;
            set => SetProperty(ref _baseDate, value?.Date);
        }

        private DateTime? _dateFrom = DateTime.Today;
        public DateTime? DateFrom
        {
            get => _dateFrom;
            set => SetProperty(ref _dateFrom, value?.Date);
        }

        private DateTime? _dateTo = DateTime.Today;
        public DateTime? DateTo
        {
            get => _dateTo;
            set => SetProperty(ref _dateTo, value?.Date);
        }

        private string _selectedWarehouseCode = "";
        public string SelectedWarehouseCode
        {
            get => _selectedWarehouseCode;
            set => SetProperty(ref _selectedWarehouseCode, (value ?? string.Empty).Trim());
        }

        private string _selectedItemCode = "";
        public string SelectedItemCode
        {
            get => _selectedItemCode;
            set => SetProperty(ref _selectedItemCode, (value ?? string.Empty).Trim());
        }

        private string _workerName = "";
        public string WorkerName
        {
            get => _workerName;
            set => SetProperty(ref _workerName, (value ?? string.Empty).Trim());
        }

        private string _clientId = "";
        public string ClientId
        {
            get => _clientId;
            set => SetProperty(ref _clientId, (value ?? string.Empty).Trim());
        }

        private string _statusText = "준비";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value ?? string.Empty);
        }

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set => SetProperty(ref _isBusy, value);
        }
    }
}