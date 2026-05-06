using Microsoft.UI.Xaml;
using autoclick.Models;
using autoclick.Services;

namespace autoclick;

public partial class App : Application
{
    private Window? _window;

    public static AppSettings Settings { get; set; } = new();

    public App()
    {
        InitializeComponent();
        Settings = SettingsService.Load();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = new MainWindow();
        _window.Activate();
    }
}
