using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Mass.Game.Launcher.Enums;

namespace Mass.Game.Launcher.Cpp;

public sealed class CppTask
{
    private readonly record struct TaskKey(string Id, CppStep Step);

    private sealed class TaskEntry(Task task, CancellationTokenSource cts)
    {
        private int _waiterCount;

        private CppGame? _sourceGame;

        private bool _progressBound;

        public Task Task { get; } = task;

        public Task AttachCaller(CancellationToken callerToken)
        {
            if (Task.IsCompleted)
            {
                return Task;
            }
            Interlocked.Increment(ref _waiterCount);
            if (!callerToken.CanBeCanceled)
            {
                return Task;
            }
            return WaitAsync(callerToken);
        }

        private async Task WaitAsync(CancellationToken callerToken)
        {
            try
            {
                await Task.WaitAsync(callerToken);
            }
            catch (OperationCanceledException)
            {
                if (Interlocked.Decrement(ref _waiterCount) == 0)
                {
                    await cts.CancelAsync();
                }
                throw;
            }
            finally
            {
                if (!callerToken.IsCancellationRequested)
                {
                    Interlocked.Decrement(ref _waiterCount);
                }
            }
        }

        public void BindProgress(CppGame target, CppStep step)
        {
            if (Task.IsCompleted)
            {
                return;
            }
            if (_sourceGame == null)
            {
                _sourceGame = target;
            }
            else if (!_progressBound)
            {
                _progressBound = true;
                CppGame source = _sourceGame;
                source.GameProgressChanged += Handler;
                Task.ContinueWith((Task _) =>
                {
                    source.GameProgressChanged -= Handler;
                }, TaskScheduler.Default);
            }
            void Handler(CppGame g)
            {
                if (!Task.IsCompleted)
                {
                    if (g.Progress.Step == (int)step)
                    {
                        target.Progress = g.Progress;
                        target.LastPhase = g.LastPhase;
                        target.LastStep = g.LastStep;
                        target.ReportProgress();
                    }
                }
                else
                {
                    _sourceGame.GameProgressChanged -= Handler;
                }
            }
        }
    }

    private readonly ConcurrentDictionary<TaskKey, TaskEntry> _tasks = new();

    public Task CallPrepareGame(CppGame game, CancellationToken cancellationToken = default)
 => Call(string.Empty, CppStep.Game, game, game.PrepareGameAsync, cancellationToken);

    private Task Call(string id, CppStep step, CppGame caller, System.Func<CancellationToken, Task> factory, CancellationToken cancellationToken = default)
    {
        var key = new TaskKey(id, step);
        TaskEntry orAdd = _tasks.GetOrAdd(key, (TaskKey _) =>
        {
            CancellationTokenSource cts = new();
            Task task = factory(cts.Token);
            var result = new TaskEntry(task, cts);
            task.ContinueWith((Task t) =>
            {
                _tasks.TryRemove(key, out TaskEntry? _);
                cts.Dispose();
            }, TaskScheduler.Default);
            return result;
        });
        orAdd.BindProgress(caller, step);
        return orAdd.AttachCaller(cancellationToken);
    }
}
