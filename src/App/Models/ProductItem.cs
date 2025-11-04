using System;
using BizOptimizer.Domain.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BizOptimizer.App.Models;

public sealed class ProductItem : ObservableObject
{
    public ProductItem()
    {
        _updatedAt = DateTime.UtcNow;
    }

    public ProductItem(Product product)
    {
        _id = product.Id;
        _name = product.Name;
        _unit = product.Unit;
        _coef = product.Coef;
        _basePrice = product.BasePrice;
        _supplier = product.Supplier;
        _note = product.Note;
        _updatedAt = product.UpdatedAt;
    }

    private int _id;
    public int Id
    {
        get => _id;
        set => SetProperty(ref _id, value);
    }

    private string _name = string.Empty;
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    private string _unit = string.Empty;
    public string Unit
    {
        get => _unit;
        set => SetProperty(ref _unit, value);
    }

    private decimal _coef = 1.0m;
    public decimal Coef
    {
        get => _coef;
        set => SetProperty(ref _coef, value);
    }

    private decimal _basePrice;
    public decimal BasePrice
    {
        get => _basePrice;
        set => SetProperty(ref _basePrice, value);
    }

    private string? _supplier;
    public string? Supplier
    {
        get => _supplier;
        set => SetProperty(ref _supplier, value);
    }

    private string? _note;
    public string? Note
    {
        get => _note;
        set => SetProperty(ref _note, value);
    }

    private DateTime _updatedAt;
    public DateTime UpdatedAt
    {
        get => _updatedAt;
        set => SetProperty(ref _updatedAt, value);
    }
}
