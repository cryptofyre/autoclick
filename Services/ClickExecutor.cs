using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using autoclick.Models;

namespace autoclick.Services;

public enum ExecutorState { Idle, Running, Paused }

internal sealed class ClickExecutor
{
    public static ClickExecutor Instance { get; } = new();

    public ExecutorState State { get; private set; } = ExecutorState.Idle;
    public long ClickCount { get; private set; }
    public double CurrentCps { get; private set; }

    public event Action<ExecutorState>? StateChanged;
    public event Action<long>? ClickPerformed;
    public event Action<double>? CpsUpdated;

    private CancellationTokenSource? _cts;
    private readonly ManualResetEventSlim _pauseGate = new(true);
    private Task? _runTask;
    private readonly Stopwatch _cpsStopwatch = new();
    private long _cpsClickBase;

    public void StartSimple(ClickAction action, int intervalMs)
    {
        if (State != ExecutorState.Idle) return;

        _cts = new CancellationTokenSource();
        ClickCount = 0;
        ResetCps();
        SetState(ExecutorState.Running);

        var ct = _cts.Token;
        _runTask = Task.Run(async () =>
        {
            var cycle = new Stopwatch();
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    _pauseGate.Wait(ct);
                    cycle.Restart();
                    await MouseService.PerformClick(action, ct);
                    RecordClick();
                    await PreciseDelay(intervalMs, cycle, ct);
                }
            }
            catch (OperationCanceledException) { }
            finally
            {
                SetState(ExecutorState.Idle);
            }
        }, ct);
    }

    public void StartSequence(IReadOnlyList<ClickAction> actions, int delayBetweenMs, int repeatCount)
    {
        if (State != ExecutorState.Idle) return;

        _cts = new CancellationTokenSource();
        ClickCount = 0;
        ResetCps();
        SetState(ExecutorState.Running);

        var ct = _cts.Token;
        _runTask = Task.Run(async () =>
        {
            try
            {
                int iteration = 0;
                while (!ct.IsCancellationRequested && (repeatCount == 0 || iteration < repeatCount))
                {
                    var cycle = new Stopwatch();
                    foreach (var action in actions)
                    {
                        _pauseGate.Wait(ct);
                        ct.ThrowIfCancellationRequested();
                        cycle.Restart();
                        await MouseService.PerformClick(action, ct);
                        RecordClick();
                        await PreciseDelay(delayBetweenMs, cycle, ct);
                    }
                    iteration++;
                }
            }
            catch (OperationCanceledException) { }
            finally
            {
                SetState(ExecutorState.Idle);
            }
        }, ct);
    }

    public void Pause()
    {
        if (State != ExecutorState.Running) return;
        _pauseGate.Reset();
        SetState(ExecutorState.Paused);
    }

    public void Resume()
    {
        if (State != ExecutorState.Paused) return;
        _pauseGate.Set();
        SetState(ExecutorState.Running);
    }

    public void TogglePause()
    {
        if (State == ExecutorState.Running)
            Pause();
        else if (State == ExecutorState.Paused)
            Resume();
    }

    public void Stop()
    {
        if (State == ExecutorState.Idle) return;
        _pauseGate.Set();
        _cts?.Cancel();
    }

    public void StartBlocks(IReadOnlyList<ActionBlock> blocks)
    {
        if (State != ExecutorState.Idle) return;

        _cts = new CancellationTokenSource();
        ClickCount = 0;
        ResetCps();
        SetState(ExecutorState.Running);

        var ct = _cts.Token;
        _runTask = Task.Run(async () =>
        {
            try
            {
                await ExecuteBlockList(blocks, ct);
            }
            catch (OperationCanceledException) { }
            finally
            {
                SetState(ExecutorState.Idle);
            }
        }, ct);
    }

    private async Task ExecuteBlockList(IReadOnlyList<ActionBlock> blocks, CancellationToken ct)
    {
        foreach (var block in blocks)
        {
            ct.ThrowIfCancellationRequested();
            _pauseGate.Wait(ct);
            if (!block.IsEnabled) continue;
            await ExecuteBlock(block, ct);
        }
    }

    private async Task ExecuteBlock(ActionBlock block, CancellationToken ct)
    {
        switch (block)
        {
            case ClickBlock click:
                if (click.UseUiAutomation)
                {
                    var uiService = UiAutomationService.Instance;
                    var element = uiService.FindElement(click.TargetElementName, click.TargetAutomationId, null);
                    if (element != null)
                    {
                        uiService.InvokeElement(element);
                        RecordClick();
                    }
                }
                else
                {
                    await MouseService.PerformClick(click.Action, ct);
                    RecordClick();
                }
                break;

            case DelayBlock delay:
                await Task.Delay(delay.DelayMs, ct);
                break;

            case LoopBlock loop:
                int iteration = 0;
                while (!ct.IsCancellationRequested && (loop.RepeatCount == 0 || iteration < loop.RepeatCount))
                {
                    await ExecuteBlockList(loop.Children, ct);
                    iteration++;
                }
                break;

            case ConditionalBlock cond:
                var conditionMet = EvaluateCondition(cond);
                if (conditionMet)
                    await ExecuteBlockList(cond.ThenBlocks, ct);
                else if (cond.ElseBlocks.Count > 0)
                    await ExecuteBlockList(cond.ElseBlocks, ct);
                break;

            case UiAutomationBlock uia:
                var uiaService = UiAutomationService.Instance;
                var uiaElement = uiaService.FindElement(uia.ElementName, uia.AutomationId, uia.ControlType);
                if (uiaElement != null)
                {
                    uiaService.InvokeElement(uiaElement);
                    RecordClick();
                }
                break;
        }
    }

    private static bool EvaluateCondition(ConditionalBlock cond)
    {
        if (cond.Condition == ConditionType.ElementExists)
            return UiAutomationService.Instance.ElementExists(cond.ElementName, cond.AutomationId);
        return false;
    }

    public void Toggle(ClickAction action, int intervalMs)
    {
        if (State == ExecutorState.Idle)
            StartSimple(action, intervalMs);
        else
            Stop();
    }

    private static async Task PreciseDelay(int targetMs, Stopwatch cycleWatch, CancellationToken ct)
    {
        var targetTicks = (long)targetMs * Stopwatch.Frequency / 1000;

        if (targetMs > 30)
        {
            var sleepMs = targetMs - 15 - (int)cycleWatch.ElapsedMilliseconds;
            if (sleepMs > 0)
                await Task.Delay(sleepMs, ct);
        }

        while (cycleWatch.ElapsedTicks < targetTicks)
        {
            if (ct.IsCancellationRequested) return;
            Thread.SpinWait(1);
        }
    }

    private void RecordClick()
    {
        ClickCount++;
        ClickPerformed?.Invoke(ClickCount);
        UpdateCps();
    }

    private void ResetCps()
    {
        CurrentCps = 0;
        _cpsClickBase = 0;
        _cpsStopwatch.Restart();
    }

    private void UpdateCps()
    {
        var elapsed = _cpsStopwatch.Elapsed.TotalSeconds;
        if (elapsed >= 1.0)
        {
            CurrentCps = (ClickCount - _cpsClickBase) / elapsed;
            _cpsClickBase = ClickCount;
            _cpsStopwatch.Restart();
            CpsUpdated?.Invoke(CurrentCps);
        }
    }

    private void SetState(ExecutorState state)
    {
        State = state;
        StateChanged?.Invoke(state);
    }
}
