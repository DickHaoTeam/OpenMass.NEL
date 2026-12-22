using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Command.Enums;

namespace Mass.Game.Proxy.Network.Command;

public static class CommandNodeCodec
{
    public static CommandNode ReadCommandNode(this IByteBuffer buffer, EnumProtocolVersion version)
    {
        CommandNode commandNode = new();
        var nodeFlags = (NodeFlags)buffer.ReadByte();
        commandNode.NodeType = nodeFlags & (NodeFlags.Literal | NodeFlags.Argument);
        commandNode.IsExecutable = nodeFlags.HasFlag(NodeFlags.Executable);
        commandNode.HasRedirect = nodeFlags.HasFlag(NodeFlags.HasRedirect);
        commandNode.HasSuggestions = nodeFlags.HasFlag(NodeFlags.HasSuggestions);
        commandNode.IsRestricted = nodeFlags.HasFlag(NodeFlags.Restricted);
        commandNode.Children = buffer.ReadPrefixedArray(_ => buffer.ReadVarInt());
        if (commandNode.HasRedirect) commandNode.RedirectNode = buffer.ReadVarInt();
        if (commandNode.NodeType == NodeFlags.Literal || commandNode.NodeType == NodeFlags.Argument)
            commandNode.Name = buffer.ReadString();
        if (commandNode.NodeType == NodeFlags.Argument)
        {
            commandNode.ParserId = buffer.ReadVarInt();
            commandNode.Parser = CommandParserManager.Instance.GetParser(commandNode.ParserId, version);
            commandNode.Parser?.Read(buffer);
        }

        if (commandNode.HasSuggestions) commandNode.SuggestionsType = buffer.ReadString();
        return commandNode;
    }

    public static IByteBuffer WriteCommandNode(this IByteBuffer buffer, CommandNode node)
    {
        var nodeFlags = node.NodeType;
        if (node.IsExecutable) nodeFlags |= NodeFlags.Executable;
        if (node.HasRedirect) nodeFlags |= NodeFlags.HasRedirect;
        if (node.HasSuggestions) nodeFlags |= NodeFlags.HasSuggestions;
        if (node.IsRestricted) nodeFlags |= NodeFlags.Restricted;
        buffer.WriteByte((int)nodeFlags);
        buffer.WritePrefixedArray(node.Children, child => { buffer.WriteVarInt(child); });
        if (node.HasRedirect) buffer.WriteVarInt(node.RedirectNode);
        if (node.NodeType == NodeFlags.Literal || node.NodeType == NodeFlags.Argument) buffer.WriteString(node.Name);
        if (node.NodeType == NodeFlags.Argument)
        {
            buffer.WriteVarInt(node.ParserId);
            node.Parser?.Write(buffer);
        }

        if (node.HasSuggestions) buffer.WriteString(node.SuggestionsType);
        return buffer;
    }
}
