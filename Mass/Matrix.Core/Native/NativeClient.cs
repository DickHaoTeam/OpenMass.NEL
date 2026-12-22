using System;
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Matrix.Core.Native;

internal sealed class NativeClient : IDisposable
{
    private static readonly UnicodeEncoding TextEncoding = new(false, false, true);

    private readonly NativeSessionCrypto? _crypto;

    private readonly MemoryMappedFile? _mapping;

    private readonly EventWaitHandle? _requestEvent;

    private readonly EventWaitHandle? _responseEvent;

    private readonly object _syncRoot = new();

    private readonly Process _target;

    private readonly MemoryMappedViewAccessor? _view;

    private unsafe byte* _acquired;

    private long _lastReceived;

    private long _lastSent;

    private bool _ownsClient;

    private unsafe byte* _pointer;

    private bool _ready;

    public unsafe NativeClient(Process target, int timeoutMs)
    {
        if (target == null) throw new ArgumentNullException("target");
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("NativeClient IPC is only supported on Windows.");
        _target = target;
        var id = _target.Id;
        try
        {
            var deadline = Environment.TickCount64 + timeoutMs;
            while (true)
            {
                if (_mapping != null)
                {
                    _view = _mapping.CreateViewAccessor(0L, 69760L, MemoryMappedFileAccess.ReadWrite);
                    _view.SafeMemoryMappedViewHandle.AcquirePointer(ref _acquired);
                    _pointer = _acquired + _view.PointerOffset;
                    while (true)
                    {
                        if (Volatile.Read(in *(int*)_pointer) != 0)
                        {
                            if (*(int*)_pointer == 1346980931 && ((uint*)_pointer)[1] == 2 &&
                                ((uint*)_pointer)[2] == 69760) break;
                            throw new InvalidDataException("Incompatible shared-memory protocol.");
                        }

                        if (_target.HasExited || Environment.TickCount64 >= deadline)
                            throw new TimeoutException("IPC initialization failed.");
                        Thread.Sleep(1);
                    }

                    var num2 = ((uint*)_pointer)[3];
                    if (num2 != 0 && num2 <= 1024)
                    {
                        var sessionId = new ReadOnlySpan<byte>(_pointer + 16, 16).ToArray();
                        var protectedKey = new ReadOnlySpan<byte>(_pointer + 32, (int)num2).ToArray();
                        _crypto = new NativeSessionCrypto(protectedKey, sessionId);
                        _requestEvent =
                            EventWaitHandle.OpenExisting($"Local\\Microsoft.Windows.Graphics.Dxgi.SurfacePool.{id}");
                        _responseEvent =
                            EventWaitHandle.OpenExisting($"Local\\Microsoft.Windows.DirectWrite.GlyphCache.{id}");
                        var num3 = Interlocked.CompareExchange(ref *(long*)(_pointer + 1056), Environment.ProcessId,
                            0L);
                        if (num3 != 0L)
                        {
                            var flag = false;
                            if (num3 > 0 && num3 <= int.MaxValue)
                                try
                                {
                                    using var process = Process.GetProcessById((int)num3);
                                    flag = process.HasExited;
                                }
                                catch (ArgumentException)
                                {
                                    flag = true;
                                }

                            if (!flag || Interlocked.CompareExchange(ref *(long*)(_pointer + 1056),
                                    Environment.ProcessId, num3) !=
                                num3) throw new IOException("Another live client owns this channel.");
                        }

                        _ownsClient = true;
                        _lastSent = ReadSequence(4096u, 0u);
                        _lastReceived = ReadSequence(36928u, 8u);
                        return;
                    }

                    throw new InvalidDataException("Invalid protected key size.");
                }

                if (_target.HasExited) break;
                try
                {
                    _mapping = MemoryMappedFile.OpenExisting($"Local\\MatrixNative.{id}",
                        MemoryMappedFileRights.ReadWrite);
                }
                catch (FileNotFoundException)
                {
                    if (Environment.TickCount64 >= deadline)
                        throw new TimeoutException("DLL shared memory was not created.");
                    Thread.Sleep(50);
                }
            }

            throw new IOException("Target exited.");
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public unsafe void Dispose()
    {
        lock (_syncRoot)
        {
            if (_pointer != null && _ownsClient)
            {
                Interlocked.CompareExchange(ref *(long*)(_pointer + 1056), 0L, Environment.ProcessId);
                _ownsClient = false;
            }

            _pointer = null;
            if (_acquired != null)
            {
                _view!.SafeMemoryMappedViewHandle.ReleasePointer();
                _acquired = null;
            }

            _crypto?.Dispose();
            _responseEvent?.Dispose();
            _requestEvent?.Dispose();
            _view?.Dispose();
            _mapping?.Dispose();
            _target.Dispose();
        }
    }

    public void WaitReady(CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            uint num;
            lock (_syncRoot)
            {
                num = Call(1u, []);
            }

            switch (num)
            {
                case 1u:
                    break;
                default:
                    throw new IOException($"Initialization returned status {num}.");
                case 0u:
                    MarkReady();
                    return;
            }

            cancellationToken.WaitHandle.WaitOne(250);
        }
    }

    public void Accept(string value)
    {
        lock (_syncRoot)
        {
            if (!_ready) throw new InvalidOperationException("SyncToken has not been redirected.");
            if (value.Length > 8192) throw new ArgumentException("Maximum argument length is 8192 UTF-16 units.");
            var bytes = TextEncoding.GetBytes(value);
            try
            {
                CheckResult(Call(2u, bytes));
            }
            finally
            {
                CryptographicOperations.ZeroMemory(bytes);
            }
        }
    }

    public void Logout()
    {
        lock (_syncRoot)
        {
            if (_ready)
            {
                CheckResult(Call(3u, []));
                return;
            }

            throw new InvalidOperationException("SyncToken has not been redirected.");
        }
    }

    private static void CheckResult(uint status)
    {
        if (status != 0)
            throw new IOException(
                $"IPC operation failed: status={status} (1=not ready, 2=invalid request, 3=Java exception, 4=invalid HWID profile).");
    }

    private void MarkReady()
    {
        if (!_ready) _ready = true;
    }

    private unsafe void CheckAlive(long deadline)
    {
        if (_target.HasExited || Volatile.Read(in *(int*)_pointer) != 1346980931)
            throw new IOException("IPC server stopped.");
        if (Environment.TickCount64 >= deadline)
            throw new TimeoutException("IPC timeout. Execution outcome may be unknown; do not automatically retry.");
    }

    private unsafe uint Call(uint operation, byte[] payload)
    {
        var num = Environment.TickCount64 + 10000;
        while (ReadSequence(4096u, 0u) != ReadSequence(4096u, 8u))
        {
            CheckAlive(num);
            Thread.Sleep(1);
        }

        CheckAlive(num);
        var num2 = ReadSequence(4096u, 0u);
        if (num2 != _lastSent || num2 < 0 || num2 == long.MaxValue)
            throw new InvalidDataException("Request sequence corrupted/exhausted.");
        var num3 = Interlocked.Increment(ref *(long*)(_pointer + 1064));
        if (num3 <= num2) throw new InvalidDataException("Invalid/exhausted nonce counter.");
        var num4 = (ulong)num3;
        var array = new byte[32];
        BinaryPrimitives.WriteUInt64LittleEndian(array, num4);
        BinaryPrimitives.WriteUInt64LittleEndian(array.AsSpan(8), num4);
        BinaryPrimitives.WriteUInt32LittleEndian(array.AsSpan(16), operation);
        BinaryPrimitives.WriteUInt32LittleEndian(array.AsSpan(24), (uint)payload.Length);
        var array2 = _crypto!.Encrypt(array, payload, 1u);
        array2.CopyTo(new Span<byte>(_pointer + 4096 + 64, array2.Length));
        ((int*)(_pointer + 4096))[4] = array2.Length;
        Interlocked.Exchange(ref *(long*)(_pointer + 4096), (long)num4);
        _lastSent = (long)num4;
        _requestEvent!.Set();
        ulong num10;
        uint num11;
        uint num12;
        while (true)
        {
            CheckAlive(num);
            var num5 = ReadSequence(36928u, 0u);
            var num6 = ReadSequence(36928u, 8u);
            if (num6 != _lastReceived)
                throw new InvalidDataException("Response counter was changed by another writer.");
            if (num5 != num6)
            {
                if (num5 <= 0 || num6 < 0 || num6 == long.MaxValue || num5 != num6 + 1)
                    throw new InvalidDataException("Invalid response sequence.");
                var num7 = ((uint*)(_pointer + 36928))[4];
                if (num7 < 48 || num7 > 32768) throw new InvalidDataException("Invalid response size.");
                var array3 = new ReadOnlySpan<byte>(_pointer + 36928 + 64, (int)num7).ToArray();
                var num8 = BinaryPrimitives.ReadUInt64LittleEndian(array3);
                var num9 = BinaryPrimitives.ReadUInt32LittleEndian(array3.AsSpan(24));
                if (num8 != (ulong)num5 || num9 != num7 - 48)
                    throw new InvalidDataException("Invalid encrypted response frame.");
                var array4 = _crypto!.Decrypt(array3, 2u);
                CryptographicOperations.ZeroMemory(array4);
                if (array4.Length != 0 || BinaryPrimitives.ReadUInt32LittleEndian(array3.AsSpan(28)) != 0)
                    throw new InvalidDataException("Unsupported response payload.");
                num10 = BinaryPrimitives.ReadUInt64LittleEndian(array3.AsSpan(8));
                num11 = BinaryPrimitives.ReadUInt32LittleEndian(array3.AsSpan(16));
                num12 = BinaryPrimitives.ReadUInt32LittleEndian(array3.AsSpan(20));
                Interlocked.Exchange(ref *(long*)(_pointer + 36928 + 8), num5);
                _lastReceived = num5;
                _requestEvent!.Set();
                if (num11 == 0 && num10 == 0L && num12 == 0)
                    MarkReady();
                else if (num10 >= num4) break;
            }
            else
            {
                var millisecondsTimeout = (int)Math.Max(1L, num - Environment.TickCount64);
                _responseEvent!.WaitOne(millisecondsTimeout);
            }
        }

        if (num10 != num4 || num11 != operation) throw new InvalidDataException("Response request mismatch.");
        return num12;
    }

    private unsafe long ReadSequence(uint offset, uint field)
        => Interlocked.Read(in *(long*)(_pointer + (int)offset + (int)field));
}
