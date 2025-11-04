using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using BizOptimizer.App.Models;
using BizOptimizer.App.Resources;
using BizOptimizer.App.ViewModels;
using BizOptimizer.Infra.Services;

namespace BizOptimizer.App.Views.Pages;

public partial class ExpensesPage : Page
{
    private readonly ExpensesViewModel _viewModel;

    public ExpensesPage(ExpensesViewModel viewModel)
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
        if (ExpensesDataGrid is null)
        {
            return;
        }

        ExpensesDataGrid.CommitEdit(DataGridEditingUnit.Cell, true);
        ExpensesDataGrid.CommitEdit(DataGridEditingUnit.Row, true);
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        CommitPendingEdits();

        if (_viewModel.Products.Count == 0)
        {
            MessageBox.Show(Strings.ExpensesAddProductPrompt, Strings.CommonHintTitle,
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var firstProduct = _viewModel.Products[0];
        var newRow = new ExpenseRow
        {
            Ts = DateTime.Today,
            ProductId = firstProduct.Id,
            ProductName = firstProduct.Name,
            Unit = firstProduct.Unit,
            Coef = firstProduct.Coef,
            UnitPrice = firstProduct.BasePrice,
            Qty = 1m,
            Source = "desktop"
        };

        _viewModel.Expenses.Insert(0, newRow);
        ExpensesDataGrid.SelectedItem = newRow;
        ExpensesDataGrid.ScrollIntoView(newRow);
        ExpensesDataGrid.CurrentCell = new DataGridCellInfo(newRow, ExpensesDataGrid.Columns[0]);
        ExpensesDataGrid.BeginEdit();
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        CommitPendingEdits();

        if (ExpensesDataGrid.SelectedItem is not ExpenseRow row)
        {
            MessageBox.Show(Strings.ExpensesDeleteSelectPrompt, Strings.CommonHintTitle,
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (row.Id <= 0)
        {
            _viewModel.Expenses.Remove(row);
            return;
        }

        var result = MessageBox.Show(
            string.Format(Strings.ExpensesDeleteConfirmFormat, row.ProductName),
            Strings.CommonConfirmDeleteTitle,
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await _viewModel.DeleteExpenseAsync(row.Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show(string.Format(Strings.ExpensesDeleteErrorFormat, ex.Message), Strings.CommonErrorTitle,
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ProductComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox comboBox && comboBox.SelectedItem is ProductOption selectedProduct)
        {
            if (comboBox.DataContext is ExpenseRow row)
            {
                row.ProductId = selectedProduct.Id;
                row.ProductName = selectedProduct.Name;
                row.Unit = selectedProduct.Unit;
                row.Coef = selectedProduct.Coef;
                row.UnitPrice = selectedProduct.BasePrice;
            }
        }
    }

    private void NumericTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        foreach (var c in e.Text)
        {
            if (!char.IsDigit(c) && c != ',' && c != '.' && c != '-')
            {
                e.Handled = true;
                return;
            }
        }
    }

    private void NumericTextBox_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox textBox)
        {
            textBox.PreviewKeyDown += NumericTextBox_PreviewKeyDown;
        }
    }

    private void NumericTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Space)
        {
            e.Handled = true;
        }
    }

    private async void DataGrid_RowEditEnding(object sender, DataGridRowEditEndingEventArgs e)
    {
        if (e.EditAction != DataGridEditAction.Commit)
        {
            return;
        }

        if (e.Row.Item is not ExpenseRow row)
        {
            return;
        }

        await Dispatcher.InvokeAsync(async () =>
        {
            await SaveExpenseRowAsync(row);

            await Dispatcher.InvokeAsync(() =>
            {
                var view = CollectionViewSource.GetDefaultView(_viewModel.Expenses);
                view?.Refresh();

                ExpensesDataGrid.SelectedItem = row;
                ExpensesDataGrid.ScrollIntoView(row);
            }, DispatcherPriority.Background);
        }, DispatcherPriority.Background);
    }

    private async Task SaveExpenseRowAsync(ExpenseRow row)
    {
        if (row.ProductId <= 0)
        {
            var product = _viewModel.Products.FirstOrDefault(p => p.Name == row.ProductName);
            if (product != null)
            {
                row.ProductId = product.Id;
            }
            else
            {
                MessageBox.Show(Strings.ExpensesSelectProductPrompt, Strings.CommonErrorTitle,
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }

        if (row.Qty <= 0)
        {
            MessageBox.Show(Strings.ExpensesQtyMustBePositive, Strings.CommonErrorTitle,
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (row.Coef <= 0)
        {
            row.Coef = 1m;
        }

        try
        {
            var input = new ExpenseInput(
                row.Id > 0 ? row.Id : null,
                row.Ts,
                row.ProductId,
                row.Qty,
                row.Coef,
                row.UnitPrice,
                row.Source);

            var savedExpense = await _viewModel.SaveExpenseAsync(input);

            if (savedExpense != null)
            {
                row.Id = savedExpense.Id;
                row.Ts = savedExpense.Ts;
                row.ProductId = savedExpense.ProductId;
                row.ProductName = savedExpense.Product?.Name ?? row.ProductName;
                row.Qty = savedExpense.Qty;
                row.Unit = savedExpense.Unit;
                row.Coef = savedExpense.Coef;
                row.UnitPrice = savedExpense.UnitPrice;
            }
        }
        catch (Exception ex)
        {
            var details = new StringBuilder();
            details.AppendLine(string.Format(Strings.ExpensesSaveErrorPrefix, ex.Message));

            var inner = ex.InnerException;
            while (inner is not null)
            {
                details.AppendLine($"Inner: {inner.GetType().Name}: {inner.Message}");
                inner = inner.InnerException;
            }

            details.AppendLine($"ProductId: {row.ProductId}");
            details.AppendLine($"ProductName: {row.ProductName}");
            details.AppendLine($"Qty: {row.Qty}");
            details.AppendLine($"Coef: {row.Coef}");
            details.AppendLine($"UnitPrice: {row.UnitPrice}");

            MessageBox.Show($"{details}{Environment.NewLine}{Environment.NewLine}{Strings.ExpensesSaveErrorAdvice}", Strings.ExpensesSaveErrorTitle,
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ExpensesDataGrid_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete && ExpensesDataGrid.SelectedItem is ExpenseRow row)
        {
            DeleteButton_Click(sender, e);
            e.Handled = true;
        }
    }
}
