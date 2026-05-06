using System;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Conditions;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;

namespace autoclick.Services;

internal sealed class UiAutomationService : IDisposable
{
    public static UiAutomationService Instance { get; } = new();

    private readonly UIA3Automation _automation = new();
    private bool _disposed;

    public AutomationElement? FindElement(string? name, string? automationId, string? controlType)
    {
        var desktop = _automation.GetDesktop();
        var cf = _automation.ConditionFactory;
        ConditionBase condition;

        if (!string.IsNullOrEmpty(automationId))
            condition = cf.ByAutomationId(automationId);
        else if (!string.IsNullOrEmpty(name))
            condition = cf.ByName(name);
        else
            return null;

        return desktop.FindFirstDescendant(condition);
    }

    public AutomationElement? FindElementAtPoint(int x, int y)
    {
        try
        {
            return _automation.FromPoint(new System.Drawing.Point(x, y));
        }
        catch
        {
            return null;
        }
    }

    public bool ElementExists(string? name, string? automationId)
    {
        return FindElement(name, automationId, null) != null;
    }

    public void ClickElement(AutomationElement element)
    {
        element.Click();
    }

    public void InvokeElement(AutomationElement element)
    {
        var invokePattern = element.Patterns.Invoke.PatternOrDefault;
        if (invokePattern != null)
            invokePattern.Invoke();
        else
            element.Click();
    }

    public (string? Name, string? AutomationId, string? ControlType) GetElementInfo(AutomationElement element)
    {
        string? name = null;
        string? automationId = null;
        string? controlType = null;

        try { name = element.Name; } catch { }
        try { automationId = element.AutomationId; } catch { }
        try { controlType = element.ControlType.ToString(); } catch { }

        return (name, automationId, controlType);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _automation.Dispose();
    }
}
