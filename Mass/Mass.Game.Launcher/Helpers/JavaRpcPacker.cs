using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Mass.Game.Launcher.Helpers;

public class JavaRpcPacker
{
    public static byte[] Pack(params object[] values)
    {
        byte[] array = [];
        foreach (var obj in values)
        {
            byte[] second = [];
            Type type = obj.GetType();
            switch (Type.GetTypeCode(type))
            {
                case TypeCode.Double:
                    second = BitConverter.GetBytes((double)obj);
                    break;
                case TypeCode.Int16:
                    second = BitConverter.GetBytes((short)obj);
                    break;
                case TypeCode.Int32:
                    second = BitConverter.GetBytes((int)obj);
                    break;
                case TypeCode.UInt16:
                    second = BitConverter.GetBytes((ushort)obj);
                    break;
                case TypeCode.Boolean:
                    second = BitConverter.GetBytes((bool)obj);
                    break;
                case TypeCode.UInt32:
                    second = BitConverter.GetBytes((uint)obj);
                    break;
                case TypeCode.String:
                    second = Encoding.UTF8.GetBytes((string)obj);
                    second = Pack((ushort)second.Length, second);
                    break;
                case TypeCode.Byte:
                    second = [(byte)obj];
                    break;
                case TypeCode.Single:
                    second = BitConverter.GetBytes((float)obj);
                    break;
                case TypeCode.Object:
                    if (type == typeof(byte[]))
                    {
                        second = (byte[])obj;
                    }
                    else if (!(type == typeof(List<uint>)))
                    {
                        if (obj is List<ulong> ulongs)
                        {
                            second = Pack(new object[1] { BitConverter.GetBytes((ushort)(ulongs.Count * 8)) }.Concat(ulongs.Select(u => (object)u)));
                        }
                    }
                    else
                    {
                        var uints = (List<uint>)obj;
                        second = Pack(new object[1] { BitConverter.GetBytes((ushort)(uints.Count * 4)) }.Concat(uints.Select(u => (object)u)));
                    }
                    break;
                case TypeCode.UInt64:
                    second = BitConverter.GetBytes((ulong)obj);
                    break;
                case TypeCode.Int64:
                    second = BitConverter.GetBytes((long)obj);
                    break;
            }
            array = [.. array, .. second];
        }
        return array;
    }
}
