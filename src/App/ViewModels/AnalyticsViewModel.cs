using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media;
using BizOptimizer.App.Models;
using BizOptimizer.App.Resources;
using BizOptimizer.App.Services;
using BizOptimizer.Domain.Constants;
using BizOptimizer.Domain.Models;
using BizOptimizer.Infra.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace BizOptimizer.App.ViewModels;

public partial class AnalyticsViewModel : ObservableObject
{
    private readonly ExpenseService _expenseService;
    private readonly AppStatusService _statusService;

    private bool _initialized;

    private static readonly Brush[] Palette =
    {
        new SolidColorBrush(Color.FromRgb(99, 102, 241)),
        new SolidColorBrush(Color.FromRgb(129, 140, 248)),
        new SolidColorBrush(Color.FromRgb(248, 113, 113)),
        new SolidColorBrush(Color.FromRgb(16, 185, 129)),
        new SolidColorBrush(Color.FromRgb(234, 179, 8)),
        new SolidColorBrush(Color.FromRgb(251, 146, 60))
    };

    public AnalyticsViewModel(ExpenseService expenseService, AppStatusService statusService)
    {
        _expenseService = expenseService;
        _statusService = statusService;
    }

    public ObservableCollection<AnalyticsSlice> CategorySlices { get; } = new();

    public ObservableCollection<AnalyticsBar> CategoryBars { get; } = new();

    public ObservableCollection<TrendPoint> TrendPoints { get; } = new();

    [ObservableProperty]
    private DateTime? _filterStart;

    [ObservableProperty]
    private DateTime? _filterEnd;

    [ObservableProperty]
    private ChartMode _selectedChartMode = ChartMode.Pie;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private decimal _totalAmount;

    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        SetDefaultRange();
        await LoadAnalyticsAsync();
        _initialized = true;
    }

    [RelayCommand]
    private async Task RefreshAsync() => await LoadAnalyticsAsync();

    [RelayCommand]
    private async Task ApplyFiltersAsync() => await LoadAnalyticsAsync();

    [RelayCommand]
    private async Task ClearFiltersAsync()
    {
        FilterStart = null;
        FilterEnd = null;
        await LoadAnalyticsAsync();
    }

    [RelayCommand]
    private async Task FilterTodayAsync()
    {
        var today = DateTime.Today;
        FilterStart = today;
        FilterEnd = today;
        await LoadAnalyticsAsync();
    }

    [RelayCommand]
    private async Task FilterWeekAsync()
    {
        var today = DateTime.Today;
        var start = today.AddDays(-(int)today.DayOfWeek + (int)DayOfWeek.Monday);
        if (today.DayOfWeek == DayOfWeek.Sunday)
        {
            start = today.AddDays(-6);
        }

        FilterStart = start;
        FilterEnd = today;
        await LoadAnalyticsAsync();
    }

    [RelayCommand]
    private async Task FilterMonthAsync()
    {
        var today = DateTime.Today;
        FilterStart = new DateTime(today.Year, today.Month, 1);
        FilterEnd = today;
        await LoadAnalyticsAsync();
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

        await LoadAnalyticsAsync();
    }

    [RelayCommand]
    private void SetChartMode(string? mode)
    {
        if (Enum.TryParse(mode, out ChartMode parsed))
        {
            SelectedChartMode = parsed;
        }
    }

    private async Task LoadAnalyticsAsync()
    {
        try
        {
            IsBusy = true;

            var (start, end) = NormalizeRange(FilterStart, FilterEnd);
            var expenses = await _expenseService.GetExpensesAsync(start, end, null);

            var filtered = expenses.ToList();

            var grouped = filtered
                .GroupBy(e => e.Product?.Name ?? Strings.AnalyticsUnknownProduct)
                .Select(g => new
                {
                    Label = g.Key,
                    Value = g.Sum(x => x.Total)
                })
                .Where(x => x.Value > 0)
                .OrderByDescending(x => x.Value)
                .ToList();

            TotalAmount = grouped.Sum(g => g.Value);
            PopulateSlices(grouped);
            PopulateBars(grouped);
            PopulateTrend(filtered);

            _statusService.RecordDataRefresh(DateTime.UtcNow, Strings.StatusSourceAnalytics);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void PopulateSlices(IReadOnlyList<dynamic> grouped)
    {
        CategorySlices.Clear();
        if (TotalAmount <= 0 || grouped.Count == 0)
        {
            return;
        }

        double angle = 0;
        for (var i = 0; i < grouped.Count; i++)
        {
            var item = grouped[i];
            var percentage = (double)(item.Value / TotalAmount);
            var slice = new AnalyticsSlice
            {
                Label = item.Label,
                Value = item.Value,
                Percentage = percentage,
                StartAngle = angle * 360,
                SweepAngle = percentage * 360,
                Brush = Palette[i % Palette.Length]
            };
            angle += percentage;
            CategorySlices.Add(slice);
        }
    }

    private void PopulateBars(IReadOnlyList<dynamic> grouped)
    {
        CategoryBars.Clear();
        if (TotalAmount <= 0 || grouped.Count == 0)
        {
            return;
        }

        for (var i = 0; i < grouped.Count; i++)
        {
            var item = grouped[i];
            var percentage = (double)(item.Value / TotalAmount);
            CategoryBars.Add(new AnalyticsBar
            {
                Label = item.Label,
                Value = item.Value,
                Percentage = percentage,
                Brush = Palette[i % Palette.Length]
            });
        }
    }

    private void PopulateTrend(IReadOnlyCollection<Expense> expenses)
    {
        TrendPoints.Clear();
        if (expenses.Count == 0)
        {
            return;
        }

        var grouped = expenses
            .GroupBy(e => e.Ts.Date)
            .OrderBy(g => g.Key)
            .Select(g => new TrendPoint
            {
                Date = g.Key,
                Value = g.Sum(x => x.Total)
            });

        foreach (var point in grouped)
        {
            TrendPoints.Add(point);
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
