using System;
using System.Collections.Generic;
using MsgPack;

namespace Mass.Game.Proxy.Protocols.Heypixel;

public static class MsgPackExtensions
{
    public static string ReadString(this Unpacker unpacker)
        => unpacker.ReadItem()?.AsString() ?? throw new InvalidCastException();

    public static Guid ReadGuid(this Unpacker unpacker, bool encrypt = false)
    {
        if (encrypt) return JavaUuidCompat.FromFormat(unpacker.ReadString());
        return Guid.Parse(unpacker.ReadString());
    }

    public static long ReadInt64(this Unpacker unpacker)
    {
        var messagePackObject = unpacker.ReadItem();
        if (messagePackObject.HasValue) return messagePackObject.GetValueOrDefault().AsInt64();
        throw new InvalidCastException();
    }

    public static int ReadInt32(this Unpacker unpacker)
    {
        var messagePackObject = unpacker.ReadItem();
        if (!messagePackObject.HasValue) throw new InvalidCastException();
        return messagePackObject.GetValueOrDefault().AsInt32();
    }

    public static void WriteString(this Packer packer, string value) => packer.Pack(value);

    public static void WriteEncrypted(this Packer packer, Guid password, string value) =>
        packer.Pack(HeypixelEncryption.Encrypt(password, value));

    public static void WriteGuid(this Packer packer, Guid value, bool encrypt = false)
    {
        if (encrypt)
        {
            var (value2, value3) = JavaUuidCompat.ToLongs(value);
            packer.WriteString($"{value3}|-|{value2}");
        }
        else
        {
            packer.WriteString(value.ToString("D"));
        }
    }

    public static void WriteInt64(this Packer packer, long value) => packer.Pack(value);

    public static void WriteUInt64(this Packer packer, ulong value) => packer.Pack(value);

    public static void WriteUInt16(this Packer packer, ushort value) => packer.Pack(value);

    public static void WriteDouble(this Packer packer, double value) => packer.Pack(value);

    public static void WriteFloat(this Packer packer, float value) => packer.Pack(value);

    public static void WriteBool(this Packer packer, bool value) => packer.Pack(value);

    public static void WriteUInt32(this Packer packer, uint value) => packer.Pack(value);

    public static void WriteInt32(this Packer packer, int value) => packer.Pack(value);

    public static void WriteByte(this Packer packer, byte value) => packer.Pack(value);

    public static void WriteArrayLength(this Packer packer, int length) => packer.PackArrayHeader(length);

    public static void WriteArray<T>(this Packer packer, T[] value) => packer.Pack(value);

    public static void WriteDictionary<TKey, TValue>(this Packer packer, Dictionary<TKey, TValue> value)
        where TKey : notnull => packer.Pack(value);
}
