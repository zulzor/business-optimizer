using BizOptimizer.App.ViewModels;
using System.Windows;


namespace BizOptimizer.App.Views.Pages;

public partial class SettingsPage : System.Windows.Controls.Page
{
    private readonly SettingsViewModel _viewModel;

    public SettingsPage(SettingsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
    }
}


