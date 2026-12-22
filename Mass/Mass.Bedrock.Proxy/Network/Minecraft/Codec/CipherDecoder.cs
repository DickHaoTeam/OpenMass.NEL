using System;
using System.Linq;
using System.Security.Cryptography;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Network.Minecraft.Codec;

public class CipherDecoder : IPacketCodec
{
    private readonly AesCtrCryptoTransform _decryptor;

    private readonly byte[] _keyBytes;

    private ulong _packetCount;

    public CipherDecoder(byte[] keyBytes)
    {
        if (keyBytes.Length != 32)
        {
            throw new ArgumentException("Key length must be 32 bytes.");
        }
        _keyBytes = keyBytes;
        var array = new byte[16];
        Buffer.BlockCopy(keyBytes, 0, array, 0, 12);
        array[12] = 0;
        array[13] = 0;
        array[14] = 0;
        array[15] = 2;
        _decryptor = new AesCtrCryptoTransform(keyBytes, array);
    }

    public byte[] ProcessBytes(byte[] encryptedBytes)
    {
        _decryptor.TransformBlock(encryptedBytes, 0, encryptedBytes.Length, encryptedBytes, 0);
        if (!VerifySignature(encryptedBytes))
        {
            throw new Exception("Checksum mismatch or invalid signature in bedrock packet.");
        }
        var array = new byte[encryptedBytes.Length - 8];
        Array.Copy(encryptedBytes, 0, array, 0, array.Length);
        return array;
    }

    private bool VerifySignature(byte[] decryptedData)
    {
        if (decryptedData.Length < 8)
        {
            return false;
        }
        var array = new byte[8];
        Array.Copy(decryptedData, decryptedData.Length - 8, array, 0, 8);
        var bytes = BitConverter.GetBytes(_packetCount);
        _packetCount++;
        using var sHA = SHA256.Create();
        sHA.TransformBlock(bytes, 0, bytes.Length, null, 0);
        sHA.TransformBlock(decryptedData, 0, decryptedData.Length - 8, null, 0);
        sHA.TransformFinalBlock(_keyBytes, 0, _keyBytes.Length);
        var hash = sHA.Hash!;
        var array2 = new byte[8];
        Array.Copy(hash, 0, array2, 0, 8);
        return array.SequenceEqual(array2);
    }
}
