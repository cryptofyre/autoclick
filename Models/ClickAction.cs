using System.Text.Json.Serialization;

namespace autoclick.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum MouseButton { Left, Right, Middle }

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ClickType { Single, Double, Hold }

public class ClickAction
{
    public int X { get; set; }
    public int Y { get; set; }
    public MouseButton Button { get; set; } = MouseButton.Left;
    public ClickType Type { get; set; } = ClickType.Single;
    public int HoldDurationMs { get; set; } = 100;
    public bool UseCurrentPosition { get; set; } = true;
}
