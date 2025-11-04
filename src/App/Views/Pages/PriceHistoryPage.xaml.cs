using BizOptimizer.App.ViewModels;
using System.Windows;


namespace BizOptimizer.App.Views.Pages;

public partial class PriceHistoryPage : System.Windows.Controls.Page
{
    private readonly PriceHistoryViewModel _viewModel;

    public PriceHistoryPage(PriceHistoryViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        await _viewModel.InitializeAsync();
    }
}


