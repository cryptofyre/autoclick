using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using autoclick.Models;
using autoclick.Services;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace autoclick.Views;

public sealed partial class BlockEditorPage : Page
{
    private readonly ClickExecutor _executor = ClickExecutor.Instance;
    private readonly DispatcherQueue _dispatcherQueue;
    private readonly ObservableCollection<ActionBlock> _blocks = new();

    public BlockEditorPage()
    {
        InitializeComponent();
        NavigationCacheMode = Microsoft.UI.Xaml.Navigation.NavigationCacheMode.Required;
        _dispatcherQueue = DispatcherQueue.GetForCurrentThread();

        BlockList.ItemsSource = _blocks;

        _executor.StateChanged += OnStateChanged;
        _executor.ClickPerformed += OnClickPerformed;

        Loaded += (_, _) =>
        {
            PinToggle.IsChecked = MainWindow.Current?.IsAlwaysOnTop ?? false;
            var s = App.Settings;
            HotkeyHint.Text = $"{s.StartStopKey} start/stop  ·  {s.PauseKey} pause  ·  {s.EmergencyStopKey} stop";
        };
    }

    private void BlockList_ContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        if (args.ItemContainer?.ContentTemplateRoot is Grid grid && args.ItemIndex >= 0 && args.ItemIndex < _blocks.Count)
        {
            var block = _blocks[args.ItemIndex];
            if (grid.FindName("BlockColor") is Border bar)
                bar.Background = GetBlockBrush(block.Type);
            if (grid.FindName("BlockIcon") is TextBlock icon)
                icon.Text = GetBlockIcon(block.Type);
            if (grid.FindName("BlockLabel") is TextBlock label)
                label.Text = block.DisplayName;
        }
    }

    private void AddClick_Click(object sender, RoutedEventArgs e)
    {
        var (x, y) = MouseService.GetPosition();
        _blocks.Add(new ClickBlock
        {
            Action = new ClickAction { X = x, Y = y, UseCurrentPosition = false }
        });
    }

    private void AddDelay_Click(object sender, RoutedEventArgs e)
        => _blocks.Add(new DelayBlock { DelayMs = 500 });

    private void AddLoop_Click(object sender, RoutedEventArgs e)
        => _blocks.Add(new LoopBlock { RepeatCount = 3 });

    private void AddConditional_Click(object sender, RoutedEventArgs e)
        => _blocks.Add(new ConditionalBlock());

    private void AddUia_Click(object sender, RoutedEventArgs e)
    {
        ShowUiaPicker(element =>
        {
            _blocks.Add(new UiAutomationBlock
            {
                ElementName = element.Name,
                AutomationId = element.AutomationId,
                ControlType = element.ControlType
            });
        });
    }

    private void ClearBlocks_Click(object sender, RoutedEventArgs e) => _blocks.Clear();

    private void EditBlock_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ActionBlock block }) return;

        var dialog = new ContentDialog
        {
            Title = $"Edit {block.Type}",
            PrimaryButtonText = "OK",
            CloseButtonText = "Cancel",
            XamlRoot = XamlRoot
        };

        var panel = new StackPanel { Spacing = 8 };

        switch (block)
        {
            case ClickBlock click:
                BuildClickEditor(panel, click, dialog);
                return;
            case DelayBlock delay:
                BuildDelayEditor(panel, delay, dialog);
                return;
            case LoopBlock loop:
                BuildLoopEditor(panel, loop, dialog);
                return;
            case ConditionalBlock cond:
                BuildConditionalEditor(panel, cond, dialog);
                return;
            case UiAutomationBlock uia:
                BuildUiaEditor(panel, uia, dialog);
                return;
        }
    }

    private void BuildClickEditor(StackPanel panel, ClickBlock click, ContentDialog dialog)
    {
        var uiaToggle = new ToggleSwitch { Header = "Use UIAutomation", IsOn = click.UseUiAutomation };
        var xBox = new NumberBox { Header = "X", Value = click.Action.X, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact };
        var yBox = new NumberBox { Header = "Y", Value = click.Action.Y, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact };
        var nameBox = new TextBox { Header = "Element Name", Text = click.TargetElementName ?? "", PlaceholderText = "Button name..." };
        var aidBox = new TextBox { Header = "Automation ID", Text = click.TargetAutomationId ?? "", PlaceholderText = "Optional" };
        var pickBtn = new Button { Content = "Pick Element...", HorizontalAlignment = HorizontalAlignment.Stretch };
        var btnCombo = new ComboBox { Header = "Button", ItemsSource = new[] { "Left", "Right", "Middle" }, SelectedIndex = (int)click.Action.Button, HorizontalAlignment = HorizontalAlignment.Stretch };
        var typeCombo = new ComboBox { Header = "Click Type", ItemsSource = new[] { "Single", "Double", "Hold" }, SelectedIndex = (int)click.Action.Type, HorizontalAlignment = HorizontalAlignment.Stretch };

        var coordPanel = new StackPanel { Spacing = 8, Visibility = click.UseUiAutomation ? Visibility.Collapsed : Visibility.Visible };
        coordPanel.Children.Add(xBox);
        coordPanel.Children.Add(yBox);

        var uiaPanel = new StackPanel { Spacing = 8, Visibility = click.UseUiAutomation ? Visibility.Visible : Visibility.Collapsed };
        uiaPanel.Children.Add(nameBox);
        uiaPanel.Children.Add(aidBox);
        uiaPanel.Children.Add(pickBtn);

        uiaToggle.Toggled += (_, _) =>
        {
            coordPanel.Visibility = uiaToggle.IsOn ? Visibility.Collapsed : Visibility.Visible;
            uiaPanel.Visibility = uiaToggle.IsOn ? Visibility.Visible : Visibility.Collapsed;
        };

        pickBtn.Click += (_, _) =>
        {
            dialog.Hide();
            ShowUiaPicker(info =>
            {
                click.UseUiAutomation = true;
                click.TargetElementName = info.Name;
                click.TargetAutomationId = info.AutomationId;
                RefreshList();
            });
        };

        panel.Children.Add(uiaToggle);
        panel.Children.Add(coordPanel);
        panel.Children.Add(uiaPanel);
        panel.Children.Add(btnCombo);
        panel.Children.Add(typeCombo);
        dialog.Content = panel;

        _ = dialog.ShowAsync().AsTask().ContinueWith(t =>
        {
            if (t.Result == ContentDialogResult.Primary)
            {
                _dispatcherQueue.TryEnqueue(() =>
                {
                    click.UseUiAutomation = uiaToggle.IsOn;
                    click.Action.X = (int)xBox.Value;
                    click.Action.Y = (int)yBox.Value;
                    click.Action.Button = (MouseButton)btnCombo.SelectedIndex;
                    click.Action.Type = (ClickType)typeCombo.SelectedIndex;
                    click.TargetElementName = nameBox.Text;
                    click.TargetAutomationId = aidBox.Text;
                    RefreshList();
                });
            }
        });
    }

    private void BuildDelayEditor(StackPanel panel, DelayBlock delay, ContentDialog dialog)
    {
        var delayBox = new NumberBox { Header = "Delay (ms)", Value = delay.DelayMs, Minimum = 1, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact };
        panel.Children.Add(delayBox);
        dialog.Content = panel;
        _ = dialog.ShowAsync().AsTask().ContinueWith(t =>
        {
            if (t.Result == ContentDialogResult.Primary)
                _dispatcherQueue.TryEnqueue(() => { delay.DelayMs = (int)delayBox.Value; RefreshList(); });
        });
    }

    private void BuildLoopEditor(StackPanel panel, LoopBlock loop, ContentDialog dialog)
    {
        var repeatBox = new NumberBox { Header = "Repeat (0 = infinite)", Value = loop.RepeatCount, Minimum = 0, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact };
        panel.Children.Add(repeatBox);
        dialog.Content = panel;
        _ = dialog.ShowAsync().AsTask().ContinueWith(t =>
        {
            if (t.Result == ContentDialogResult.Primary)
                _dispatcherQueue.TryEnqueue(() => { loop.RepeatCount = (int)repeatBox.Value; RefreshList(); });
        });
    }

    private void BuildConditionalEditor(StackPanel panel, ConditionalBlock cond, ContentDialog dialog)
    {
        var condCombo = new ComboBox { Header = "Condition", ItemsSource = new[] { "Element Exists", "Color Matches" }, SelectedIndex = (int)cond.Condition, HorizontalAlignment = HorizontalAlignment.Stretch };
        var nameBox = new TextBox { Header = "Element Name", Text = cond.ElementName ?? "" };
        var aidBox = new TextBox { Header = "Automation ID", Text = cond.AutomationId ?? "" };
        var pickBtn = new Button { Content = "Pick Element...", HorizontalAlignment = HorizontalAlignment.Stretch };

        pickBtn.Click += (_, _) =>
        {
            dialog.Hide();
            ShowUiaPicker(info =>
            {
                cond.ElementName = info.Name;
                cond.AutomationId = info.AutomationId;
                RefreshList();
            });
        };

        panel.Children.Add(condCombo);
        panel.Children.Add(nameBox);
        panel.Children.Add(aidBox);
        panel.Children.Add(pickBtn);
        dialog.Content = panel;

        _ = dialog.ShowAsync().AsTask().ContinueWith(t =>
        {
            if (t.Result == ContentDialogResult.Primary)
            {
                _dispatcherQueue.TryEnqueue(() =>
                {
                    cond.Condition = (ConditionType)condCombo.SelectedIndex;
                    cond.ElementName = nameBox.Text;
                    cond.AutomationId = aidBox.Text;
                    RefreshList();
                });
            }
        });
    }

    private void BuildUiaEditor(StackPanel panel, UiAutomationBlock uia, ContentDialog dialog)
    {
        var nameBox = new TextBox { Header = "Element Name", Text = uia.ElementName ?? "" };
        var aidBox = new TextBox { Header = "Automation ID", Text = uia.AutomationId ?? "" };
        var typeBox = new TextBox { Header = "Control Type", Text = uia.ControlType ?? "" };
        var pickBtn = new Button { Content = "Pick Element...", HorizontalAlignment = HorizontalAlignment.Stretch };

        pickBtn.Click += (_, _) =>
        {
            dialog.Hide();
            ShowUiaPicker(info =>
            {
                uia.ElementName = info.Name;
                uia.AutomationId = info.AutomationId;
                uia.ControlType = info.ControlType;
                RefreshList();
            });
        };

        panel.Children.Add(nameBox);
        panel.Children.Add(aidBox);
        panel.Children.Add(typeBox);
        panel.Children.Add(pickBtn);
        dialog.Content = panel;

        _ = dialog.ShowAsync().AsTask().ContinueWith(t =>
        {
            if (t.Result == ContentDialogResult.Primary)
            {
                _dispatcherQueue.TryEnqueue(() =>
                {
                    uia.ElementName = nameBox.Text;
                    uia.AutomationId = aidBox.Text;
                    uia.ControlType = typeBox.Text;
                    RefreshList();
                });
            }
        });
    }

    private void ShowUiaPicker(Action<(string? Name, string? AutomationId, string? ControlType)> callback)
    {
        var pickerWindow = new PickerOverlayWindow(info =>
        {
            _dispatcherQueue.TryEnqueue(() => callback(info));
        });
        pickerWindow.Activate();
    }

    private void DeleteBlock_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: ActionBlock block })
            _blocks.Remove(block);
    }

    private void RunStop_Click(object sender, RoutedEventArgs e)
    {
        if (_executor.State != ExecutorState.Idle) { _executor.Stop(); return; }
        if (_blocks.Count == 0) return;
        _executor.StartBlocks(_blocks);
    }

    private void RefreshList()
    {
        var items = _blocks.ToList();
        _blocks.Clear();
        foreach (var b in items) _blocks.Add(b);
    }

    private void SaveProfile_Click(object sender, RoutedEventArgs e)
    {
        var name = ProfileNameBox.Text?.Trim();
        if (string.IsNullOrEmpty(name)) { ProfileNameBox.Focus(FocusState.Programmatic); return; }

        var profile = new Profile
        {
            Name = name,
            Blocks = _blocks.ToList()
        };
        ProfileService.Save(profile);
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
            if (profile?.Blocks != null)
            {
                _blocks.Clear();
                foreach (var b in profile.Blocks) _blocks.Add(b);
                ProfileNameBox.Text = profile.Name;
            }
        }
    }

    private async void ExportProfile_Click(object sender, RoutedEventArgs e)
    {
        var name = ProfileNameBox.Text?.Trim();
        if (string.IsNullOrEmpty(name)) { SaveProfile_Click(sender, e); name = ProfileNameBox.Text?.Trim(); }
        if (string.IsNullOrEmpty(name)) return;

        ProfileService.Save(new Profile { Name = name, Blocks = _blocks.ToList() });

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

    private static SolidColorBrush GetBlockBrush(BlockType type) => type switch
    {
        BlockType.Click => new SolidColorBrush(ColorHelper.FromArgb(255, 91, 155, 213)),
        BlockType.Delay => new SolidColorBrush(ColorHelper.FromArgb(255, 247, 169, 75)),
        BlockType.Loop => new SolidColorBrush(ColorHelper.FromArgb(255, 76, 175, 80)),
        BlockType.Conditional => new SolidColorBrush(ColorHelper.FromArgb(255, 171, 71, 188)),
        BlockType.UiAutomation => new SolidColorBrush(ColorHelper.FromArgb(255, 38, 166, 154)),
        _ => new SolidColorBrush(Colors.Gray)
    };

    private static string GetBlockIcon(BlockType type) => type switch
    {
        BlockType.Click => "",
        BlockType.Delay => "",
        BlockType.Loop => "",
        BlockType.Conditional => "",
        BlockType.UiAutomation => "",
        _ => "?"
    };

    private void OnStateChanged(ExecutorState state)
    {
        _dispatcherQueue.TryEnqueue(() =>
        {
            switch (state)
            {
                case ExecutorState.Idle:
                    RunStopBtn.Content = "Run";
                    break;
                case ExecutorState.Running:
                    RunStopBtn.Content = "Stop";
                    break;
                case ExecutorState.Paused:
                    RunStopBtn.Content = "Resume";
                    break;
            }
        });
    }

    private void OnClickPerformed(long count)
    {
        _dispatcherQueue.TryEnqueue(() =>
        {
            var label = _executor.State == ExecutorState.Paused ? "Resume" : "Stop";
            RunStopBtn.Content = $"{label}  ·  {count:N0} clicks";
        });
    }

    private void PinToggle_Click(object sender, RoutedEventArgs e)
    {
        MainWindow.Current?.ToggleAlwaysOnTop();
    }
}
