using System;
using System.Buffers.Binary;
using System.IO;
using System.Security.Cryptography;

namespace Matrix.Core.Native;

internal sealed class NativeSessionCrypto : IDisposable
{
    private readonly AesGcm _aes;

    private readonly byte[] _session;

    public NativeSessionCrypto(byte[] protectedKey, byte[] sessionId)
    {
        _session = sessionId;
        var key = Unprotect(protectedKey, _session);
        try
        {
            if (key.Length != 32) throw new InvalidDataException("Invalid session key length.");
            _aes = new AesGcm(key, 16);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    public void Dispose() => _aes.Dispose();

    public byte[] Encrypt(byte[] header, byte[] payload, uint direction)
    {
        var packet = new byte[32 + payload.Length + 16];
        header.CopyTo(packet, 0);
        BuildContext(header, direction, out var nonce, out var aad);
        _aes.Encrypt(nonce, payload, packet.AsSpan(32, payload.Length), packet.AsSpan(32 + payload.Length, 16), aad);
        return packet;
    }

    public byte[] Decrypt(byte[] packet, uint direction)
    {
        var payloadLength = packet.Length - 48;
        var payload = new byte[payloadLength];
        BuildContext(packet.AsSpan(0, 32), direction, out var nonce, out var aad);
        try
        {
            _aes.Decrypt(nonce, packet.AsSpan(32, payloadLength), packet.AsSpan(32 + payloadLength, 16), payload, aad);
            return payload;
        }
        catch
        {
            CryptographicOperations.ZeroMemory(payload);
            throw;
        }
    }

    private void BuildContext(ReadOnlySpan<byte> header, uint direction, out byte[] nonce, out byte[] aad)
    {
        nonce = new byte[12];
        aad = new byte[52];
        BinaryPrimitives.WriteUInt32LittleEndian(nonce, direction);
        header.Slice(0, 8).CopyTo(nonce.AsSpan(4));
        header.CopyTo(aad);
        _session.CopyTo(aad, 32);
        BinaryPrimitives.WriteUInt32LittleEndian(aad.AsSpan(48), direction);
    }

    private static byte[] Unprotect(byte[] input, byte[] session)
    {
        if (input.Length != 32 || session.Length != 16)
            throw new InvalidDataException("Invalid XOR session key or session ID length.");
        var result = new byte[32];
        for (var i = 0; i < result.Length; i++)
            result[i] = (byte)(input[i] ^ session[i % session.Length] ^ (byte)(167 + i * 61));
        return result;
    }
}
