using System;
using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

namespace autoclick.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum BlockType { Click, Delay, Loop, Conditional, UiAutomation }

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ConditionType { ElementExists, ColorMatches }

[JsonDerivedType(typeof(ClickBlock), "click")]
[JsonDerivedType(typeof(DelayBlock), "delay")]
[JsonDerivedType(typeof(LoopBlock), "loop")]
[JsonDerivedType(typeof(ConditionalBlock), "conditional")]
[JsonDerivedType(typeof(UiAutomationBlock), "uiautomation")]
public abstract class ActionBlock
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public abstract BlockType Type { get; }
    public abstract string DisplayName { get; }
    public bool IsEnabled { get; set; } = true;
}

public class ClickBlock : ActionBlock
{
    public override BlockType Type => BlockType.Click;
    public override string DisplayName => UseUiAutomation
        ? $"Click: {TargetElementName ?? "element"}"
        : $"Click: ({Action.X}, {Action.Y}) {Action.Button}";

    public ClickAction Action { get; set; } = new();
    public bool UseUiAutomation { get; set; }
    public string? TargetElementName { get; set; }
    public string? TargetAutomationId { get; set; }
}

public class DelayBlock : ActionBlock
{
    public override BlockType Type => BlockType.Delay;
    public override string DisplayName => $"Wait: {DelayMs}ms";

    public int DelayMs { get; set; } = 500;
}

public class LoopBlock : ActionBlock
{
    public override BlockType Type => BlockType.Loop;
    public override string DisplayName => RepeatCount == 0 ? "Loop: infinite" : $"Loop: {RepeatCount}x";

    public int RepeatCount { get; set; }
    public ObservableCollection<ActionBlock> Children { get; set; } = new();
}

public class ConditionalBlock : ActionBlock
{
    public override BlockType Type => BlockType.Conditional;
    public override string DisplayName => $"If: {Condition}";

    public ConditionType Condition { get; set; } = ConditionType.ElementExists;
    public string? ElementName { get; set; }
    public string? AutomationId { get; set; }
    public int PixelX { get; set; }
    public int PixelY { get; set; }
    public string? ExpectedColor { get; set; }
    public ObservableCollection<ActionBlock> ThenBlocks { get; set; } = new();
    public ObservableCollection<ActionBlock> ElseBlocks { get; set; } = new();
}

public class UiAutomationBlock : ActionBlock
{
    public override BlockType Type => BlockType.UiAutomation;
    public override string DisplayName => $"UIAutomation: {ElementName ?? AutomationId ?? "element"}";

    public string? ElementName { get; set; }
    public string? AutomationId { get; set; }
    public string? ControlType { get; set; }
}
