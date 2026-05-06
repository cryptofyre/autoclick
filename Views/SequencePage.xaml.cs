using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using autoclick.Models;
using autoclick.Services;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace autoclick.Views;

public sealed partial class SequencePage : Page
{
    private readonly ClickExecutor _executor = ClickExecutor.Instance;
    private readonly DispatcherQueue _dispatcherQueue;
    private readonly ObservableCollection<ClickAction> _steps = new();
    private bool _isPicking;
    private DispatcherTimer? _pickTimer;
    private int _pendingX, _pendingY;

    public SequencePage()
    {
        InitializeComponent();
        NavigationCacheMode = Microsoft.UI.Xaml.Navigation.NavigationCacheMode.Required;
        _dispatcherQueue = DispatcherQueue.GetForCurrentThread();

        StepsList.ItemsSource = _steps;

        _executor.StateChanged += OnStateChanged;
        _executor.ClickPerformed += OnClickPerformed;

        Loaded += (_, _) =>
        {
            PinToggle.IsChecked = MainWindow.Current?.IsAlwaysOnTop ?? false;
            var s = App.Settings;
            HotkeyHint.Text = $"{s.StartStopKey} start/stop  ·  {s.PauseKey} pause  ·  {s.EmergencyStopKey} stop";
        };
    }

    private void StepsList_ContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        if (args.ItemContainer?.ContentTemplateRoot is Grid grid && args.ItemIndex >= 0 && args.ItemIndex < _steps.Count)
        {
            var action = _steps[args.ItemIndex];
            if (grid.FindName("StepIndex") is TextBlock idx)
                idx.Text = (args.ItemIndex + 1).ToString();
            if (grid.FindName("StepText") is TextBlock txt)
                txt.Text = FormatStep(action);
        }
    }

    private static string FormatStep(ClickAction a)
    {
        var pos = a.UseCurrentPosition ? "Cursor" : $"({a.X}, {a.Y})";
        return $"{pos}  {a.Button} {a.Type}";
    }

    private void AddStep_Click(object sender, RoutedEventArgs e)
    {
        if (_isPicking)
        {
            StopPicking();
            return;
        }

        _isPicking = true;
        AddStepBtn.Content = $"({_pendingX}, {_pendingY}) — {App.Settings.PickPositionKey}";

        _pickTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        _pickTimer.Tick += (_, _) =>
        {
            var (x, y) = MouseService.GetPosition();
            _pendingX = x;
            _pendingY = y;
            AddStepBtn.Content = $"({x}, {y}) — {App.Settings.PickPositionKey}";
        };
        _pickTimer.Start();
    }

    internal void LockPosition()
    {
        if (!_isPicking) return;
        StopPicking();
        _steps.Add(new ClickAction { X = _pendingX, Y = _pendingY, UseCurrentPosition = false });
    }

    private void StopPicking()
    {
        _isPicking = false;
        _pickTimer?.Stop();
        _pickTimer = null;
        AddStepBtn.Content = "+ Position";
    }

    private void AddCursorStep_Click(object sender, RoutedEventArgs e)
    {
        _steps.Add(new ClickAction { UseCurrentPosition = true });
    }

    private void EditStep_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ClickAction action }) return;

        var dialog = new ContentDialog
        {
            Title = "Edit Step",
            PrimaryButtonText = "OK",
            CloseButtonText = "Cancel",
            XamlRoot = XamlRoot
        };

        var panel = new StackPanel { Spacing = 8 };
        var cursorToggle = new ToggleSwitch { Header = "Use cursor position", IsOn = action.UseCurrentPosition };
        var xBox = new NumberBox { Header = "X", Value = action.X, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact };
        var yBox = new NumberBox { Header = "Y", Value = action.Y, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact };
        var btnCombo = new ComboBox { Header = "Button", ItemsSource = new[] { "Left", "Right", "Middle" }, SelectedIndex = (int)action.Button, HorizontalAlignment = HorizontalAlignment.Stretch };
        var typeCombo = new ComboBox { Header = "Click Type", ItemsSource = new[] { "Single", "Double", "Hold" }, SelectedIndex = (int)action.Type, HorizontalAlignment = HorizontalAlignment.Stretch };

        cursorToggle.Toggled += (_, _) =>
        {
            xBox.IsEnabled = !cursorToggle.IsOn;
            yBox.IsEnabled = !cursorToggle.IsOn;
        };
        xBox.IsEnabled = !action.UseCurrentPosition;
        yBox.IsEnabled = !action.UseCurrentPosition;

        panel.Children.Add(cursorToggle);
        panel.Children.Add(xBox);
        panel.Children.Add(yBox);
        panel.Children.Add(btnCombo);
        panel.Children.Add(typeCombo);
        dialog.Content = panel;

        _ = dialog.ShowAsync().AsTask().ContinueWith(t =>
        {
            if (t.Result == ContentDialogResult.Primary)
            {
                _dispatcherQueue.TryEnqueue(() =>
                {
                    action.UseCurrentPosition = cursorToggle.IsOn;
                    action.X = (int)xBox.Value;
                    action.Y = (int)yBox.Value;
                    action.Button = (MouseButton)btnCombo.SelectedIndex;
                    action.Type = (ClickType)typeCombo.SelectedIndex;
                    RefreshList();
                });
            }
        });
    }

    private void DeleteStep_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: ClickAction action })
            _steps.Remove(action);
    }

    private void ClearSteps_Click(object sender, RoutedEventArgs e) => _steps.Clear();

    private void RefreshList()
    {
        var items = _steps.ToList();
        _steps.Clear();
        foreach (var item in items) _steps.Add(item);
    }

    private void StartStop_Click(object sender, RoutedEventArgs e)
    {
        if (_executor.State != ExecutorState.Idle) { _executor.Stop(); return; }
        if (_steps.Count == 0) return;
        _executor.StartSequence(_steps, (int)DelayBox.Value, (int)RepeatBox.Value);
    }

    private void SaveProfile_Click(object sender, RoutedEventArgs e)
    {
        var name = ProfileNameBox.Text?.Trim();
        if (string.IsNullOrEmpty(name)) { ProfileNameBox.Focus(FocusState.Programmatic); return; }

        ProfileService.Save(new Profile
        {
            Name = name,
            Sequence = new ClickSequence
            {
                Name = name,
                Actions = new ObservableCollection<ClickAction>(_steps),
                DelayBetweenActionsMs = (int)DelayBox.Value,
                RepeatCount = (int)RepeatBox.Value
            }
        });
    }

    private async void LoadProfile_Click(object sender, RoutedEventArgs e)
    {
        var names = ProfileService.GetProfileNames();
        if (names.Count == 0) return;

        var combo = new ComboBox { ItemsSource = names, SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch };
        var dialog = new ContentDialog
        {
            Title = "Load Profile",
            Content = combo,
            PrimaryButtonText = "Load",
            CloseButtonText = "Cancel",
            XamlRoot = XamlRoot
        };

        if (await dialog.ShowAsync() == ContentDialogResult.Primary && combo.SelectedItem is string selected)
        {
            var profile = ProfileService.Load(selected);
            if (profile?.Sequence != null)
            {
                _steps.Clear();
                foreach (var a in profile.Sequence.Actions) _steps.Add(a);
                DelayBox.Value = profile.Sequence.DelayBetweenActionsMs;
                RepeatBox.Value = profile.Sequence.RepeatCount;
                ProfileNameBox.Text = profile.Name;
            }
        }
    }

    private async void ExportProfile_Click(object sender, RoutedEventArgs e)
    {
        var name = ProfileNameBox.Text?.Trim();
        if (string.IsNullOrEmpty(name)) { SaveProfile_Click(sender, e); name = ProfileNameBox.Text?.Trim(); }
        if (string.IsNullOrEmpty(name)) return;

        ProfileService.Save(new Profile
        {
            Name = name,
            Sequence = new ClickSequence
            {
                Name = name,
                Actions = new ObservableCollection<ClickAction>(_steps),
                DelayBetweenActionsMs = (int)DelayBox.Value,
                RepeatCount = (int)RepeatBox.Value
            }
        });

        var picker = new FileSavePicker();
        picker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
        picker.FileTypeChoices.Add("autoclick Profile", new List<string> { ".acprofile" });
        picker.SuggestedFileName = name;

        if (MainWindow.Current != null)
            InitializeWithWindow.Initialize(picker, Helpers.WindowHelper.GetHwnd(MainWindow.Current));

        var file = await picker.PickSaveFileAsync();
        if (file != null)
            ProfileService.Export(name, file.Path);
    }

    private void OnStateChanged(ExecutorState state)
    {
        _dispatcherQueue.TryEnqueue(() =>
        {
            switch (state)
            {
                case ExecutorState.Idle:
                    StartStopBtn.Content = "Run Sequence";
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
            StartStopBtn.Content = $"{label}  ·  {count:N0} clicks";
        });
    }

    private void PinToggle_Click(object sender, RoutedEventArgs e)
    {
        MainWindow.Current?.ToggleAlwaysOnTop();
    }

    private void Page_PointerPressed(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        Focus(FocusState.Programmatic);
    }
}
