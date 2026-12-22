using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Mass.Application.Desktop;
using Mass.Common.Extensions;
using Mass.Domain.Desktop.Entities.LanGame;
using Serilog;

namespace Mass.Game.Launcher.Java.LanGame;

public class LanGameProxy(DesktopSession session, EntityLanGameRoom room) : IDisposable
{
    private static readonly ILogger Logger = Log.Logger.Category("LanGame");

    public int Port;

    private TcpListener? _listener;

    public void StartListen(int port)
    {
        Port = port;
        _listener = new TcpListener(IPAddress.Any, Port);
        _listener.Start();
        _ = ListenAsync();
    }

    private async Task ListenAsync()
    {
        while (_listener != null)
        {
            try
            {
                await AcceptLoopAsync(_listener);
            }
            catch (SocketException)
            {
                break;
            }
            catch (Exception exception)
            {
                Logger.Error(exception, "An error occurred while listening for game connections");
            }
        }
    }

    private async Task AcceptLoopAsync(TcpListener listener)
    {
        TcpClient client = await listener.AcceptTcpClientAsync();
        _ = ReceiveAsync(client);
    }

    private async Task ReceiveAsync(TcpClient client)
    {
        using var transfer = new DesktopTransfer(session, room);
        try
        {
            await transfer.ConnectAsync();
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Error connect to transfer server.");
            client.Close();
            return;
        }
        try
        {
            await ReceiveGameDataAsync(transfer, client);
        }
        catch (Exception exception2)
        {
            Logger.Error(exception2, "Error receiving game data");
        }
    }

    private static async Task ReceiveGameDataAsync(DesktopTransfer transfer, TcpClient client)
    {
        await using NetworkStream stream = client.GetStream();
        using var writeLock = new SemaphoreSlim(1, 1);
        transfer.OnDataReceived += OnDataReceived;
        try
        {
            var buffer = new byte[8192];
            while (transfer.Connected)
            {
                var read = await stream.ReadAsync(buffer);
                if (read <= 0)
                {
                    break;
                }
                var data = new byte[read];
                Buffer.BlockCopy(buffer, 0, data, 0, read);
                await transfer.SendDataAsync(data);
            }
        }
        finally
        {
            transfer.OnDataReceived -= OnDataReceived;
            client.Close();
        }

        async void OnDataReceived(byte[] bytes)
        {
            if (bytes.Length != 0)
            {
                await writeLock.WaitAsync();
                try
                {
                    await stream.WriteAsync(bytes);
                    await stream.FlushAsync();
                }
                finally
                {
                    writeLock.Release();
                }
            }
        }
    }

    public void Dispose()
    {
        try
        {
            _listener?.Dispose();
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Failed to dispose listener");
        }
        GC.SuppressFinalize(this);
    }
}
