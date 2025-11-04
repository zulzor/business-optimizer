using System.Windows.Media;

namespace BizOptimizer.App.Models;

public enum ToastType
{
    Info,
    Success,
    Warning,
    Error
}

public sealed class ToastMessage
{
    public ToastMessage(string message, string? description, ToastType type, SolidColorBrush indicatorBrush)
    {
        Message = message;
        Description = description;
        Type = type;
        IndicatorBrush = indicatorBrush;
    }

    public string Message { get; }
    public string? Description { get; }
    public ToastType Type { get; }
    public SolidColorBrush IndicatorBrush { get; }
}
