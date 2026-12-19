using System.ComponentModel;
using System.Diagnostics;
using System.Security;
using AnchorFeeds.Models;

namespace AnchorFeeds.Services;

public sealed class AudioGenerationThrottle
{
    private readonly object _sync = new();
    private readonly Dictionary<Process, ProcessPriorityClass> _processes = [];
    private readonly Dictionary<Thread, ThreadPriority> _cpuThreads = [];
    private TaskCompletionSource _changed = NewSignal();
    private int _activeOperations;
    private bool _throttled;

    public void Update(string mode, bool interfaceVisible)
    {
        var throttled = mode == AppSettings.ThrottleAlways ||
            (mode == AppSettings.ThrottleWhenVisible && interfaceVisible);
        lock (_sync)
        {
            if (_throttled == throttled)
            {
                return;
            }

            _throttled = throttled;
            foreach (var (process, originalPriority) in _processes)
            {
                SetPriority(process, throttled ? LowerPriority(originalPriority) : originalPriority);
            }
            foreach (var (thread, originalPriority) in _cpuThreads)
            {
                SetPriority(thread, throttled && originalPriority > ThreadPriority.BelowNormal
                    ? ThreadPriority.BelowNormal
                    : originalPriority);
            }
            SignalChanged();
        }
    }

    public async Task EnterAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Task changed;
            lock (_sync)
            {
                if (!_throttled || _activeOperations == 0)
                {
                    _activeOperations++;
                    return;
                }
                changed = _changed.Task;
            }
            await changed.WaitAsync(cancellationToken);
        }
    }

    public void Exit()
    {
        lock (_sync)
        {
            _activeOperations--;
            SignalChanged();
        }
    }

    public void Track(Process process)
    {
        lock (_sync)
        {
            try
            {
                if (!process.HasExited)
                {
                    var originalPriority = process.PriorityClass;
                    _processes.Add(process, originalPriority);
                    if (_throttled)
                    {
                        SetPriority(process, LowerPriority(originalPriority));
                    }
                }
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
            {
                DiagnosticLog.Exception("Could not inspect audio generation process priority", ex);
            }
        }
    }

    public void Untrack(Process process)
    {
        lock (_sync)
        {
            _processes.Remove(process);
        }
    }

    public T RunCpuWork<T>(Func<T> action)
    {
        var thread = Thread.CurrentThread;
        lock (_sync)
        {
            try
            {
                var originalPriority = thread.Priority;
                _cpuThreads.Add(thread, originalPriority);
                if (_throttled && originalPriority > ThreadPriority.BelowNormal)
                {
                    SetPriority(thread, ThreadPriority.BelowNormal);
                }
            }
            catch (Exception ex) when (ex is ThreadStateException or SecurityException)
            {
                DiagnosticLog.Exception("Could not inspect background worker thread priority", ex);
            }
        }

        try
        {
            return action();
        }
        finally
        {
            lock (_sync)
            {
                if (_cpuThreads.Remove(thread, out var originalPriority))
                {
                    SetPriority(thread, originalPriority);
                }
            }
        }
    }

    private static void SetPriority(Process process, ProcessPriorityClass priority)
    {
        try
        {
            if (!process.HasExited)
            {
                process.PriorityClass = priority;
            }
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            DiagnosticLog.Exception("Could not adjust audio generation process priority", ex);
        }
    }

    private static ProcessPriorityClass LowerPriority(ProcessPriorityClass originalPriority) =>
        originalPriority is ProcessPriorityClass.Idle or ProcessPriorityClass.BelowNormal
            ? originalPriority
            : ProcessPriorityClass.BelowNormal;

    private static void SetPriority(Thread thread, ThreadPriority priority)
    {
        try
        {
            thread.Priority = priority;
        }
        catch (Exception ex) when (ex is ThreadStateException or SecurityException)
        {
            DiagnosticLog.Exception("Could not adjust background worker thread priority", ex);
        }
    }

    private void SignalChanged()
    {
        var previous = _changed;
        _changed = NewSignal();
        previous.TrySetResult();
    }

    private static TaskCompletionSource NewSignal() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);
}
