using System.IO;
using Mass.Game.Launcher.Helpers;

namespace Mass.Game.Launcher.Models;

public record RpcCallBack(Rpc Rpc, BinaryWriter Writer, ushort Sid, byte[] Data)
{
    public void Send(params object[] values)
    {
        Rpc.SendMessage(Writer, values);
    }

    public T As<T>() where T : new()
 => JavaRpcUnpacker.Unpack<T>(Data);
}
