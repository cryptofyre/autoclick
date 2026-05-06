using System;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using autoclick.Models;
using autoclick.Services;

namespace autoclick.Views;

public sealed partial class ClickerPage : Page
{
    private readonly ClickExecutor _executor = ClickExecutor.Instance;
    private readonly DispatcherQueue _dispatcherQueue;
    private DispatcherTimer? _pickTimer;
    private bool _isPicking;

    private ToggleButton _activeClickType = null!;
    private ToggleButton _activeMouseBtn = null!;
    private bool _isCpsMode;
    private bool _syncingInterval;

    public ClickerPage()
    {
        InitializeComponent();
        NavigationCacheMode = Microsoft.UI.Xaml.Navigation.NavigationCacheMode.Required;
        _dispatcherQueue = DispatcherQueue.GetForCurrentThread();

        _activeClickType = ClickSingle;
        _activeMouseBtn = BtnLeft;
        _isCpsMode = false;

        _executor.StateChanged += OnStateChanged;
        _executor.ClickPerformed += OnClickPerformed;
        _executor.CpsUpdated += OnCpsUpdated;

        Loaded += (_, _) =>
        {
            PinToggle.IsChecked = MainWindow.Current?.IsAlwaysOnTop ?? false;
            UpdateHotkeyHint();
        };
    }

    private double _lastCps;

    private void ClickType_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleButton btn) return;
        SetExclusive(ref _activeClickType, btn, ClickSingle, ClickDouble, ClickHold);

        if (HoldDurationBox != null)
            HoldDurationBox.Visibility = btn == ClickHold ? Visibility.Visible : Visibility.Collapsed;
    }

    private void MouseBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleButton btn) return;
        SetExclusive(ref _activeMouseBtn, btn, BtnLeft, BtnRight, BtnMiddle);
    }

    private static void SetExclusive(ref ToggleButton active, ToggleButton clicked, params ToggleButton[] group)
    {
        if (clicked == active)
        {
            clicked.IsChecked = true;
            return;
        }
        foreach (var b in group)
            b.IsChecked = b == clicked;
        active = clicked;
    }

    private void UnitToggle_Click(object sender, RoutedEventArgs e)
    {
        _syncingInterval = true;
        if (_isCpsMode)
        {
            var cps = IntervalBox.Value;
            _isCpsMode = false;
            UnitToggle.Content = "ms";
            IntervalBox.Minimum = 1;
            IntervalBox.SmallChange = 10;
            IntervalBox.LargeChange = 100;
            IntervalBox.Value = cps > 0 ? Math.Round(1000.0 / cps) : 100;
        }
        else
        {
            var ms = IntervalBox.Value;
            _isCpsMode = true;
            UnitToggle.Content = "cps";
            IntervalBox.Minimum = 0.1;
            IntervalBox.SmallChange = 1;
            IntervalBox.LargeChange = 5;
            IntervalBox.Value = ms >= 1 ? Math.Round(1000.0 / ms, 2) : 10;
        }
        _syncingInterval = false;
    }

    private void IntervalBox_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_syncingInterval) return;
    }

    private int GetIntervalMs()
    {
        if (_isCpsMode)
            return IntervalBox.Value > 0 ? (int)Math.Round(1000.0 / IntervalBox.Value) : 100;
        return (int)IntervalBox.Value;
    }

    private void UseCurrentPositionToggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (PositionPanel == null) return;
        PositionPanel.Visibility = UseCurrentPositionToggle.IsOn
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    private void PickPosition_Click(object sender, RoutedEventArgs e)
    {
        if (_isPicking)
        {
            StopPicking();
            return;
        }

        _isPicking = true;
        PickPositionBtn.Content = "Press F9...";

        _pickTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        _pickTimer.Tick += (_, _) =>
        {
            var (x, y) = MouseService.GetPosition();
            PosXBox.Value = x;
            PosYBox.Value = y;
        };
        _pickTimer.Start();
    }

    internal void LockPosition()
    {
        if (_isPicking) StopPicking();
    }

    private void StopPicking()
    {
        _isPicking = false;
        _pickTimer?.Stop();
        _pickTimer = null;
        PickPositionBtn.Content = "Pick";
    }

    private void StartStop_Click(object sender, RoutedEventArgs e)
    {
        ToggleExecution();
    }

    internal void ToggleExecution()
    {
        if (_executor.State != ExecutorState.Idle)
        {
            _executor.Stop();
            return;
        }

        var action = BuildAction();
        _executor.StartSimple(action, GetIntervalMs());
    }

    private ClickAction BuildAction()
    {
        var clickType = _activeClickType.Tag?.ToString() switch
        {
            "Double" => ClickType.Double,
            "Hold" => ClickType.Hold,
            _ => ClickType.Single
        };

        var button = _activeMouseBtn.Tag?.ToString() switch
        {
            "Right" => MouseButton.Right,
            "Middle" => MouseButton.Middle,
            _ => MouseButton.Left
        };

        return new ClickAction
        {
            Button = button,
            Type = clickType,
            UseCurrentPosition = UseCurrentPositionToggle.IsOn,
            X = (int)PosXBox.Value,
            Y = (int)PosYBox.Value,
            HoldDurationMs = (int)HoldDurationBox.Value
        };
    }

    private void OnStateChanged(ExecutorState state)
    {
        _dispatcherQueue.TryEnqueue(() =>
        {
            switch (state)
            {
                case ExecutorState.Idle:
                    _lastCps = 0;
                    StartStopBtn.Content = "Start";
                    break;
                case ExecutorState.Running:
                    StartStopBtn.Content = "Stop";
                    break;
                case ExecutorState.Paused:
                    StartStopBtn.Content = "Resume";
                    break;
            }
        });
    }

    private void OnClickPerformed(long count)
    {
        _dispatcherQueue.TryEnqueue(() =>
        {
            var label = _executor.State == ExecutorState.Paused ? "Resume" : "Stop";
            StartStopBtn.Content = $"{label}  ·  {count:N0} clicks  ·  {_lastCps:F1} cps";
        });
    }

    private void OnCpsUpdated(double cps)
    {
        _lastCps = cps;
    }

    private void PinToggle_Click(object sender, RoutedEventArgs e)
    {
        MainWindow.Current?.ToggleAlwaysOnTop();
    }

    private void UpdateHotkeyHint()
    {
        var s = App.Settings;
        HotkeyHint.Text = $"{s.StartStopKey} start/stop  ·  {s.PauseKey} pause  ·  {s.EmergencyStopKey} stop";
    }

    private void Page_PointerPressed(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        Focus(FocusState.Programmatic);
    }
}
