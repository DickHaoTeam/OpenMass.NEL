using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Network.Command.Enums;
using Mass.Game.Proxy.Network.Command.Parsers;

namespace Mass.Game.Proxy.Network.Command;

public class CommandNode
{
    public NodeFlags NodeType { get; set; }

    public bool IsExecutable { get; set; }

    public bool HasRedirect { get; set; }

    public bool HasSuggestions { get; set; }

    public bool IsRestricted { get; set; }

    public List<int> Children { get; set; } = [];

    public int RedirectNode { get; set; }

    public string Name { get; set; } = string.Empty;

    public int ParserId { get; set; }

    public string SuggestionsType { get; set; } = string.Empty;

    public IParser? Parser { get; set; }

    public void Read(IByteBuffer buffer)
    {
    }

    public void Write(IByteBuffer buffer)
    {
    }
}
