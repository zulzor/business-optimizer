using System.Collections.ObjectModel;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;

namespace BizOptimizer.App.Models;

public sealed partial class PriceHistoryGroup : ObservableObject
{
    public PriceHistoryGroup(int productId, string productName, PriceHistoryItem current, IEnumerable<PriceHistoryItem> previous)
    {
        ProductId = productId;
        ProductName = productName;
        Current = current;
        PreviousEntries = new ObservableCollection<PriceHistoryItem>(previous);
        editorPrice = current.NewPrice;
    }

    public int ProductId { get; }

    public string ProductName { get; }

    public PriceHistoryItem Current { get; }

    public ObservableCollection<PriceHistoryItem> PreviousEntries { get; }

    [ObservableProperty]
    private decimal editorPrice;

    public bool HasHistory => PreviousEntries.Count > 0;
}
