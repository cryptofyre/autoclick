using System;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Windowing;
using Windows.Graphics;
using autoclick.Helpers;
using autoclick.Interop;
using autoclick.Services;
using WinRT.Interop;

namespace autoclick.Controls;

public sealed partial class StatusOverlay : Window
{
    private readonly DispatcherQueue _dispatcherQueue;

    public StatusOverlay()
    {
        InitializeComponent();

        _dispatcherQueue = DispatcherQueue.GetForCurrentThread();

        ExtendsContentIntoTitleBar = true;

        var presenter = AppWindow.Presenter as OverlappedPresenter;
        if (presenter != null)
        {
            presenter.IsResizable = false;
            presenter.IsMaximizable = false;
            presenter.IsMinimizable = false;
            presenter.SetBorderAndTitleBar(false, false);
        }

        AppWindow.Resize(new SizeInt32(280, 82));

        var screenW = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
        AppWindow.Move(new PointInt32(screenW - 300, 20));

        WindowHelper.SetAlwaysOnTop(this, true);
        WindowHelper.DisableRoundedCorners(this);

        ClickExecutor.Instance.StateChanged += OnStateChanged;
        ClickExecutor.Instance.ClickPerformed += OnClickPerformed;
        ClickExecutor.Instance.CpsUpdated += OnCpsUpdated;
    }

    private double _lastCps;

    private void OnStateChanged(ExecutorState state)
    {
        _dispatcherQueue.TryEnqueue(() =>
        {
            switch (state)
            {
                case ExecutorState.Running:
                    ModeText.Text = "Running";
                    StatusDot.Fill = new SolidColorBrush(ColorHelper.FromArgb(255, 76, 175, 80));
                    break;
                case ExecutorState.Paused:
                    ModeText.Text = "Paused";
                    StatusDot.Fill = new SolidColorBrush(ColorHelper.FromArgb(255, 255, 193, 7));
                    break;
                case ExecutorState.Idle:
                    ModeText.Text = "Stopped";
                    StatusDot.Fill = new SolidColorBrush(ColorHelper.FromArgb(255, 150, 150, 150));
                    break;
            }
        });
    }

    private void OnClickPerformed(long count)
    {
        _dispatcherQueue.TryEnqueue(() =>
        {
            CountText.Text = $"{count:N0} clicks · {_lastCps:F1} cps";
        });
    }

    private void OnCpsUpdated(double cps)
    {
        _lastCps = cps;
    }

    public void Detach()
    {
        ClickExecutor.Instance.StateChanged -= OnStateChanged;
        ClickExecutor.Instance.ClickPerformed -= OnClickPerformed;
        ClickExecutor.Instance.CpsUpdated -= OnCpsUpdated;
    }
}
