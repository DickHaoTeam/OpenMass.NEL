using System;

namespace Mass.Game.Launcher.Java.LanGame;

public class PendingBuffer
{
    private readonly byte[] _buffer = new byte[16384];

    public int Length { get; private set; }

    public byte[] ToArray()
    {
        var array = new byte[Length];
        Buffer.BlockCopy(_buffer, 0, array, 0, Length);
        return array;
    }

    public bool Append(byte[] data)
    {
        if (Length + data.Length > 16384)
        {
            return false;
        }
        Buffer.BlockCopy(data, 0, _buffer, Length, data.Length);
        Length += data.Length;
        return true;
    }

    public void Clear()
    {
        Length = 0;
    }
}
