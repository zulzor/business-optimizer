using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace BizOptimizer.App.Behaviors;

public static class ResizablePanelBehavior
{
    public static readonly DependencyProperty IsEnabledProperty =
        DependencyProperty.RegisterAttached(
            "IsEnabled",
            typeof(bool),
            typeof(ResizablePanelBehavior),
            new PropertyMetadata(false, OnIsEnabledChanged));

    public static readonly DependencyProperty MinWidthProperty =
        DependencyProperty.RegisterAttached(
            "MinWidth",
            typeof(double),
            typeof(ResizablePanelBehavior),
            new PropertyMetadata(200.0));

    public static readonly DependencyProperty MaxWidthProperty =
        DependencyProperty.RegisterAttached(
            "MaxWidth",
            typeof(double),
            typeof(ResizablePanelBehavior),
            new PropertyMetadata(400.0));

    public static readonly DependencyProperty CollapsedWidthProperty =
        DependencyProperty.RegisterAttached(
            "CollapsedWidth",
            typeof(double),
            typeof(ResizablePanelBehavior),
            new PropertyMetadata(60.0));

    public static readonly DependencyProperty TargetColumnIndexProperty =
        DependencyProperty.RegisterAttached(
            "TargetColumnIndex",
            typeof(int),
            typeof(ResizablePanelBehavior),
            new PropertyMetadata(-1));

    public static bool GetIsEnabled(DependencyObject obj) => (bool)obj.GetValue(IsEnabledProperty);
    public static void SetIsEnabled(DependencyObject obj, bool value) => obj.SetValue(IsEnabledProperty, value);

    public static double GetMinWidth(DependencyObject obj) => (double)obj.GetValue(MinWidthProperty);
    public static void SetMinWidth(DependencyObject obj, double value) => obj.SetValue(MinWidthProperty, value);

    public static double GetMaxWidth(DependencyObject obj) => (double)obj.GetValue(MaxWidthProperty);
    public static void SetMaxWidth(DependencyObject obj, double value) => obj.SetValue(MaxWidthProperty, value);

    public static double GetCollapsedWidth(DependencyObject obj) => (double)obj.GetValue(CollapsedWidthProperty);
    public static void SetCollapsedWidth(DependencyObject obj, double value) => obj.SetValue(CollapsedWidthProperty, value);

    public static int GetTargetColumnIndex(DependencyObject obj) => (int)obj.GetValue(TargetColumnIndexProperty);
    public static void SetTargetColumnIndex(DependencyObject obj, int value) => obj.SetValue(TargetColumnIndexProperty, value);

    private static bool _isDragging = false;
    private static Point _startPoint;
    private static double _startWidth;
    private static readonly Dictionary<FrameworkElement, EventHandler> ActiveAnimations = new();

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement element)
        {
            if ((bool)e.NewValue)
            {
                element.MouseMove += OnMouseMove;
                element.MouseLeftButtonDown += OnMouseLeftButtonDown;
                element.MouseLeftButtonUp += OnMouseLeftButtonUp;
                element.MouseLeave += OnMouseLeave;
                element.Cursor = Cursors.SizeWE;
            }
            else
            {
                element.MouseMove -= OnMouseMove;
                element.MouseLeftButtonDown -= OnMouseLeftButtonDown;
                element.MouseLeftButtonUp -= OnMouseLeftButtonUp;
                element.MouseLeave -= OnMouseLeave;
                element.Cursor = Cursors.Arrow;
            }
        }
    }

    private static void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement element)
        {
            _isDragging = true;
            _startPoint = e.GetPosition(element);
            _startWidth = GetColumnWidth(element);
            element.CaptureMouse();
            e.Handled = true;
        }
    }

    private static void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement element && _isDragging)
        {
            _isDragging = false;
            element.ReleaseMouseCapture();
            
            CancelAnimation(element);

            var currentWidth = GetColumnWidth(element);
            var collapsedWidth = GetCollapsedWidth(element);
            var minWidth = GetMinWidth(element);
            
            if (currentWidth < minWidth * 0.7)
            {
                AnimateToWidth(element, collapsedWidth);
            }
            else if (currentWidth < minWidth)
            {
                AnimateToWidth(element, minWidth);
            }
        }
    }

    private static void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (sender is FrameworkElement element && _isDragging && e.LeftButton == MouseButtonState.Pressed)
        {
            var currentPoint = e.GetPosition(element);
            var deltaX = currentPoint.X - _startPoint.X;
            var newWidth = Math.Max(0, _startWidth + deltaX);
            
            var minWidth = GetMinWidth(element);
            var maxWidth = GetMaxWidth(element);
            var collapsedWidth = GetCollapsedWidth(element);
            
            // Allow dragging to collapsed state
            if (newWidth < minWidth * 0.5)
            {
                newWidth = collapsedWidth;
            }
            else if (newWidth < minWidth)
            {
                newWidth = minWidth;
            }
            else if (newWidth > maxWidth)
            {
                newWidth = maxWidth;
            }
            
            CancelAnimation(element);
            SetColumnWidth(element, newWidth);
        }
    }

    private static void OnMouseLeave(object sender, MouseEventArgs e)
    {
        if (_isDragging && sender is FrameworkElement element)
        {
            _isDragging = false;
            element.ReleaseMouseCapture();
        }
    }

    private static double GetColumnWidth(FrameworkElement element)
    {
        return TryGetTargetColumn(element, out var column)
            ? column.Width.Value
            : element.ActualWidth;
    }

    private static void SetColumnWidth(FrameworkElement element, double width)
    {
        if (TryGetTargetColumn(element, out var column))
        {
            column.Width = new GridLength(width);
        }
    }

    private static void AnimateToWidth(FrameworkElement element, double targetWidth)
    {
        if (!TryGetTargetColumn(element, out var column))
        {
            return;
        }

        CancelAnimation(element);

        var startWidth = column.Width.Value;
        if (Math.Abs(startWidth - targetWidth) < 0.5)
        {
            column.Width = new GridLength(targetWidth);
            return;
        }

        var duration = TimeSpan.FromMilliseconds(260);
        var startTime = DateTime.UtcNow;

        EventHandler? handler = null;
        handler = (_, _) =>
        {
            var elapsed = DateTime.UtcNow - startTime;
            var progress = Math.Min(1d, elapsed.TotalMilliseconds / duration.TotalMilliseconds);
            var eased = EaseOutCubic(progress);
            var value = startWidth + (targetWidth - startWidth) * eased;
            column.Width = new GridLength(value);

            if (progress >= 1d)
            {
                CancelAnimation(element);
                column.Width = new GridLength(targetWidth);
            }
        };

        ActiveAnimations[element] = handler;
        CompositionTarget.Rendering += handler;
    }

    private static bool TryGetTargetColumn(FrameworkElement element, out ColumnDefinition column)
    {
        column = null!;
        if (element.Parent is not Grid grid)
        {
            return false;
        }

        var targetIndex = GetTargetColumnIndex(element);
        if (targetIndex < 0)
        {
            targetIndex = Grid.GetColumn(element);
        }

        if (targetIndex < 0 || targetIndex >= grid.ColumnDefinitions.Count)
        {
            return false;
        }

        column = grid.ColumnDefinitions[targetIndex];
        return true;
    }

    private static void CancelAnimation(FrameworkElement element)
    {
        if (ActiveAnimations.TryGetValue(element, out var handler))
        {
            CompositionTarget.Rendering -= handler;
            ActiveAnimations.Remove(element);
        }
    }

    private static double EaseOutCubic(double t)
    {
        var oneMinusT = 1d - t;
        return 1d - oneMinusT * oneMinusT * oneMinusT;
    }
}
