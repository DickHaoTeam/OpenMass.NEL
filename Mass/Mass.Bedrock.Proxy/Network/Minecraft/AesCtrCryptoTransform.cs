using System;
using System.Security.Cryptography;

namespace Mass.Bedrock.Proxy.Network.Minecraft;

public class AesCtrCryptoTransform : ICryptoTransform, IDisposable
{
    private readonly byte[] _counter;

    private readonly ICryptoTransform _encryptor;

    private readonly byte[] _keyStream;

    private int _streamIndex;

    public int InputBlockSize => 1;

    public int OutputBlockSize => 1;

    public bool CanTransformMultipleBlocks => true;

    public bool CanReuseTransform => false;

    public AesCtrCryptoTransform(byte[] key, byte[] counter)
    {
        if (counter.Length != 16)
        {
            throw new ArgumentException("Counter must be 16 bytes long.");
        }
        _counter = new byte[16];
        Buffer.BlockCopy(counter, 0, _counter, 0, 16);
        _keyStream = new byte[16];
        using var aes = Aes.Create();
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.None;
        _encryptor = aes.CreateEncryptor(key, null);
    }

    public int TransformBlock(byte[] inputBuffer, int inputOffset, int inputCount, byte[] outputBuffer, int outputOffset)
    {
        for (var i = 0; i < inputCount; i++)
        {
            if (_streamIndex == 0)
            {
                _encryptor.TransformBlock(_counter, 0, 16, _keyStream, 0);
                IncrementCounter();
            }
            outputBuffer[outputOffset + i] = (byte)(inputBuffer[inputOffset + i] ^ _keyStream[_streamIndex]);
            _streamIndex = (_streamIndex + 1) % 16;
        }
        return inputCount;
    }

    public byte[] TransformFinalBlock(byte[] inputBuffer, int inputOffset, int inputCount)
    {
        var array = new byte[inputCount];
        TransformBlock(inputBuffer, inputOffset, inputCount, array, 0);
        return array;
    }

    public void Dispose()
    {
        Array.Clear(_counter, 0, _counter.Length);
        Array.Clear(_keyStream, 0, _keyStream.Length);
        _encryptor.Dispose();
        GC.SuppressFinalize(this);
    }

    private void IncrementCounter()
    {
        var num = _counter.Length - 1;
        while (num >= 12 && ++_counter[num] == 0)
        {
            num--;
        }
    }
}
