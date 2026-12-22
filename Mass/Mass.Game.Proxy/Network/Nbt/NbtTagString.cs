using System.Text.Json;
using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Nbt;

public class NbtTagString : NbtTag
{
    public NbtTagString()
    {
    }

    public NbtTagString(string data)
    {
        Data = data;
    }

    public string Data { get; set; } = string.Empty;

    public override void ReadFromBuffer(IByteBuffer buffer) => Data = buffer.ReadNbtString();

    public override void WriteToBuffer(IByteBuffer buffer) => buffer.WriteNbtString(Data);

    public override string ToJson()
        => JsonSerializer.Serialize(Data);

    public override string ToString()
        => QuoteAndEscape(Data);

    public static string QuoteAndEscape(string input)
        => "\"" + input.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
}
