using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Game.Launcher.Enums;

namespace Mass.Game.Launcher.Java;

public sealed class JavaTask
{
    private readonly record struct TaskKey(EnumGameVersion Version, string Id, JavaStep Step);

    private sealed class TaskEntry(Task task, CancellationTokenSource cts)
    {
        private int _waiterCount;

        private JavaGame? _sourceGame;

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

        public void BindProgress(JavaGame target, JavaStep step)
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
                JavaGame source = _sourceGame;
                source.GameProgressChanged += Handler;
                Task.ContinueWith((Task _) =>
                {
                    source.GameProgressChanged -= Handler;
                }, TaskScheduler.Default);
            }
            void Handler(JavaGame g)
            {
                if (!Task.IsCompleted)
                {
                    if (g.Progress.Step == (int)step)
                    {
                        target.Progress = g.Progress;
                        target.LastPhase = g.LastPhase;
                        target.LastStep = g.LastStep;
                        target.ServerModPath = g.ServerModPath;
                        target.ModHashList = g.ModHashList;
                        target.Components = g.Components;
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

    public Task CallPrepareJre(JavaGame game, CancellationToken cancellationToken = default)
 => Call(EnumGameVersion.None, string.Empty, JavaStep.Java, game, game.PrepareJreAsync, cancellationToken);

    public Task CallPrepareBaseVersion(JavaGame game, CancellationToken cancellationToken = default)
    {
        return Call((game.GameVersion > EnumGameVersion.V_1_20) ? EnumGameVersion.V_1_20_6 : EnumGameVersion.None, string.Empty, JavaStep.BaseVersion, game, game.PrepareBaseVersionAsync, cancellationToken);
    }

    public Task CallPrepareVersion(JavaGame game, CancellationToken cancellationToken = default)
 => Call(game.GameVersion, string.Empty, JavaStep.GameVersion, game, game.PrepareVersionAsync, cancellationToken);

    public Task CallPrepareComponents(JavaGame game, CancellationToken cancellationToken = default)
    {
        return Call(game.GameVersion, (game.GameType == EnumGameType.LanGame) ? game.GameId : string.Empty, JavaStep.Components, game, game.PrepareComponentsAsync, cancellationToken);
    }

    public Task CallPrepareServerResource(JavaGame game, CancellationToken cancellationToken = default)
    {
        return Call(game.GameVersion, game.GameId, JavaStep.ServerResource, game, game.PrepareServerResourceAsync, cancellationToken);
    }

    private Task Call(EnumGameVersion version, string id, JavaStep step, JavaGame caller, Func<CancellationToken, Task> factory, CancellationToken cancellationToken = default)
    {
        var key = new TaskKey(version, id, step);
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
