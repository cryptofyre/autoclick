using autoclick.Controls;

namespace autoclick.Services;

internal sealed class OverlayService
{
    public static OverlayService Instance { get; } = new();

    private StatusOverlay? _overlay;
    public bool IsEnabled { get; set; } = true;

    public void Show()
    {
        if (!IsEnabled || _overlay != null) return;

        _overlay = new StatusOverlay();
        _overlay.Activate();
        _overlay.Closed += (_, _) =>
        {
            _overlay.Detach();
            _overlay = null;
        };
    }

    public void Hide()
    {
        if (_overlay == null) return;
        _overlay.Detach();
        _overlay.Close();
        _overlay = null;
    }
}
