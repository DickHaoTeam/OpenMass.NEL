using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Matrix.Core.Native;

internal sealed class NativeBootstrapProfile : IDisposable
{
    private readonly MemoryMappedFile _mapping;

    private readonly MemoryMappedViewAccessor _view;

    private unsafe byte* _acquired;

    private unsafe byte* _pointer;

    public unsafe NativeBootstrapProfile(int pid, string encryptedEnvelope)
    {
        var bytes = Encoding.UTF8.GetBytes(encryptedEnvelope.Trim());
        if (bytes.Length == 0 || bytes.Length > 32768)
            throw new ArgumentException("Encrypted HWID profile is empty or too large.");
        try
        {
            _mapping = MemoryMappedFile.CreateNew($"Local\\MatrixNative.Bootstrap.{pid}", 32784L,
                MemoryMappedFileAccess.ReadWrite);
            _view = _mapping.CreateViewAccessor(0L, 32784L, MemoryMappedFileAccess.ReadWrite);
            _view.SafeMemoryMappedViewHandle.AcquirePointer(ref _acquired);
            _pointer = _acquired + _view.PointerOffset;
            new Span<byte>(_pointer, 32784).Clear();
            ((int*)_pointer)[1] = 1112558659;
            ((int*)_pointer)[2] = 1;
            ((int*)_pointer)[3] = bytes.Length;
            bytes.CopyTo(new Span<byte>(_pointer + 16, bytes.Length));
            Interlocked.Exchange(ref *(int*)_pointer, 1);
        }
        catch
        {
            Dispose();
            throw;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    public unsafe void Dispose()
    {
        _pointer = null;
        if (_acquired != null)
        {
            _view?.SafeMemoryMappedViewHandle.ReleasePointer();
            _acquired = null;
        }

        _view?.Dispose();
        _mapping?.Dispose();
    }
}
