using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Mass.Application.Desktop.Security;
using Mass.Game.Launcher.Entities.Rpc;
using Mass.Game.Launcher.Helpers;
using Mass.Game.Launcher.Models;
using Serilog;

namespace Mass.Game.Launcher;

public class Rpc : IDisposable
{
    private ChaChaX _chaChaEn = null!;

    private ChaChaX _chaChaDe = null!;

    public int ProcessId { get; set; }

    private ILogger Logger { get; }

    public bool NeedCha { get; set; }

    private bool UseCha { get; set; }

    private Dictionary<ushort, Func<RpcCallBack, Task>> Callbacks { get; } = [];

    protected BinaryWriter? Writer { get; set; }

    private TcpListener? Listener { get; set; }

    protected Rpc(ILogger logger, bool needCha = false)
    {
        Logger = logger;
        NeedCha = needCha;
        AddCallBack(0, SyncChaChaAsync);
    }

    public void SendMessage(BinaryWriter writer, params object[] values)
    {
        var array = JavaRpcPacker.Pack(values);
        if (UseCha)
        {
            _chaChaEn.ProcessBytes(array, 0, array.Length, array, 0);
        }
        byte[] buffer = [.. BitConverter.GetBytes((ushort)array.Length), .. array];
        writer.Write(buffer);
        writer.Flush();
    }

    protected void AddCallBack(ushort sid, Func<RpcCallBack, Task> callback)
    {
        Callbacks[sid] = callback;
        Logger.Debug("Registered RPC handler for SID {Sid}: {Callback}", sid, callback.Method.Name);
    }

    private async Task RemoteCallBackAsync(RpcCallBack callBack)
    {
        var handler = Callbacks.GetValueOrDefault(callBack.Sid);
        if (handler == null)
        {
            Logger.Debug("Callback unknown RPC handler for SID {Sid}", callBack.Sid);
            return;
        }
        Logger.Debug("Callback RPC handler for SID {Sid}: {Callback}", callBack.Sid, handler.Method.Name);
        try
        {
            await handler(callBack);
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Error in RPC handler for SID {Sid}", callBack.Sid);
        }
    }

    public void StartListen(int port)
    {
        Listener = new TcpListener(IPAddress.Any, port);
        Listener.Start();
        Logger.Debug("RPC Service listening on port {Port}", port);
        Task.Run(ListenAsync);
    }

    public void Dispose()
    {
        Listener?.Dispose();
        Listener = null;
        GC.SuppressFinalize(this);
    }

    private Task ReceiveAsync(TcpClient client)
    {
        NetworkStream stream = client.GetStream();
        var reader = new BinaryReader(stream);
        Writer = new BinaryWriter(stream);
        while (client.Connected)
        {
            try
            {
                ReceiveControlData(reader, Writer);
            }
            catch (IOException)
            {
                break;
            }
            catch (Exception exception)
            {
                Logger.Error(exception, "Error receiving control data");
            }
        }
        return Task.CompletedTask;
    }

    private void ReceiveControlData(BinaryReader reader, BinaryWriter writer)
    {
        var count = reader.ReadUInt16();
        var array = reader.ReadBytes(count);
        if (UseCha)
        {
            _chaChaDe.ProcessBytes(array, 0, array.Length, array, 0);
        }
        var sid = BitConverter.ToUInt16(array, 0);
        byte[] data = [.. array.Skip(2).Take(array.Length - 2)];
        if (sid == 261)
        {
            var launchIndex = BitConverter.ToInt16(array, 2);
            Logger.Debug("Received launch index: {LaunchIndex}", launchIndex);
        }
        _ = RemoteCallBackAsync(new RpcCallBack(this, writer, sid, data));
    }

    private async Task ListenAsync()
    {
        while (Listener != null)
        {
            try
            {
                await ListenControlConnectAsync(Listener);
            }
            catch (SocketException)
            {
                break;
            }
            catch (Exception exception)
            {
                Logger.Error(exception, "An error occurred while listening for RPC connections");
            }
        }
    }

    private async Task ListenControlConnectAsync(TcpListener listener)
    {
        TcpClient client = await listener.AcceptTcpClientAsync();
        var remoteEndPoint = client.Client.RemoteEndPoint;
        if (remoteEndPoint is IPEndPoint ipEndPoint)
        {
            if (IPAddress.IsLoopback(ipEndPoint.Address))
            {
                Logger.Debug("Accepting RPC request from {Address}", ipEndPoint.Address);
                _ = ReceiveAsync(client);
            }
            else
            {
                Logger.Error("RPC request from non-local client detected. IP address: {Address}", ipEndPoint.Address);
                client.Close();
            }
        }
        else
        {
            Logger.Error("Unexpected RemoteEndPoint type. Expected IPEndPoint, but got {ActualType}", remoteEndPoint?.GetType());
            client.Close();
        }
    }

    public virtual Task SyncChaChaAsync(RpcCallBack callBack)
    {
        if (NeedCha)
        {
            EntityChaChaHandShake handShake = callBack.As<EntityChaChaHandShake>();
            UseCha = !string.IsNullOrWhiteSpace(handShake.Key);
            if (UseCha)
            {
                var bytes = Encoding.GetEncoding("iso-8859-1").GetBytes(handShake.Key);
                byte[] key = [.. bytes.Skip(16).Take(16), .. bytes.Take(16)];
                _chaChaEn = new ChaChaX(bytes, ChaChaX.ChaChaIv, 8, forEncryption: true);
                _chaChaDe = new ChaChaX(key, ChaChaX.ChaChaIv, 8, forEncryption: false);
            }
        }
        return Task.CompletedTask;
    }
}
