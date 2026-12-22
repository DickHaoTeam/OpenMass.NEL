using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json.Serialization;
using DotNetty.Buffers;
using DotNetty.Codecs;
using Mass.Common.Helpers;
using Mass.Game.Proxy.Network.Converters;

namespace Mass.Game.Proxy.Network.Nbt;

[JsonConverter(typeof(NbtTagConverter))]
public abstract class NbtTag
{
    private static readonly BiDictionary<Type, byte> Tags;

    static NbtTag()
    {
        Tags = [];
        Register(0, typeof(NbtTagEnd));
        Register(1, typeof(NbtTagByte));
        Register(2, typeof(NbtTagShort));
        Register(3, typeof(NbtTagInt));
        Register(4, typeof(NbtTagLong));
        Register(5, typeof(NbtTagFloat));
        Register(6, typeof(NbtTagDouble));
        Register(7, typeof(NbtTagByteArray));
        Register(8, typeof(NbtTagString));
        Register(9, typeof(NbtTagList));
        Register(10, typeof(NbtTagCompound));
        Register(11, typeof(NbtTagIntArray));
        Register(12, typeof(NbtTagLongArray));
    }

    private static void Register(byte id, object type) => Tags[id] = (Type)type;

    public static NbtTag CreateById(byte id)
    {
        if (!Tags.TryGetKey(id, out var key))
            throw new ArgumentOutOfRangeException("id", id, $"id {id} does not match any nbt");
        return Activator.CreateInstance(key) as NbtTag ??
               throw new InvalidOperationException("create " + key.Name + " failed");
    }

    public static byte GetId(Type tag)
    {
        if (!Tags.TryGetValue(tag, out var value))
            throw new ArgumentOutOfRangeException("tag", tag, "tag " + tag.Name + " does not match any nbt");
        return value;
    }

    public abstract void WriteToBuffer(IByteBuffer buffer);

    public abstract void ReadFromBuffer(IByteBuffer buffer);

    public abstract string ToJson();

    public abstract override string ToString();

    public static NbtTag FromObject(object obj)
    {
        if (obj is not NbtTagEnd)
        {
            if (obj is not NbtTag result)
            {
                if (obj is not bool)
                {
                    if (obj is byte data) return new NbtTagByte(data);
                    if (obj is not short)
                    {
                        if (obj is int data2) return new NbtTagInt(data2);
                        if (obj is long data3) return new NbtTagLong(data3);
                        if (obj is not float)
                        {
                            if (obj is double data4) return new NbtTagDouble(data4);
                            if (obj is not string data5)
                            {
                                if (obj is not IDictionary dict)
                                {
                                    if (obj is IEnumerable<byte> data6) return new NbtTagByteArray(data6);
                                    if (obj is IEnumerable<int> data7) return new NbtTagIntArray(data7);
                                    if (obj is not IEnumerable<long> data8)
                                    {
                                        if (obj is not IEnumerable e) return PackCompound();
                                        return PackList(e);
                                    }

                                    return new NbtTagLongArray(data8);
                                }

                                return PackCompoundFromDict(dict);
                            }

                            return new NbtTagString(data5);
                        }

                        var data9 = (float)obj;
                        return new NbtTagFloat(data9);
                    }

                    var data10 = (short)obj;
                    return new NbtTagShort(data10);
                }

                var flag = (bool)obj;
                return new NbtTagByte(!flag ? (byte)1 : (byte)0);
            }

            return result;
        }

        throw new EncoderException("End tag is not valid");

        NbtTag PackCompound()
        {
            NbtTagCompound nbtTagCompound = new();
            var properties = obj.GetType().GetProperties();
            foreach (var propertyInfo in properties)
            {
                var key = propertyInfo.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? propertyInfo.Name;
                var value = propertyInfo.GetValue(obj);
                if (value != null) nbtTagCompound.TagDictionary[key] = FromObject(value);
            }

            return nbtTagCompound;
        }

        static NbtTag PackCompoundFromDict(object obj2)
        {
            NbtTagCompound nbtTagCompound = new();
            foreach (DictionaryEntry item in (IDictionary)obj2)
            {
                var key = item.Key.ToString();
                var value = item.Value;
                if (key != null && value != null) nbtTagCompound.TagDictionary[key] = FromObject(value);
            }

            return nbtTagCompound;
        }

        static NbtTag PackList(object source)
        {
            NbtTagList nbtTagList = new();
            var list = ((IEnumerable)source).Cast<object>().Select(FromObject).ToList();
            if (list.Count > 0)
            {
                var firstType = list[0].GetType();
                if (list.Any(t => t.GetType() != firstType)) throw new EncoderException("NBT List 元素必须是同一种类型");
            }

            nbtTagList.TagList = list;
            return nbtTagList;
        }
    }
}
