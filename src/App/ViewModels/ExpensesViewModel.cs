using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using BizOptimizer.App.Models;
using BizOptimizer.App.Resources;
using BizOptimizer.App.Services;
using BizOptimizer.Domain.Constants;
using BizOptimizer.Domain.Models;
using BizOptimizer.Infra.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;

namespace BizOptimizer.App.ViewModels;

public partial class ExpensesViewModel : ObservableObject
{
    private readonly ExpenseService _expenseService;
    private readonly ProductService _productService;
    private readonly ExportService _exportService;
    private readonly DialogService _dialogService;
    private readonly AppStatusService _statusService;

    private bool _initialized;
    private List<Expense> _lastLoadedExpenses = new();

    public ExpensesViewModel(
        ExpenseService expenseService,
        ProductService productService,
        ExportService exportService,
        DialogService dialogService,
        AppStatusService statusService)
    {
        _expenseService = expenseService;
        _productService = productService;
        _exportService = exportService;
        _dialogService = dialogService;
        _statusService = statusService;
    }

    public ObservableCollection<ProductOption> Products { get; } = new();

    public ObservableCollection<ExpenseRow> Expenses { get; } = new();

    [ObservableProperty] private ExpenseRow? _selectedExpense;

    [ObservableProperty] private ProductOption? _filterProduct;

    [ObservableProperty] private DateTime? _filterStart;

    [ObservableProperty] private DateTime? _filterEnd;

    [ObservableProperty] private bool _isBusy;

    [ObservableProperty] private decimal _totalAmount;

    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        await LoadProductsAsync();
        SetDefaultFilters();
        await LoadExpensesAsync();
        _initialized = true;
    }

    [RelayCommand]
    private async Task RefreshAsync() => await LoadExpensesAsync();

    [RelayCommand]
    private async Task ApplyFiltersAsync() => await LoadExpensesAsync();

    [RelayCommand]
    private async Task ClearFiltersAsync()
    {
        FilterStart = null;
        FilterEnd = null;
        FilterProduct = null;
        await LoadExpensesAsync();
    }

    [RelayCommand]
    private async Task FilterTodayAsync()
    {
        var today = DateTime.Today;
        FilterStart = today;
        FilterEnd = today;
        await LoadExpensesAsync();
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
        await LoadExpensesAsync();
    }

    [RelayCommand]
    private async Task FilterMonthAsync()
    {
        var today = DateTime.Today;
        FilterStart = new DateTime(today.Year, today.Month, 1);
        FilterEnd = today;
        await LoadExpensesAsync();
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

        await LoadExpensesAsync();
    }

    [RelayCommand]
    private async Task ExportCsvAsync()
    {
        if (_lastLoadedExpenses.Count == 0)
        {
            await _dialogService.ShowInfoAsync(Strings.ExpensesExportTitle, Strings.ExpensesExportNoData);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = Strings.ExpensesExportTitle,
            Filter = Strings.ExpensesExportCsvFilter,
            OverwritePrompt = true,
            FileName = $"expenses_{DateTime.Now:yyyyMMdd_HHmm}.csv"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            IsBusy = true;
            await _exportService.ExportExpensesToCsvAsync(_lastLoadedExpenses, dialog.FileName);
            await _dialogService.ShowInfoAsync(Strings.ExpensesExportTitle, Strings.ExpensesExportSuccess);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync(Strings.ExpensesExportTitle, ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ExportXlsxAsync()
    {
        if (_lastLoadedExpenses.Count == 0)
        {
            await _dialogService.ShowInfoAsync(Strings.ExpensesExportTitle, Strings.ExpensesExportNoData);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = Strings.ExpensesExportTitle,
            Filter = Strings.ExpensesExportExcelFilter,
            OverwritePrompt = true,
            FileName = $"expenses_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            IsBusy = true;
            await _exportService.ExportExpensesToXlsxAsync(_lastLoadedExpenses, dialog.FileName);
            await _dialogService.ShowInfoAsync(Strings.ExpensesExportTitle, Strings.ExpensesExportSuccess);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync(Strings.ExpensesExportTitle, ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<Expense?> SaveExpenseAsync(ExpenseInput input)
    {
        try
        {
            var normalized = NormalizeInput(input);
            var saved = await _expenseService.SaveAsync(normalized);
            await LoadExpensesAsync(saved.Id);
            return saved;
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync(Strings.ExpensesSaveErrorTitle, ex.Message);
            return null;
        }
    }

    public async Task DeleteExpenseAsync(int id)
    {
        try
        {
            await _expenseService.DeleteAsync(id);
            await LoadExpensesAsync();
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync(Strings.ExpensesDeleteDialogTitle, ex.Message);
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

    private async Task LoadExpensesAsync(int? highlightId = null)
    {
        try
        {
            IsBusy = true;

            var (start, end) = NormalizeRange(FilterStart, FilterEnd);
            var productId = FilterProduct?.Id;

            _lastLoadedExpenses = await _expenseService.GetExpensesAsync(start, end, productId);

            Expenses.Clear();
            foreach (var expense in _lastLoadedExpenses)
            {
                Expenses.Add(new ExpenseRow(expense));
            }

            TotalAmount = Math.Round(_lastLoadedExpenses.Sum(e => e.Total), 2);
            SelectedExpense = highlightId.HasValue
                ? Expenses.FirstOrDefault(e => e.Id == highlightId.Value)
                : Expenses.FirstOrDefault();

            _statusService.RecordDataRefresh(DateTime.UtcNow, Strings.StatusSourceExpenses);
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync(Strings.ExpensesJournalErrorTitle, ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static ExpenseInput NormalizeInput(ExpenseInput input)
    {
        var qty = input.Qty <= 0 ? 0 : decimal.Round(input.Qty, 3, MidpointRounding.AwayFromZero);
        var coef = input.Coef <= 0 ? 1m : decimal.Round(input.Coef, 3, MidpointRounding.AwayFromZero);
        var unitPrice = input.UnitPriceOverride.HasValue
            ? decimal.Round(input.UnitPriceOverride.Value, 2, MidpointRounding.AwayFromZero)
            : input.UnitPriceOverride;

        return input with
        {
            Qty = qty,
            Coef = coef,
            UnitPriceOverride = unitPrice,
            Source = string.IsNullOrWhiteSpace(input.Source) ? ExpenseSources.Desktop : input.Source
        };
    }

    private static (DateTime?, DateTime?) NormalizeRange(DateTime? start, DateTime? end)
    {
        DateTime? normalizedStart = start?.Date;
        DateTime? normalizedEnd = end?.Date.AddDays(1).AddTicks(-1);
        return (normalizedStart, normalizedEnd);
    }

    private void SetDefaultFilters()
    {
        var today = DateTime.Today;
        FilterStart = new DateTime(today.Year, today.Month, 1);
        FilterEnd = today;
    }
}
