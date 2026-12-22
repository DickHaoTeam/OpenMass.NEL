using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Mass.Domain.Desktop.ValueObjects;

namespace Matrix.Core.Java;

public sealed class ShadowJavaTask
{
    private readonly ConcurrentDictionary<TaskKey, TaskEntry> _tasks = new();

    public Task CallPrepareAuthDll(ShadowJavaGame game, CancellationToken cancellationToken = default) => Call(
        EnumGameVersion.None, EnumGameType.NetGame, ShadowJavaStep.AuthDll, game, game.PrepareAuthDllAsync,
        cancellationToken);

    public Task CallPrepareJre(ShadowJavaGame game, CancellationToken cancellationToken = default) => Call(
        EnumGameVersion.None, EnumGameType.NetGame, ShadowJavaStep.Java, game, game.PrepareJreAsync, cancellationToken);

    public Task CallPrepareBaseVersion(ShadowJavaGame game, CancellationToken cancellationToken = default) => Call(
        game.Version > EnumGameVersion.V_1_20 ? EnumGameVersion.V_1_20_6 : EnumGameVersion.None, EnumGameType.NetGame,
        ShadowJavaStep.BaseVersion, game, game.PrepareBaseVersionAsync, cancellationToken);

    public Task CallPrepareVersion(ShadowJavaGame game, CancellationToken cancellationToken = default) => Call(
        game.Version, EnumGameType.NetGame, ShadowJavaStep.GameVersion, game, game.PrepareVersionAsync,
        cancellationToken);

    public Task CallPrepareComponents(ShadowJavaGame game, CancellationToken cancellationToken = default)
        => Call(game.Version, game.Type, ShadowJavaStep.Components, game, game.PrepareComponentsAsync,
            cancellationToken);

    public Task CallPrepareServerResource(ShadowJavaGame game, CancellationToken cancellationToken = default) => Call(
        game.Version, game.Type, ShadowJavaStep.ServerResource, game, game.PrepareServerResourceAsync,
        cancellationToken);

    private Task Call(EnumGameVersion version, EnumGameType type, ShadowJavaStep step, ShadowJavaGame caller,
        Func<CancellationToken, Task> factory, CancellationToken cancellationToken = default)
    {
        var key = new TaskKey(version, type, step);
        var orAdd = _tasks.GetOrAdd(key, taskKey =>
        {
            CancellationTokenSource cts = new();
            var task = factory(cts.Token);
            var result = new TaskEntry(task, cts);
            task.ContinueWith(completed =>
            {
                _tasks.TryRemove(taskKey, out _);
                cts.Dispose();
            }, TaskScheduler.Default);
            return result;
        });
        orAdd.BindProgress(caller, step);
        return orAdd.AttachCaller(cancellationToken);
    }

    private readonly record struct TaskKey(EnumGameVersion Version, EnumGameType Type, ShadowJavaStep Step);

    private sealed class TaskEntry(Task task, CancellationTokenSource cts)
    {
        private bool _progressBound;

        private ShadowJavaGame? _sourceGame;
        private int _waiterCount;

        public Task Task { get; } = task;

        public Task AttachCaller(CancellationToken callerToken)
        {
            if (Task.IsCompleted) return Task;
            Interlocked.Increment(ref _waiterCount);
            if (!callerToken.CanBeCanceled) return Task;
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
                if (Interlocked.Decrement(ref _waiterCount) == 0) await cts.CancelAsync();
                throw;
            }
            finally
            {
                if (!callerToken.IsCancellationRequested) Interlocked.Decrement(ref _waiterCount);
            }
        }

        public void BindProgress(ShadowJavaGame target, ShadowJavaStep step)
        {
            if (Task.IsCompleted) return;
            if (_sourceGame != null)
            {
                if (!_progressBound)
                {
                    _progressBound = true;
                    var source = _sourceGame;

                    void Handler(ShadowJavaGame g)
                    {
                        if (Task.IsCompleted)
                        {
                            source.GameProgressChanged -= Handler;
                        }
                        else if (g.Progress.Step == (int)step)
                        {
                            target.Progress = g.Progress;
                            target.LastPhase = g.LastPhase;
                            target.LastStep = g.LastStep;
                            target.ServerModPath = g.ServerModPath;
                            target.Components = g.Components;
                            target.WPFLauncherPath = g.WPFLauncherPath;
                            target.ModHashList = g.ModHashList;
                            target.ReportProgress();
                        }
                    }

                    source.GameProgressChanged += Handler;
                    Task.ContinueWith(_ => { source.GameProgressChanged -= Handler; }, TaskScheduler.Default);
                }
            }
            else
            {
                _sourceGame = target;
            }
        }
    }
}
