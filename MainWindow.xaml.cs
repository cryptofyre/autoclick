using System;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Windowing;
using Windows.Graphics;
using Windows.UI;
using autoclick.Helpers;
using autoclick.Models;
using autoclick.Services;
using autoclick.Views;

namespace autoclick;

public sealed partial class MainWindow : Window
{
    public new static MainWindow? Current { get; private set; }

    private bool _isAlwaysOnTop;
    private HotkeyService? _hotkeyService;

    public MainWindow()
    {
        Current = this;
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        SetupTitleBarColors();

        AppWindow.Resize(new SizeInt32(420, 640));

        Activated += OnFirstActivated;
        NavView.SelectedItem = NavView.MenuItems[0];

        Closed += OnClosed;

        InitHotkeys();
        InitOverlay();
        ApplyPersistedSettings();
    }

    private void SetupTitleBarColors()
    {
        var titleBar = AppWindow.TitleBar;
        titleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
        titleBar.ButtonBackgroundColor = Colors.Transparent;
        titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
        titleBar.ButtonHoverBackgroundColor = ColorHelper.FromArgb(30, 255, 255, 255);
        titleBar.ButtonPressedBackgroundColor = ColorHelper.FromArgb(20, 255, 255, 255);
        titleBar.ButtonForegroundColor = Colors.White;
        titleBar.ButtonHoverForegroundColor = Colors.White;
    }

    private void OnFirstActivated(object sender, WindowActivatedEventArgs e)
    {
        Activated -= OnFirstActivated;
        var scale = Content.XamlRoot?.RasterizationScale ?? 1.0;
        var rightInset = AppWindow.TitleBar.RightInset;
        CaptionSpacer.Width = new GridLength(rightInset / scale);
    }

    private void ApplyPersistedSettings()
    {
        var s = App.Settings;
        if (s.AlwaysOnTop)
        {
            _isAlwaysOnTop = true;
            WindowHelper.SetAlwaysOnTop(this, true);
        }
        OverlayService.Instance.IsEnabled = s.ShowOverlay;
    }

    public void RebindHotkeys()
    {
        _hotkeyService?.UnregisterAll();
        InitHotkeys();
    }

    private void InitHotkeys()
    {
        _hotkeyService ??= new HotkeyService(this);
        var s = App.Settings;

        _hotkeyService.Register(
            new HotkeyBinding { Key = s.StartStopKey },
            OnStartStopHotkey);

        _hotkeyService.Register(
            new HotkeyBinding { Key = s.PauseKey },
            () => ClickExecutor.Instance.TogglePause());

        _hotkeyService.Register(
            new HotkeyBinding { Key = s.EmergencyStopKey },
            () => ClickExecutor.Instance.Stop());

        _hotkeyService.Register(
            new HotkeyBinding { Key = s.PickPositionKey },
            OnPickPositionHotkey);
    }

    private void OnStartStopHotkey()
    {
        if (ContentFrame.Content is ClickerPage page)
            DispatcherQueue.TryEnqueue(() => page.ToggleExecution());
        else
            ClickExecutor.Instance.Stop();
    }

    private void OnPickPositionHotkey()
    {
        if (ContentFrame.Content is ClickerPage clicker)
            DispatcherQueue.TryEnqueue(() => clicker.LockPosition());
        else if (ContentFrame.Content is SequencePage sequence)
            DispatcherQueue.TryEnqueue(() => sequence.LockPosition());
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is not NavigationViewItem item) return;

        var tag = item.Tag?.ToString();
        var pageType = tag switch
        {
            "clicker" => typeof(ClickerPage),
            "sequences" => typeof(SequencePage),
            "blocks" => typeof(BlockEditorPage),
            "settings" => typeof(SettingsPage),
            _ => typeof(ClickerPage)
        };

        ContentFrame.Navigate(pageType, null, new Microsoft.UI.Xaml.Media.Animation.SlideNavigationTransitionInfo
        {
            Effect = Microsoft.UI.Xaml.Media.Animation.SlideNavigationTransitionEffect.FromRight
        });
    }

    private void NavToggleBtn_Click(object sender, RoutedEventArgs e)
    {
        NavView.IsPaneOpen = !NavView.IsPaneOpen;
    }

    public bool IsAlwaysOnTop => _isAlwaysOnTop;

    public void ToggleAlwaysOnTop()
    {
        _isAlwaysOnTop = !_isAlwaysOnTop;
        WindowHelper.SetAlwaysOnTop(this, _isAlwaysOnTop);
        App.Settings.AlwaysOnTop = _isAlwaysOnTop;
        SettingsService.Save(App.Settings);
    }

    private void InitOverlay()
    {
        ClickExecutor.Instance.StateChanged += state =>
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                if (state == ExecutorState.Running)
                    OverlayService.Instance.Show();
                else if (state == ExecutorState.Idle)
                    OverlayService.Instance.Hide();
            });
        };
    }

    private void OnClosed(object sender, WindowEventArgs e)
    {
        SettingsService.Save(App.Settings);
        OverlayService.Instance.Hide();
        UiAutomationService.Instance.Dispose();
        _hotkeyService?.Dispose();
    }
}
