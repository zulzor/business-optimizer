using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using BizOptimizer.App.Behaviors;
using BizOptimizer.App.Resources;
using BizOptimizer.App.Services;
using BizOptimizer.App.ViewModels;
using BizOptimizer.App.Views.Pages;

namespace BizOptimizer.App.Views;

public partial class MainWindow : Window
{
    private const double ExpandedNavWidth = 280d;
    private const double CollapsedNavWidth = 88d;

    private readonly IReadOnlyDictionary<string, NavigationEntry> _pages;
    private readonly UserPreferencesService _preferences;
    private bool _isMenuCollapsed;
    private bool _suppressSizeHandler;

    public MainWindow(
        MainWindowViewModel viewModel,
        UserPreferencesService preferences,
        ExpensesPage expenses,
        ProductsPage products,
        PriceHistoryPage priceHistory,
        AnalyticsPage analytics,
        SettingsPage settings)
    {
        DataContext = viewModel;
        _preferences = preferences;
        _pages = new Dictionary<string, NavigationEntry>
        {
            { "Expenses", new NavigationEntry(expenses, Strings.NavExpensesTitle, Strings.NavExpensesSubtitle) },
            { "Products", new NavigationEntry(products, Strings.NavProductsTitle, Strings.NavProductsSubtitle) },
            { "PriceHistory", new NavigationEntry(priceHistory, Strings.NavPriceHistoryTitle, Strings.NavPriceHistorySubtitle) },
            { "Analytics", new NavigationEntry(analytics, Strings.NavAnalyticsTitle, Strings.NavAnalyticsSubtitle) },
            { "Settings", new NavigationEntry(settings, Strings.NavSettingsTitle, Strings.NavSettingsSubtitle) },
        };

        InitializeComponent();
        NavList.SelectionChanged += OnNavSelectionChanged;
        Loaded += OnLoaded;
        NavBorder.SizeChanged += NavBorder_SizeChanged;
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;

        var current = _preferences.Current;
        _suppressSizeHandler = true;
        NavColumn.Width = new GridLength(current.NavigationWidth);
        _suppressSizeHandler = false;
        SetMenuCollapsed(current.IsMenuCollapsed, updateWidth: false);
        UpdateMenuChromeFromWidth(current.NavigationWidth);

        NavList.SelectedIndex = 0;
    }

    private void OnNavSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (NavList.SelectedItem is ListBoxItem item && item.Tag is string tag)
        {
            Navigate(tag);
        }
    }

    private void Navigate(string target)
    {
        if (ContentFrame == null)
        {
            return;
        }

        if (_pages.TryGetValue(target, out var entry))
        {
            ContentFrame.Content = entry.Page;
            if (DataContext is MainWindowViewModel vm)
            {
                vm.UpdateHeader(entry.Title, entry.Subtitle);
            }
        }
    }

    private void CollapseButton_Click(object sender, RoutedEventArgs e)
    {
        SetMenuCollapsed(!_isMenuCollapsed);
    }

    private void SetMenuCollapsed(bool collapse, bool updateWidth = true)
    {
        if (_isMenuCollapsed == collapse && !updateWidth)
        {
            return;
        }

        _isMenuCollapsed = collapse;

        CollapseButton.Content = collapse ? "\uE0A3" : "\uE0A2";
        CollapseButton.ToolTip = collapse ? Strings.NavExpandTooltip : Strings.NavCollapseTooltip;

        HeaderTextPanel.Visibility = collapse ? Visibility.Collapsed : Visibility.Visible;
        FooterPanel.Visibility = collapse ? Visibility.Collapsed : Visibility.Visible;

        ToggleMenuItemsVisibility(!collapse);
        NavList.Margin = collapse ? new Thickness(8, 32, 8, 0) : new Thickness(16, 32, 16, 0);

        if (updateWidth)
        {
            _suppressSizeHandler = true;
            NavColumn.Width = new GridLength(collapse ? CollapsedNavWidth : ExpandedNavWidth);
            _suppressSizeHandler = false;
        }

        _preferences.SetMenuCollapsed(_isMenuCollapsed);
        _preferences.SetNavigationWidth(NavColumn.Width.Value);
    }

    private void ToggleMenuItemsVisibility(bool showText)
    {
        foreach (ListBoxItem item in NavList.Items)
        {
            item.HorizontalContentAlignment = showText ? HorizontalAlignment.Left : HorizontalAlignment.Center;
            item.Padding = showText ? new Thickness(16, 12, 16, 12) : new Thickness(12);
            NavigationView.SetIsCompact(item, !showText);

            if (item.Content is Grid grid)
            {
                foreach (var child in grid.Children)
                {
                    switch (child)
                    {
                        case StackPanel panel when panel.Name?.EndsWith("FullPanel", StringComparison.Ordinal) == true:
                            panel.Visibility = showText ? Visibility.Visible : Visibility.Collapsed;
                            break;
                        case Border border when border.Name?.EndsWith("IconOnly", StringComparison.Ordinal) == true:
                            border.Visibility = showText ? Visibility.Collapsed : Visibility.Visible;
                            break;
                    }
                }
            }
        }
    }

    private void NavBorder_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_suppressSizeHandler)
        {
            return;
        }

        _preferences.SetNavigationWidth(e.NewSize.Width);
        UpdateMenuChromeFromWidth(e.NewSize.Width);
    }

    private void UpdateMenuChromeFromWidth(double width)
    {
        const double collapseThreshold = CollapsedNavWidth + 4;
        const double expandThreshold = CollapsedNavWidth + 28;

        if (!_isMenuCollapsed && width <= collapseThreshold)
        {
            SetMenuCollapsed(true, updateWidth: false);
        }
        else if (_isMenuCollapsed && width >= expandThreshold)
        {
            SetMenuCollapsed(false, updateWidth: false);
        }
    }

    private sealed record NavigationEntry(Page Page, string Title, string Subtitle);
}

