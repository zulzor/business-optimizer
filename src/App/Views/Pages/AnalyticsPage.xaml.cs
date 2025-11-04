using System.Threading.Tasks;
using System.Windows;
using BizOptimizer.App.ViewModels;

namespace BizOptimizer.App.Views.Pages;

public partial class AnalyticsPage : System.Windows.Controls.Page
{
    private readonly AnalyticsViewModel _viewModel;

    public AnalyticsPage(AnalyticsViewModel viewModel)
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
