using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Mass.Game.Launcher.Entities.Rpc;

namespace Mass.Game.Launcher.Helpers;

public class JavaRpcUnpacker(byte[] bytes)
{
    private byte[] Content { get; set; } = bytes;

    private int Index { get; set; }

    public static T Unpack<T>(byte[] bytes)
    {
        var javaRpcUnpacker = new JavaRpcUnpacker(bytes);
        T val = Activator.CreateInstance<T>();
        foreach (PropertyInfo item in from f in typeof(T).GetProperties()
                                      orderby f.MetadataToken
                                      select f)
        {
            Type propertyType = item.PropertyType;
            item.SetValue(val, javaRpcUnpacker.InnerUnpack(propertyType));
        }
        return val;
    }

    private T InnerUnpack<T>()
 => (T)InnerUnpack(typeof(T));

    private object InnerUnpack(Type type)
    {
        ushort num7;
        List<uint> list;
        switch (Type.GetTypeCode(type))
        {
            case TypeCode.Object:
                if (type == typeof(EntityGameDescription))
                {
                    return JsonSerializer.Deserialize<EntityGameDescription>(InnerUnpack<string>())!;
                }
                if (type == typeof(byte[]))
                {
                    var num6 = InnerUnpack<ushort>();
                    Ensure(type, num6);
                    byte[] result2 = [.. Content.Skip(Index).Take(num6)];
                    Index += num6;
                    return result2;
                }
                if (type == typeof(List<uint>))
                {
                    num7 = InnerUnpack<ushort>();
                    if (num7 % 4 != 0)
                    {
                        throw new InvalidDataException($"Invalid List<uint> length: {num7}");
                    }
                    list = [];
                    break;
                }
                goto default;
            case TypeCode.String:
                {
                    var num5 = InnerUnpack<ushort>();
                    Ensure(type, num5);
                    var result = Encoding.UTF8.GetString(Content, Index, num5);
                    Index += num5;
                    return result;
                }
            default:
                throw new NotSupportedException();
            case TypeCode.Boolean:
                {
                    var flag = BitConverter.ToBoolean(Content, Index);
                    Index++;
                    return flag;
                }
            case TypeCode.Byte:
                {
                    Ensure(type, 1);
                    var b = Content[Index];
                    Index++;
                    return b;
                }
            case TypeCode.UInt32:
                {
                    Ensure(type, 4);
                    var num4 = BitConverter.ToUInt32(Content, Index);
                    Index += 4;
                    return num4;
                }
            case TypeCode.Int16:
                {
                    Ensure(type, 2);
                    var num3 = BitConverter.ToInt16(Content, Index);
                    Index += 2;
                    return num3;
                }
            case TypeCode.UInt16:
                {
                    Ensure(type, 2);
                    var num2 = BitConverter.ToUInt16(Content, Index);
                    Index += 2;
                    return num2;
                }
            case TypeCode.Int32:
                {
                    Ensure(type, 4);
                    var num = BitConverter.ToInt32(Content, Index);
                    Index += 4;
                    return num;
                }
        }
        while (num7 > 0)
        {
            list.Add(InnerUnpack<uint>());
            num7 -= 4;
        }
        return list;
    }

    private void Ensure(Type type, int size)
    {
        if (Index + size > Content.Length)
        {
            throw new InvalidDataException($"Unexpected end of packet (Index={Index}, Need={size}, Len={Content.Length}) when reading {type.Name}");
        }
    }
}
