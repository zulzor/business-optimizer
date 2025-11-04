using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using BizOptimizer.App.Models;
using BizOptimizer.App.Resources;
using BizOptimizer.App.ViewModels;
using CommunityToolkit.Mvvm.Input;

namespace BizOptimizer.App.Views.Pages;

public partial class ProductsPage : Page
{
    private readonly ProductsViewModel _viewModel;

    public ProductsPage(ProductsViewModel viewModel)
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

    private void CommitPendingEdits()
    {
        if (ProductsDataGrid is null)
        {
            return;
        }

        ProductsDataGrid.CommitEdit(DataGridEditingUnit.Cell, true);
        ProductsDataGrid.CommitEdit(DataGridEditingUnit.Row, true);
    }

    private async Task ExecuteCommandAsync(ICommand? command)
    {
        if (command is null)
        {
            return;
        }

        CommitPendingEdits();

        if (command is IAsyncRelayCommand asyncCommand)
        {
            await asyncCommand.ExecuteAsync(null);
        }
        else if (command.CanExecute(null))
        {
            command.Execute(null);
        }
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        CommitPendingEdits();

        var newItem = _viewModel.CreateNewProduct();
        _viewModel.Products.Insert(0, newItem);

        if (ProductsDataGrid.Columns.Count > 0)
        {
            ProductsDataGrid.SelectedItem = newItem;
            ProductsDataGrid.ScrollIntoView(newItem);
            ProductsDataGrid.CurrentCell = new DataGridCellInfo(newItem, ProductsDataGrid.Columns[0]);
            ProductsDataGrid.BeginEdit();
        }
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        await ExecuteCommandAsync(_viewModel.RefreshCommand);
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        await DeleteSelectedProductAsync();
    }

    private async Task DeleteSelectedProductAsync()
    {
        if (ProductsDataGrid.SelectedItem is not ProductItem item)
        {
            MessageBox.Show(Strings.ProductsDeleteSelectPrompt, Strings.ProductsDeleteHintTitle,
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        CommitPendingEdits();

        if (item.Id > 0)
        {
            var result = MessageBox.Show(
                string.Format(Strings.ProductsDeleteConfirmFormat, item.Name),
                Strings.ProductsDeleteConfirmTitle,
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }
        }

        await _viewModel.DeleteProductAsync(item);
    }

    private async void ProductsDataGrid_RowEditEnding(object sender, DataGridRowEditEndingEventArgs e)
    {
        if (e.EditAction != DataGridEditAction.Commit)
        {
            return;
        }

        if (e.Row.Item is not ProductItem item)
        {
            return;
        }

        await Dispatcher.InvokeAsync(async () =>
        {
            if (await _viewModel.SaveProductAsync(item))
            {
                var view = CollectionViewSource.GetDefaultView(_viewModel.Products);
                view?.Refresh();

                ProductsDataGrid.SelectedItem = item;
                ProductsDataGrid.ScrollIntoView(item);
            }
        }, DispatcherPriority.Background);
    }
}
