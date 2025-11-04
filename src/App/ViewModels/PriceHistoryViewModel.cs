using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using BizOptimizer.App.Models;
using BizOptimizer.App.Resources;
using BizOptimizer.App.Services;
using BizOptimizer.Infra.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BizOptimizer.App.ViewModels;

public partial class PriceHistoryViewModel : ObservableObject
{
    private readonly PriceHistoryService _historyService;
    private readonly ProductService _productService;
    private readonly ToastService _toastService;
    private readonly DialogService _dialogService;
    private readonly AppStatusService _statusService;

    private bool _initialized;

    public PriceHistoryViewModel(
        PriceHistoryService historyService,
        ProductService productService,
        ToastService toastService,
        DialogService dialogService,
        AppStatusService statusService)
    {
        _historyService = historyService;
        _productService = productService;
        _toastService = toastService;
        _dialogService = dialogService;
        _statusService = statusService;
    }

    public ObservableCollection<ProductOption> Products { get; } = new();

    public ObservableCollection<PriceHistoryGroup> Groups { get; } = new();

    [ObservableProperty]
    private DateTime? _filterStart;

    [ObservableProperty]
    private DateTime? _filterEnd;

    [ObservableProperty]
    private ProductOption? _filterProduct;

    [ObservableProperty]
    private bool _isBusy;

    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        await LoadProductsAsync();
        SetDefaultRange();
        await LoadHistoryAsync();

        _initialized = true;
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        await LoadHistoryAsync();
    }

    [RelayCommand]
    private async Task ApplyFiltersAsync()
    {
        await LoadHistoryAsync();
    }

    [RelayCommand]
    private async Task ClearFiltersAsync()
    {
        FilterStart = null;
        FilterEnd = null;
        FilterProduct = null;
        await LoadHistoryAsync();
    }

    [RelayCommand]
    private async Task FilterTodayAsync()
    {
        var today = DateTime.Today;
        FilterStart = today;
        FilterEnd = today;
        await LoadHistoryAsync();
    }

    [RelayCommand]
    private async Task FilterWeekAsync()
    {
        var today = DateTime.Today;
        var monday = today.AddDays(-(int)today.DayOfWeek + (int)DayOfWeek.Monday);
        if (today.DayOfWeek == DayOfWeek.Sunday)
        {
            monday = today.AddDays(-6);
        }

        FilterStart = monday;
        FilterEnd = today;
        await LoadHistoryAsync();
    }

    [RelayCommand]
    private async Task FilterMonthAsync()
    {
        var today = DateTime.Today;
        FilterStart = new DateTime(today.Year, today.Month, 1);
        FilterEnd = today;
        await LoadHistoryAsync();
    }

    [RelayCommand]
    private async Task ResetDatesAsync()
    {
        var today = DateTime.Today;
        FilterEnd = today;

        if (FilterStart.HasValue && FilterStart > today)
        {
            FilterStart = today;
        }

        await LoadHistoryAsync();
    }

    [RelayCommand]
    private async Task UpdatePriceAsync(PriceHistoryGroup? group)
    {
        if (group is null)
        {
            return;
        }

        try
        {
            IsBusy = true;

            if (group.EditorPrice <= 0)
            {
                await _dialogService.ShowErrorAsync(Strings.PriceHistoryUpdateTitle, Strings.PriceHistoryUpdatePricePositive);
                return;
            }

            var product = await _productService.GetByIdAsync(group.ProductId);
            if (product is null)
            {
                await _dialogService.ShowErrorAsync(Strings.PriceHistoryUpdateTitle, Strings.PriceHistoryProductNotFound);
                return;
            }

            product.BasePrice = decimal.Round(group.EditorPrice, 2, MidpointRounding.AwayFromZero);
            var updated = await _productService.UpsertAsync(product);

            _toastService.ShowSuccess(string.Format(Strings.PriceHistoryPriceUpdatedFormat, updated.Name));
            await LoadHistoryAsync();
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync(Strings.PriceHistoryUpdateTitle, ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadProductsAsync()
    {
        var products = await _productService.GetProductsAsync();
        Products.Clear();
        foreach (var product in products.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            Products.Add(new ProductOption(product.Id, product.Name, product.Unit, product.Coef, product.BasePrice));
        }
    }

    private async Task LoadHistoryAsync()
    {
        try
        {
            IsBusy = true;

            var (start, end) = NormalizeRange(FilterStart, FilterEnd);
            var productId = FilterProduct?.Id;

            var entries = await _historyService.GetAsync(start, end, productId);

            var grouped = entries
                .GroupBy(e => e.ProductId)
                .OrderBy(g => g.Key)
                .Select(g =>
                {
                    var ordered = g
                        .OrderByDescending(e => e.ChangedAt)
                        .ThenByDescending(e => e.Id)
                        .Select(e => new PriceHistoryItem(e))
                        .ToList();

                    var current = ordered.FirstOrDefault();
                    var previous = ordered.Skip(1);
                    return current is null ? null : new PriceHistoryGroup(g.Key, current.ProductName, current, previous);
                })
                .Where(g => g is not null)!
                .ToList();

            Groups.Clear();
            foreach (var group in grouped)
            {
                Groups.Add(group!);
            }

            _statusService.RecordDataRefresh(DateTime.UtcNow, Strings.StatusSourcePriceHistory);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync(Strings.PriceHistoryErrorTitle, ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static (DateTime?, DateTime?) NormalizeRange(DateTime? start, DateTime? end)
    {
        DateTime? normalizedStart = start?.Date;
        DateTime? normalizedEnd = end?.Date.AddDays(1).AddTicks(-1);
        return (normalizedStart, normalizedEnd);
    }

    private void SetDefaultRange()
    {
        var today = DateTime.Today;
        FilterStart = new DateTime(today.Year, today.Month, 1);
        FilterEnd = today;
    }
}
