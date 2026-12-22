using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Serilog;

namespace Mass.Game.Launcher;

public abstract class Authenticator(ILogger logger) : IDisposable
{
    private TcpListener? Listener { get; set; }

    public void StartListening(int port)
    {
        Listener = new TcpListener(IPAddress.Any, port);
        Listener.Start();
        logger.Debug("Authentication Service listening on port {Port}", port);
        Task.Run(ListenAsync);
    }

    private async Task ListenAsync()
    {
        while (Listener != null)
        {
            try
            {
                await ListenAuthenticationConnectAsync(Listener);
            }
            catch (InvalidOperationException)
            {
                break;
            }
            catch (SocketException)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.Error(exception, "An error occurred while listening for game connections");
            }
        }
    }

    private async Task ListenAuthenticationConnectAsync(TcpListener listener)
    {
        TcpClient client = await listener.AcceptTcpClientAsync();
        _ = ReceiveAsync(client);
    }

    private async Task ReceiveAsync(TcpClient client)
    {
        try
        {
            await ReceiveAuthenticationDataAsync(client);
        }
        catch (Exception exception)
        {
            logger.Error(exception, "Error receiving authentication data");
        }
    }

    private async Task ReceiveAuthenticationDataAsync(TcpClient client)
    {
        NetworkStream stream = client.GetStream();
        var buffer = new byte[1024];
        var count = stream.Read(buffer, 0, buffer.Length);
        var message = Encoding.UTF8.GetString(buffer, 0, count);
        var result = await HandleAuthentication(message);
        var bytes = Encoding.UTF8.GetBytes(result);
        stream.Write(bytes, 0, bytes.Length);
        client.Close();
    }

    public void Dispose()
    {
        Listener?.Dispose();
        Listener = null;
        GC.SuppressFinalize(this);
    }

    protected abstract Task<string> HandleAuthentication(string message);
}
