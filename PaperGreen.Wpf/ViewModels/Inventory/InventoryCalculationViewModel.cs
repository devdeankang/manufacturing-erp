#nullable enable
using PaperGreen.Application.Inventory;
using PaperGreen.Application.Inventory.Services;
using PaperGreen.Infrastructure.InventoryApi;
using PaperGreen.Wpf.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace PaperGreen.Wpf.ViewModels.Inventory
{
    public sealed class InventoryCalculationViewModel : INotifyPropertyChanged
    {
        private readonly IInventoryCentralRepository _centralRepository;
        private readonly InventoryCalculationAppService _calculationAppService;

        public ObservableCollection<InventoryCalculationRow> Rows { get; } = new();
        public ObservableCollection<InventoryWarehouseOption> WarehouseOptions { get; } = new();

        private DateTime? _baseDate = DateTime.Today;
        public DateTime? BaseDate
        {
            get => _baseDate;
            set
            {
                if (_baseDate?.Date == value?.Date) return;
                _baseDate = value?.Date;
                OnPropertyChanged();
            }
        }

        private string _selectedWarehouseCode = "";
        public string SelectedWarehouseCode
        {
            get => _selectedWarehouseCode;
            set
            {
                if (_selectedWarehouseCode == value) return;
                _selectedWarehouseCode = value;
                OnPropertyChanged();
            }
        }

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                if (_isBusy == value) return;
                _isBusy = value;
                OnPropertyChanged();
            }
        }

        private string _statusText = "재고계산 준비";
        public string StatusText
        {
            get => _statusText;
            set
            {
                if (_statusText == value) return;
                _statusText = value;
                OnPropertyChanged();
            }
        }

        public InventoryCalculationViewModel(
            IInventoryCentralRepository centralRepository,
            InventoryCalculationAppService calculationAppService)
        {
            _centralRepository = centralRepository ?? throw new ArgumentNullException(nameof(centralRepository));
            _calculationAppService = calculationAppService ?? throw new ArgumentNullException(nameof(calculationAppService));

            LoadWarehouseOptions();
        }

        private void LoadWarehouseOptions()
        {
            InventoryWarehouseCatalogLoader.EnsureSeedFileExists();

            WarehouseOptions.Clear();

            foreach (var option in InventoryWarehouseCatalogLoader.Load())
                WarehouseOptions.Add(option);

            SelectedWarehouseCode = WarehouseOptions.FirstOrDefault()?.Code ?? "";
        }

        public async Task LoadAsync(bool showErrorDialog, CancellationToken ct = default)
        {
            if (IsBusy) return;

            var baseDate = (BaseDate ?? DateTime.Today).Date;
            var baseDateText = baseDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var prevDateText = baseDate.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var whCd = string.IsNullOrWhiteSpace(SelectedWarehouseCode) ? null : SelectedWarehouseCode.Trim();

            IsBusy = true;
            StatusText = $"재고계산 조회 중.. ({baseDateText})";

            try
            {
                // 현재 날짜 / 전일 snapshot을 함께 조회하여 계산 대상 품목을 수집
                var currentRows = await _centralRepository.QueryAsync(
                    dateFrom: baseDateText,
                    dateTo: baseDateText,
                    whCd: whCd,
                    itemCode: null,
                    ct: ct).ConfigureAwait(false);

                var prevRows = await _centralRepository.QueryAsync(
                    dateFrom: prevDateText,
                    dateTo: prevDateText,
                    whCd: whCd,
                    itemCode: null,
                    ct: ct).ConfigureAwait(false);

                var itemCodes = currentRows
                    .Select(x => (x.ItemCode ?? "").Trim())
                    .Concat(prevRows.Select(x => (x.ItemCode ?? "").Trim()))
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var prevSet = new HashSet<string>(
                    prevRows
                        .Select(x => (x.ItemCode ?? "").Trim())
                        .Where(x => !string.IsNullOrWhiteSpace(x)),
                    StringComparer.OrdinalIgnoreCase);

                var currentSet = new HashSet<string>(
                    currentRows
                        .Select(x => (x.ItemCode ?? "").Trim())
                        .Where(x => !string.IsNullOrWhiteSpace(x)),
                    StringComparer.OrdinalIgnoreCase);

                var calculated = new List<InventoryCalculationRow>();

                foreach (var itemCode in itemCodes)
                {
                    ct.ThrowIfCancellationRequested();

                    // 전일 데이터가 없고 당일 실재고가 있으면 "최초 기준일 등록"으로 간주
                    var isInitialRegistration = !prevSet.Contains(itemCode) && currentSet.Contains(itemCode);

                    var dto = await _calculationAppService.GetDailyCalculationAsync(
                        baseDate: DateOnly.FromDateTime(baseDate),
                        whCd: whCd ?? "",
                        itemCode: itemCode,
                        isInitialRegistration: isInitialRegistration,
                        ct: ct).ConfigureAwait(false);

                    calculated.Add(new InventoryCalculationRow
                    {
                        BaseDate = dto.BaseDate,
                        WarehouseCode = dto.WhCd,
                        ItemCode = dto.ItemCode,
                        ItemName = dto.ItemName,
                        OpeningStockQty = dto.OpeningStockQty,
                        ErpSalesQty = dto.ErpSalesQty,
                        ManualSalesDeductQty = dto.ManualSalesDeductQty,
                        TotalSalesDeductQty = dto.TotalSalesDeductQty,
                        ExpectedStockQty = dto.ExpectedStockQty,
                        ActualStockQty = dto.ActualStockQty,
                        EstimatedProductionQty = dto.EstimatedProductionQty,
                        ClosingStockQty = dto.ClosingStockQty,
                        IsInitialRegistration = dto.IsInitialRegistration,
                        HasWarning = dto.HasWarning,
                        WarningMessage = dto.WarningMessage
                    });
                }

                await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    Rows.Clear();
                    foreach (var row in calculated)
                        Rows.Add(row);

                    StatusText = $"재고계산 조회 완료 (날짜: {baseDateText}, 품목 수: {Rows.Count})";
                });
            }
            catch (InventoryApiTimeoutException tex)
            {
                await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    StatusText = $"재고계산 조회 시간 초과 ({tex.TimeoutSeconds}초)";

                    if (!showErrorDialog) return;

                    MessageBox.Show(
                        "재고계산 조회 시간이 초과되었습니다.\n\n" +
                        $"요청 경로: {tex.Path}\n" +
                        $"타임아웃: {tex.TimeoutSeconds}초",
                        "재고계산 조회 시간 초과",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                });
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    StatusText = "재고계산 조회 취소됨";
                });
            }
            catch (Exception ex)
            {
                await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    StatusText = "재고계산 조회 실패";

                    if (!showErrorDialog) return;

                    MessageBox.Show(
                        ex.ToString(),
                        "재고계산 조회 실패",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                });
            }
            finally
            {
                IsBusy = false;
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}