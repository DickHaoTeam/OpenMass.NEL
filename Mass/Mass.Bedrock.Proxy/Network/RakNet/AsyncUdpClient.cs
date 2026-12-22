using System;
using System.Net;
using System.Net.Sockets;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Network.RakNet;

public class AsyncUdpClient(IPEndPoint address)
{
    public UdpClient Socket = UdpHelper.CreateClient(address);

    private bool _closed;

    private AsyncCallback _receiveCallBack = delegate
    {
    };

    public event Action<IPEndPoint, IRakNetPacket>? ReceivePacket;

    public AsyncUdpClient()
        : this(0)
    {
    }

    public AsyncUdpClient(int port)
        : this(new IPEndPoint(IPAddress.Any, port))
    {
    }

    public void Send(IPEndPoint address, IRakNetPacket packet)
    {
        Send(address, IRakNetPacket.Write(packet));
    }

    public void Send(IPEndPoint address, byte[] packet)
    {
        Socket.BeginSend(packet, packet.Length, address, (IAsyncResult ar) =>
        {
            if (!_closed && ar.AsyncState is UdpClient udpClient)
            {
                udpClient.EndSend(ar);
            }
        }, Socket);
    }

    public void Run()
    {
        var source = new IPEndPoint(0L, 0);
        _receiveCallBack = (IAsyncResult ar) =>
        {
            if (!_closed && ar.AsyncState is UdpClient socket)
            {
                Socket = socket;
                var data = Socket.EndReceive(ar, ref source);
                if (source != null)
                {
                    Socket.BeginReceive(_receiveCallBack, Socket);
                    var arg = IRakNetPacket.Read(data);
                    ReceivePacket?.Invoke(source, arg);
                }
            }
        };
        Socket.BeginReceive(_receiveCallBack, Socket);
    }

    public void Stop()
    {
        _closed = true;
        Socket.Close();
    }
}
