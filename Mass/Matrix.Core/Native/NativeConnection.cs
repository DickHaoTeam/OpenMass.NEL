using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FastWin32.Diagnostics;
using Mass.Common.Helpers;
using Matrix.Core.Java;

namespace Matrix.Core.Native;

public sealed class NativeConnection : IDisposable
{
    private readonly object _ghostClientInstalledLock = new();
    private readonly CancellationTokenSource _syncCancellation = new();

    private readonly Task _syncTask;

    private NativeClient? _client;

    private Action<NativeConnection>? _ghostClientInstalled;

    private bool _ghostClientInstalledRaised;

    private bool _sync;

    private NativeConnection(NativeClient client, int processId)
    {
        _client = client;
        _syncTask = Task.Run(() => MonitorSync(client, processId, _syncCancellation.Token));
    }

    public bool Accepted { get; private set; }

    public bool Sync => Volatile.Read(ref _sync);

    public void Dispose()
    {
        Accepted = false;
        Volatile.Write(ref _sync, false);
        _syncCancellation.Cancel();
        lock (_ghostClientInstalledLock)
        {
            _ghostClientInstalled = null;
        }

        Interlocked.Exchange(ref _client, null)?.Dispose();
        _syncTask.ContinueWith(_ => { _syncCancellation.Dispose(); }, CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        GC.SuppressFinalize(this);
    }

    public event Action<NativeConnection> GhostClientInstalled
    {
        add
        {
            var alreadyRaised = false;
            lock (_ghostClientInstalledLock)
            {
                if (_ghostClientInstalledRaised)
                    alreadyRaised = true;
                else
                    _ghostClientInstalled = (Action<NativeConnection>)Delegate.Combine(_ghostClientInstalled, value);
            }

            if (alreadyRaised) value(this);
        }
        remove
        {
            lock (_ghostClientInstalledLock)
            {
                _ghostClientInstalled = (Action<NativeConnection>?)Delegate.Remove(_ghostClientInstalled, value);
            }
        }
    }

    public static async Task<NativeConnection> ConnectAsync(string encryptedHwidProfile, int processId,
        int timeoutMs = 20000, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(encryptedHwidProfile);
        if (processId <= 0) throw new ArgumentOutOfRangeException("processId");
        using var process = Process.GetProcessById(processId);
        var stopwatch = Stopwatch.StartNew();
        NativeClient? client = null;
        Exception? innerException = null;
        try
        {
            await ProcessHelper.WaitProcessModule(process, "ucrtbase.dll", timeoutMs);
            cancellationToken.ThrowIfCancellationRequested();
            using (new NativeBootstrapProfile(processId, encryptedHwidProfile))
            {
                var text = Path.Combine(AppContext.BaseDirectory, "Matrix.Native.dll");
                if (!File.Exists(text))
                    throw new FileNotFoundException("Matrix.Native.dll was not found in the application directory.",
                        text);
                if (!Injector.InjectUnmanaged((uint)processId, text))
                    throw new InvalidOperationException("Matrix.Native.dll injection failed: " + text);
                if (process.HasExited) throw CreateInitializationException(process, processId);
                client = new NativeClient(Process.GetProcessById(processId), timeoutMs);
                var result = new NativeConnection(client, processId);
                client = null;
                return result;
            }
        }
        catch (Exception ex) when (CaptureAndCheckExited(ex, process, out innerException))
        {
            var ex2 = CreateInitializationException(process, processId, innerException);
            ShadowJavaGame.Logger.Error(ex2,
                "Native target exited during initialization pid={Pid} elapsedMs={ElapsedMs}.", processId,
                stopwatch.ElapsedMilliseconds);
            throw ex2;
        }
        catch (Exception exception)
        {
            ShadowJavaGame.Logger.Error(exception, "Native connection failed pid={Pid} elapsedMs={ElapsedMs}.",
                processId, stopwatch.ElapsedMilliseconds);
            throw;
        }
        finally
        {
            client?.Dispose();
        }
    }

    private static bool CaptureAndCheckExited(Exception ex, Process? process, out Exception? innerException)
    {
        innerException = ex;
        return process != null && HasExited(process);
    }

    private async Task MonitorSync(NativeClient client, int processId, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Run(() => client.WaitReady(cancellationToken), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            Volatile.Write(ref _sync, true);
            ShadowJavaGame.Logger.Information("Native ghost client installed pid={Pid}.", processId);
            RaiseGhostClientInstalled();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ShadowJavaGame.Logger.Error(exception, "Native ghost client monitor failed pid={Pid}.", processId);
        }
    }

    private void RaiseGhostClientInstalled()
    {
        Action<NativeConnection>? ghostClientInstalled;
        lock (_ghostClientInstalledLock)
        {
            if (_ghostClientInstalledRaised) return;
            _ghostClientInstalledRaised = true;
            ghostClientInstalled = _ghostClientInstalled;
        }

        ghostClientInstalled?.Invoke(this);
    }

    private static bool HasExited(Process process)
    {
        try
        {
            return process.HasExited;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private static InvalidOperationException CreateInitializationException(Process process, int processId,
        Exception? innerException = null)
    {
        int? exitCode = null;
        try
        {
            if (process.HasExited) exitCode = process.ExitCode;
        }
        catch (InvalidOperationException)
        {
        }

        var value = exitCode.HasValue ? $" with code {exitCode.Value}" : string.Empty;
        return new InvalidOperationException(
            $"Matrix.Native initialization terminated target process {processId}{value}. " +
            "Check logs\\matrix_native-<pid>.log next to Matrix.Native.dll for the fatal stage.", innerException);
    }

    public void Accept(string value)
    {
        GetClient().Accept(value);
        Accepted = true;
    }

    public void Logout()
    {
        GetClient().Logout();
        Accepted = false;
    }

    private NativeClient GetClient()
        => _client ?? throw new ObjectDisposedException("NativeConnection");
}
