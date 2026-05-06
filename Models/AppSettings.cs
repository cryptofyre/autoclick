using System.Text.Json.Serialization;
using Windows.System;

namespace autoclick.Models;

public class AppSettings
{
    public bool AlwaysOnTop { get; set; }
    public bool ShowOverlay { get; set; } = true;

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public VirtualKey StartStopKey { get; set; } = VirtualKey.F6;
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public VirtualKey PauseKey { get; set; } = VirtualKey.F7;
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public VirtualKey EmergencyStopKey { get; set; } = VirtualKey.F8;
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public VirtualKey PickPositionKey { get; set; } = VirtualKey.F9;
}
