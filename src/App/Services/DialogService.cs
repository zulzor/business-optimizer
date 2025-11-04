using System.Windows;

namespace BizOptimizer.App.Services;

public sealed class DialogService
{
    public async Task ShowInfoAsync(string title, string message)
    {
        await ShowAsync(title, message, MessageBoxImage.Information);
    }

    public async Task ShowErrorAsync(string title, string message)
    {
        await ShowAsync(title, message, MessageBoxImage.Error);
    }

    public async Task ShowWarningAsync(string title, string message)
    {
        await ShowAsync(title, message, MessageBoxImage.Warning);
    }

    private static Task ShowAsync(string title, string message, MessageBoxImage image)
    {
        if (Application.Current?.Dispatcher is { } dispatcher)
        {
            return dispatcher.InvokeAsync(() =>
            {
                var owner = Application.Current.MainWindow;
                System.Windows.MessageBox.Show(owner ?? new Window(), message, title, System.Windows.MessageBoxButton.OK, image);
            }).Task;
        }

        System.Windows.MessageBox.Show(message, title, System.Windows.MessageBoxButton.OK, image);
        return Task.CompletedTask;
    }
}

