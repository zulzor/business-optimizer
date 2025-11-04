using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using System.Threading.Tasks;
using BizOptimizer.App.Models;

namespace BizOptimizer.App.Services;

public sealed class ToastService
{
    private readonly ObservableCollection<ToastMessage> _toasts = new();
    private readonly ReadOnlyObservableCollection<ToastMessage> _readonlyToasts;
    private readonly TimeSpan _lifetime = TimeSpan.FromSeconds(4.5);
    private readonly object _lock = new();

    public ToastService()
    {
        _readonlyToasts = new ReadOnlyObservableCollection<ToastMessage>(_toasts);
    }

    public ReadOnlyObservableCollection<ToastMessage> Toasts => _readonlyToasts;

    public void ShowInfo(string message, string? description = null) => Show(message, description, ToastType.Info);
    public void ShowSuccess(string message, string? description = null) => Show(message, description, ToastType.Success);
    public void ShowWarning(string message, string? description = null) => Show(message, description, ToastType.Warning);
    public void ShowError(string message, string? description = null) => Show(message, description, ToastType.Error);

    private void Show(string message, string? description, ToastType type)
    {
        SolidColorBrush brush = type switch
        {
            ToastType.Success => TryFindBrush("SuccessBrush", Brushes.SeaGreen),
            ToastType.Warning => TryFindBrush("WarningBrush", Brushes.Orange),
            ToastType.Error => Brushes.IndianRed,
            _ => TryFindBrush("InfoBrush", Brushes.SteelBlue),
        };

        var toast = new ToastMessage(message, description, type, brush);

        Application.Current.Dispatcher.Invoke(() =>
        {
            lock (_lock)
            {
                _toasts.Add(toast);
            }
        });

        _ = Task.Run(async () =>
        {
            await Task.Delay(_lifetime);
            Application.Current.Dispatcher.Invoke(() =>
            {
                lock (_lock)
                {
                    _toasts.Remove(toast);
                }
            });
        });
    }

    private static SolidColorBrush TryFindBrush(string key, Brush fallback)
    {
        if (Application.Current != null && Application.Current.TryFindResource(key) is SolidColorBrush brush)
        {
            return brush;
        }

        return ((SolidColorBrush)fallback).Clone();
    }
}
