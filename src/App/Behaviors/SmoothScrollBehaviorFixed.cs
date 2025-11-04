using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace BizOptimizer.App.Behaviors;

public static class SmoothScrollBehaviorFixed
{
    public static readonly DependencyProperty IsEnabledProperty =
        DependencyProperty.RegisterAttached(
            "IsEnabled",
            typeof(bool),
            typeof(SmoothScrollBehaviorFixed),
            new PropertyMetadata(false, OnIsEnabledChanged));

    public static readonly DependencyProperty ScrollSpeedProperty =
        DependencyProperty.RegisterAttached(
            "ScrollSpeed",
            typeof(double),
            typeof(SmoothScrollBehaviorFixed),
            new PropertyMetadata(48.0));

    public static readonly DependencyProperty AnimationDurationProperty =
        DependencyProperty.RegisterAttached(
            "AnimationDuration",
            typeof(int),
            typeof(SmoothScrollBehaviorFixed),
            new PropertyMetadata(150));

    public static bool GetIsEnabled(DependencyObject obj) => (bool)obj.GetValue(IsEnabledProperty);
    public static void SetIsEnabled(DependencyObject obj, bool value) => obj.SetValue(IsEnabledProperty, value);

    public static double GetScrollSpeed(DependencyObject obj) => (double)obj.GetValue(ScrollSpeedProperty);
    public static void SetScrollSpeed(DependencyObject obj, double value) => obj.SetValue(ScrollSpeedProperty, value);

    public static int GetAnimationDuration(DependencyObject obj) => (int)obj.GetValue(AnimationDurationProperty);
    public static void SetAnimationDuration(DependencyObject obj, int value) => obj.SetValue(AnimationDurationProperty, value);

    private static readonly DependencyProperty ScrollAnimationProperty =
        DependencyProperty.RegisterAttached(
            "ScrollAnimation",
            typeof(DoubleAnimation),
            typeof(SmoothScrollBehaviorFixed));

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ScrollViewer scrollViewer)
        {
            if ((bool)e.NewValue)
            {
                scrollViewer.PreviewMouseWheel += OnPreviewMouseWheel;
                scrollViewer.ScrollChanged += OnScrollChanged;
            }
            else
            {
                scrollViewer.PreviewMouseWheel -= OnPreviewMouseWheel;
                scrollViewer.ScrollChanged -= OnScrollChanged;
            }
        }
    }

    private static void OnScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        // Ensure smooth scrolling is maintained
        if (sender is ScrollViewer scrollViewer)
        {
            scrollViewer.CanContentScroll = false;
        }
    }

    private static void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is ScrollViewer scrollViewer && !e.Handled)
        {
            var scrollSpeed = GetScrollSpeed(scrollViewer);
            var duration = GetAnimationDuration(scrollViewer);
            
            var delta = e.Delta;
            var scrollAmount = delta > 0 ? -scrollSpeed : scrollSpeed;
            
            var currentOffset = scrollViewer.VerticalOffset;
            var targetOffset = Math.Max(0, Math.Min(scrollViewer.ScrollableHeight, currentOffset + scrollAmount));
            
            // Stop any existing animation
            var existingAnimation = (DoubleAnimation)scrollViewer.GetValue(ScrollAnimationProperty);
            if (existingAnimation != null)
            {
                scrollViewer.BeginAnimation(ScrollViewerHelper.VerticalOffsetProperty, null);
            }
            
            // Create smooth animation
            var animation = new DoubleAnimation
            {
                From = currentOffset,
                To = targetOffset,
                Duration = TimeSpan.FromMilliseconds(duration),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.Stop
            };
            
            scrollViewer.SetValue(ScrollAnimationProperty, animation);
            scrollViewer.BeginAnimation(ScrollViewerHelper.VerticalOffsetProperty, animation);
            
            e.Handled = true;
        }
    }
}

public static class ScrollViewerHelper
{
    public static readonly DependencyProperty VerticalOffsetProperty =
        DependencyProperty.RegisterAttached(
            "VerticalOffset",
            typeof(double),
            typeof(ScrollViewerHelper),
            new PropertyMetadata(0.0, OnVerticalOffsetChanged));

    public static double GetVerticalOffset(DependencyObject obj) => (double)obj.GetValue(VerticalOffsetProperty);
    public static void SetVerticalOffset(DependencyObject obj, double value) => obj.SetValue(VerticalOffsetProperty, value);

    private static void OnVerticalOffsetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ScrollViewer scrollViewer)
        {
            scrollViewer.ScrollToVerticalOffset((double)e.NewValue);
        }
    }
}