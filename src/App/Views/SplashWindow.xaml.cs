using System;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using BizOptimizer.App.Resources;

namespace BizOptimizer.App.Views;

public partial class SplashWindow : Window
{
    private readonly DispatcherTimer _timer;
    private readonly DateTime _startTime;
    private int _progressValue = 0;

    public SplashWindow()
    {
        InitializeComponent();
        _startTime = DateTime.Now;
        
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(50)
        };
        _timer.Tick += Timer_Tick;
        _timer.Start();
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        var elapsed = DateTime.Now - _startTime;
        TimerText.Text = string.Format(CultureInfo.CurrentCulture, Strings.SplashTimerFormat, elapsed.TotalSeconds);
        
        // Animate progress bar
        if (_progressValue < 95)
        {
            _progressValue += 2;
            LoadingProgress.Value = _progressValue;
        }
    }

    public void UpdateStatus(string status)
    {
        Dispatcher.Invoke(() =>
        {
            LoadingText.Text = status;
        });
    }

    public void UpdateProgress(int progress)
    {
        Dispatcher.Invoke(() =>
        {
            _progressValue = progress;
            LoadingProgress.Value = progress;
        });
    }

    public void CompleteLoading()
    {
        Dispatcher.Invoke(() =>
        {
            _timer.Stop();
            LoadingProgress.Value = 100;
            LoadingText.Text = Strings.SplashLoadingComplete;
            
            // Close splash window after a short delay
            Task.Delay(500).ContinueWith(_ =>
            {
                Dispatcher.Invoke(() =>
                {
                    this.Close();
                });
            });
        });
    }

    protected override void OnClosed(EventArgs e)
    {
        _timer?.Stop();
        base.OnClosed(e);
    }
}
