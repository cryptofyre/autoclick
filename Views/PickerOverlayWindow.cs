using System;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using Windows.System;
using autoclick.Helpers;
using autoclick.Interop;
using autoclick.Models;
using autoclick.Services;

namespace autoclick.Views;

internal sealed class PickerOverlayWindow : Window
{
    private readonly Action<(string? Name, string? AutomationId, string? ControlType)> _callback;
    private readonly DispatcherTimer _timer;
    private readonly TextBlock _infoText;
    private readonly HotkeyService _hotkeyService;
    private int _captureHotkeyId = -1;
    private int _cancelHotkeyId = -1;
    private string? _lastName;
    private string? _lastAutoId;
    private string? _lastControlType;

    public PickerOverlayWindow(Action<(string? Name, string? AutomationId, string? ControlType)> callback)
    {
        _callback = callback;
        Title = "Pick UI Element";

        var presenter = AppWindow.Presenter as OverlappedPresenter;
        if (presenter != null)
        {
            presenter.IsResizable = false;
            presenter.IsMaximizable = false;
            presenter.IsMinimizable = false;
            presenter.SetBorderAndTitleBar(false, false);
        }

        WindowHelper.SetAlwaysOnTop(this, true);
        WindowHelper.DisableRoundedCorners(this);
        AppWindow.Resize(new SizeInt32(360, 110));

        var screenW = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
        AppWindow.Move(new PointInt32((screenW - 360) / 2, 40));

        _infoText = new TextBlock
        {
            Text = "Hover over a UI element...\nPress F10 to capture  |  Escape to cancel",
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
            Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"]
        };

        var root = new Grid
        {
            Padding = new Thickness(16, 12, 16, 12),
            Background = new SolidColorBrush(ColorHelper.FromArgb(230, 32, 32, 32)),
            CornerRadius = new CornerRadius(8)
        };
        root.Children.Add(_infoText);
        Content = root;

        _hotkeyService = new HotkeyService(this);
        _captureHotkeyId = _hotkeyService.Register(
            new HotkeyBinding { Key = VirtualKey.F10 }, OnCapture);
        _cancelHotkeyId = _hotkeyService.Register(
            new HotkeyBinding { Key = VirtualKey.Escape }, OnCancel);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _timer.Tick += OnTick;
        _timer.Start();

        Closed += OnClosed;
    }

    private void OnTick(object? sender, object e)
    {
        var (x, y) = MouseService.GetPosition();
        var element = UiAutomationService.Instance.FindElementAtPoint(x, y);
        if (element != null)
        {
            var info = UiAutomationService.Instance.GetElementInfo(element);
            _lastName = info.Name;
            _lastAutoId = info.AutomationId;
            _lastControlType = info.ControlType;

            _infoText.Text = $"Name: {_lastName ?? "(none)"}\n" +
                             $"AutomationId: {_lastAutoId ?? "(none)"}\n" +
                             $"Type: {_lastControlType ?? "?"}  —  F10 to capture";
        }
    }

    private void OnCapture()
    {
        _timer.Stop();
        _callback((_lastName, _lastAutoId, _lastControlType));
        Close();
    }

    private void OnCancel()
    {
        _timer.Stop();
        Close();
    }

    private void OnClosed(object sender, WindowEventArgs e)
    {
        _timer.Stop();
        _hotkeyService.Dispose();
    }
}
