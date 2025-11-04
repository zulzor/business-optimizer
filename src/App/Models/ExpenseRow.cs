using System.ComponentModel;
using System.Runtime.CompilerServices;
using BizOptimizer.Domain.Models;

namespace BizOptimizer.App.Models;

public sealed class ExpenseRow : INotifyPropertyChanged
{
    private DateTime _ts;
    private int _productId;
    private string _productName;
    private decimal _qty;
    private string _unit;
    private decimal _coef;
    private decimal _unitPrice;
    private decimal _total;
    private string _source;

    public ExpenseRow()
    {
        _ts = DateTime.Today;
        _qty = 1m;
        _coef = 1m;
        _unit = string.Empty;
        _productName = string.Empty;
        _source = "desktop";
    }

    public ExpenseRow(Expense expense)
    {
        Id = expense.Id;
        _ts = expense.Ts;
        _productId = expense.ProductId;
        _productName = expense.Product?.Name ?? string.Empty;
        _qty = expense.Qty;
        _unit = expense.Unit;
        _coef = expense.Coef;
        _unitPrice = expense.UnitPrice;
        _total = expense.Total;
        _source = expense.Source;
        Product = expense.Product;
    }

    public int Id { get; set; }

    public DateTime Ts
    {
        get => _ts;
        set => SetField(ref _ts, value);
    }

    public int ProductId
    {
        get => _productId;
        set => SetField(ref _productId, value);
    }

    public string ProductName
    {
        get => _productName;
        set => SetField(ref _productName, value);
    }

    public decimal Qty
    {
        get => _qty;
        set
        {
            if (SetField(ref _qty, value))
            {
                RecalculateTotal();
            }
        }
    }

    public string Unit
    {
        get => _unit;
        set => SetField(ref _unit, value);
    }

    public decimal Coef
    {
        get => _coef;
        set
        {
            if (SetField(ref _coef, value))
            {
                RecalculateTotal();
            }
        }
    }

    public decimal UnitPrice
    {
        get => _unitPrice;
        set
        {
            if (SetField(ref _unitPrice, value))
            {
                RecalculateTotal();
            }
        }
    }

    public decimal Total
    {
        get => _total;
        private set => SetField(ref _total, value);
    }

    public string Source
    {
        get => _source;
        set => SetField(ref _source, value);
    }

    public Product? Product { get; }

    private void RecalculateTotal()
    {
        Total = Qty * UnitPrice * Coef;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}
