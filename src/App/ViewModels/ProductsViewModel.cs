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

public partial class ProductsViewModel : ObservableObject
{
    private readonly ProductService _productService;
    private readonly DialogService _dialogService;
    private readonly ToastService _toastService;
    private readonly AppStatusService _statusService;

    private bool _initialized;

    public ProductsViewModel(
        ProductService productService,
        DialogService dialogService,
        ToastService toastService,
        AppStatusService statusService)
    {
        _productService = productService;
        _dialogService = dialogService;
        _toastService = toastService;
        _statusService = statusService;
    }

    public ObservableCollection<ProductItem> Products { get; } = new();

    [ObservableProperty]
    private ProductItem? _selectedProduct;

    [ObservableProperty]
    private bool _isBusy;

    public async Task InitializeAsync()
    {
        if (_initialized)
        {
            return;
        }

        await LoadProductsAsync();
        _initialized = true;
    }

    public ProductItem CreateNewProduct()
    {
        return new ProductItem
        {
            Name = string.Empty,
            Unit = string.Empty,
            Coef = 1m,
            BasePrice = 0m,
            Supplier = string.Empty,
            Note = string.Empty,
            UpdatedAt = DateTime.UtcNow
        };
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        var selectedId = SelectedProduct?.Id;
        await LoadProductsAsync(selectedId);
    }

    public async Task<bool> SaveProductAsync(ProductItem? item)
    {
        if (item is null)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(item.Name))
        {
            await _dialogService.ShowErrorAsync(Strings.CommonValidationTitle, Strings.ProductsValidationNameRequired);
            return false;
        }

        if (string.IsNullOrWhiteSpace(item.Unit))
        {
            await _dialogService.ShowErrorAsync(Strings.CommonValidationTitle, Strings.ProductsValidationUnitRequired);
            return false;
        }

        if (item.BasePrice < 0)
        {
            await _dialogService.ShowErrorAsync(Strings.CommonValidationTitle, Strings.ProductsValidationPricePositive);
            return false;
        }

        if (item.Coef <= 0)
        {
            item.Coef = 1m;
        }

        try
        {
            IsBusy = true;

            var payload = new BizOptimizer.Domain.Models.Product
            {
                Id = item.Id,
                Name = item.Name.Trim(),
                Unit = item.Unit.Trim(),
                Coef = decimal.Round(item.Coef, 4, MidpointRounding.AwayFromZero),
                BasePrice = decimal.Round(item.BasePrice, 2, MidpointRounding.AwayFromZero),
                Supplier = string.IsNullOrWhiteSpace(item.Supplier) ? null : item.Supplier.Trim(),
                Note = string.IsNullOrWhiteSpace(item.Note) ? null : item.Note.Trim(),
                UpdatedAt = DateTime.UtcNow
            };

            var saved = await _productService.UpsertAsync(payload);

            item.Id = saved.Id;
            item.Name = saved.Name;
            item.Unit = saved.Unit;
            item.Coef = saved.Coef;
            item.BasePrice = saved.BasePrice;
            item.Supplier = saved.Supplier;
            item.Note = saved.Note;
            item.UpdatedAt = saved.UpdatedAt;

            _toastService.ShowSuccess(Strings.ProductsToastSaved);
            return true;
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync(Strings.CommonSaveErrorTitle, ex.Message);
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<bool> DeleteProductAsync(ProductItem? item)
    {
        if (item is null)
        {
            return false;
        }

        try
        {
            IsBusy = true;

            if (item.Id > 0)
            {
                await _productService.DeleteAsync(item.Id);
            }

            Products.Remove(item);
            _toastService.ShowInfo(Strings.ProductsToastDeleted);

            if (SelectedProduct == item)
            {
                SelectedProduct = Products.FirstOrDefault();
            }

            return true;
        }
        catch (Exception ex)
        {
            await _dialogService.ShowErrorAsync(Strings.CommonDeleteErrorTitle, ex.Message);
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadProductsAsync(int? selectId = null)
    {
        try
        {
            IsBusy = true;

            var items = await _productService.GetProductsAsync();
            var ordered = items.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase);

            Products.Clear();

            foreach (var product in ordered)
            {
                Products.Add(new ProductItem(product));
            }

            if (selectId.HasValue)
            {
                SelectedProduct = Products.FirstOrDefault(p => p.Id == selectId.Value);
            }
            else
            {
                SelectedProduct = Products.FirstOrDefault();
            }

            _statusService.RecordDataRefresh(DateTime.UtcNow, Strings.StatusSourceProducts);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
