using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Mass.Game.Proxy.Minecraft.Server;

public class LanServerPinger : IDisposable
{
    private readonly int _delay;
    private readonly IPEndPoint _endPoint;

    private readonly byte[] _motd;

    private readonly UdpClient _udpClient = new();

    private CancellationTokenSource? _cts;

    public LanServerPinger(string motd, int port, int delay)
    {
        _udpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        _endPoint = new IPEndPoint(IPAddress.Parse("224.0.2.60"), 4445);
        _udpClient.JoinMulticastGroup(_endPoint.Address);
        _udpClient.MulticastLoopback = true;
        _motd = Encoding.UTF8.GetBytes($"[MOTD]{motd}[/MOTD][AD]{port}[/AD]");
        _delay = delay;
    }

    public void Dispose()
    {
        _udpClient.Close();
        _udpClient.Dispose();
        _cts?.Cancel();
        GC.SuppressFinalize(this);
    }

    public async Task StartAsync()
    {
        _cts = new CancellationTokenSource();
        try
        {
            while (!_cts.IsCancellationRequested)
            {
                await SendMessageAsync();
                await Task.Delay(_delay, _cts.Token);
            }
        }
        catch (OperationCanceledException)
        {
        }

        async Task SendMessageAsync()
        {
            try
            {
                await _udpClient.SendAsync(_motd, _motd.Length, _endPoint);
            }
            catch (Exception exception)
            {
                GameProxy.Logger.Error(exception, "Unable to send udp broadcast message");
            }
        }
    }
}
