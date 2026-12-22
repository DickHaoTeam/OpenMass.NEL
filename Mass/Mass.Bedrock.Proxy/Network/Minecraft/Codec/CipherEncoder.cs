using System;
using System.Linq;
using System.Security.Cryptography;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Network.Minecraft.Codec;

public class CipherEncoder : IPacketCodec
{
    private readonly byte[] _keyBytes;

    private readonly AesCtrCryptoTransform _encryptor;

    private ulong _packetCount;

    public CipherEncoder(byte[] keyBytes)
    {
        if (keyBytes.Length != 32)
        {
            throw new ArgumentException("Key length must be 32 bytes", "keyBytes");
        }
        _keyBytes = keyBytes;
        var array = new byte[16];
        Buffer.BlockCopy(keyBytes, 0, array, 0, 12);
        array[12] = 0;
        array[13] = 0;
        array[14] = 0;
        array[15] = 2;
        _encryptor = new AesCtrCryptoTransform(keyBytes, array);
    }

    public byte[] ProcessBytes(byte[] plainText)
    {
        var bytes = BitConverter.GetBytes(_packetCount);
        using var sHA = SHA256.Create();
        sHA.TransformBlock(bytes, 0, bytes.Length, null, 0);
        sHA.TransformBlock(plainText, 0, plainText.Length, null, 0);
        sHA.TransformFinalBlock(_keyBytes, 0, _keyBytes.Length);
        if (sHA.Hash != null)
        {
            _packetCount++;
            var array = new byte[8];
            Array.Copy(sHA.Hash, 0, array, 0, 8);
            byte[] array2 = [.. plainText, .. array];
            _encryptor.TransformBlock(array2, 0, array2.Length, array2, 0);
            return array2;
        }
        throw new InvalidOperationException("Failed to compute hash");
    }
}
