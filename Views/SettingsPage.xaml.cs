using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Windows.Storage.Pickers;
using WinRT.Interop;
using autoclick.Services;

namespace autoclick.Views;

public sealed partial class SettingsPage : Page
{
    private Button? _recordingButton;
    private readonly ObservableCollection<string> _profiles = new();

    public SettingsPage()
    {
        InitializeComponent();
        NavigationCacheMode = Microsoft.UI.Xaml.Navigation.NavigationCacheMode.Required;
        ProfilesList.ItemsSource = _profiles;

        LoadCurrentSettings();
        RefreshProfileList();
    }

    private void LoadCurrentSettings()
    {
        var s = App.Settings;
        StartStopKeyBtn.Content = s.StartStopKey.ToString();
        PauseKeyBtn.Content = s.PauseKey.ToString();
        EmergencyStopKeyBtn.Content = s.EmergencyStopKey.ToString();
        PickPositionKeyBtn.Content = s.PickPositionKey.ToString();
        OverlayToggle.IsOn = s.ShowOverlay;
    }

    private void RecordHotkey_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn) return;

        if (_recordingButton != null)
            CancelRecording();

        _recordingButton = btn;
        btn.Content = "Press a key...";
        btn.KeyDown += OnRecordKeyDown;
        btn.Focus(FocusState.Programmatic);
    }

    private void OnRecordKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (sender is not Button btn) return;

        btn.KeyDown -= OnRecordKeyDown;
        var key = e.Key;
        btn.Content = key.ToString();
        _recordingButton = null;
        e.Handled = true;

        var s = App.Settings;
        var tag = btn.Tag?.ToString();
        switch (tag)
        {
            case "StartStop": s.StartStopKey = key; break;
            case "Pause": s.PauseKey = key; break;
            case "EmergencyStop": s.EmergencyStopKey = key; break;
            case "PickPosition": s.PickPositionKey = key; break;
        }

        SettingsService.Save(s);
        MainWindow.Current?.RebindHotkeys();
    }

    private void CancelRecording()
    {
        if (_recordingButton == null) return;
        _recordingButton.KeyDown -= OnRecordKeyDown;
        LoadCurrentSettings();
        _recordingButton = null;
    }

    private void OverlayToggle_Toggled(object sender, RoutedEventArgs e)
    {
        App.Settings.ShowOverlay = OverlayToggle.IsOn;
        OverlayService.Instance.IsEnabled = OverlayToggle.IsOn;
        SettingsService.Save(App.Settings);
    }

    private void RefreshProfileList()
    {
        _profiles.Clear();
        foreach (var name in ProfileService.GetProfileNames())
            _profiles.Add(name);
    }

    private void RefreshProfiles_Click(object sender, RoutedEventArgs e) => RefreshProfileList();

    private void DeleteProfile_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string name })
        {
            ProfileService.Delete(name);
            RefreshProfileList();
        }
    }

    private async void ImportProfile_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileOpenPicker();
        picker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
        picker.FileTypeFilter.Add(".acprofile");
        picker.FileTypeFilter.Add(".json");

        if (MainWindow.Current != null)
            InitializeWithWindow.Initialize(picker, Helpers.WindowHelper.GetHwnd(MainWindow.Current));

        var file = await picker.PickSingleFileAsync();
        if (file != null)
        {
            ProfileService.Import(file.Path);
            RefreshProfileList();
        }
    }
}
