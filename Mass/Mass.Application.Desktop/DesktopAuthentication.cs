using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Mass.Application.Desktop.Security;
using Mass.Application.Services;
using Mass.Common.Extensions;
using Mass.Domain.Desktop.Entities;
using Org.BouncyCastle.Utilities;
using Serilog;

namespace Mass.Application.Desktop;

public class DesktopAuthentication(string userId, string userToken, string gameVersion, string serverId) : IDisposable
{
    private static readonly Crc32 Crc32 = new();

    private static readonly ILogger Logger = Log.Logger.Category("Authentication");

    public static readonly byte[] TokenKey =
    [
        172, 36, 156, 105, 199, 44, 179, 180, 78, 192,
        204, 108, 84, 58, 129, 149
    ];

    private readonly TcpClient _client = new();

    private bool _connected;

    private readonly System.Collections.Generic.List<byte> _buffer = [];

    private bool _handshake;

    private bool _handshakeSent;

    private byte[] _handshakeKey = [];

    private byte[] _encryptedToken = [];

    private ChaChaX _encryptChaCha = null!;

    private ChaChaX _decryptChaCha = null!;

    private TaskCompletionSource? _handshakeTcs;

    private TaskCompletionSource? _authenticationTcs;

    public async Task Connect(EntityAuthServer authServer)
    {
        await _client.ConnectAsync(IPAddress.Parse(authServer.Ip), authServer.Port);
        _connected = true;
        _ = ReceiveAsync();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10.0));
        _handshakeTcs = new TaskCompletionSource();
        cts.Token.Register(() =>
        {
            _handshakeTcs.TrySetException(new TimeoutException("握手超时"));
        });
        await _handshakeTcs.Task;
        _ = HeartbeatCircleAsync();
    }

    private async Task ReceiveAsync()
    {
        try
        {
            while (_connected)
            {
                var buffer = new byte[4096];
                await ReceiveDataAsync(buffer);
            }
        }
        catch (Exception ex) when (ex is EndOfStreamException || ex is IOException)
        {
            Disconnect();
            Logger.Debug("Auth server disconnected.");
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "An error occurred while listening on the auth server.");
        }
    }

    private async Task ReceiveDataAsync(byte[] buffer)
    {
        var read = await _client.GetStream().ReadAsync(buffer, 0, buffer.Length);
        if (read == 0)
        {
            throw new EndOfStreamException();
        }
        _buffer.AddRange(buffer.Take(read));
        while (_buffer.Count >= 2)
        {
            int length = BitConverter.ToUInt16([.. _buffer.GetRange(0, 2)], 0);
            if (_buffer.Count < 2 + length)
            {
                break;
            }
            byte[] data = [.. _buffer.GetRange(2, length)];
            try
            {
                await ReceiveControlDataAsync(data);
            }
            catch (Exception exception)
            {
                Logger.Error(exception, "An error occurred while receiving control data.");
            }
            _buffer.RemoveRange(0, 2 + length);
        }
    }

    private async Task ReceiveControlDataAsync(byte[] data)
    {
        if (!_handshakeSent)
        {
            _handshakeKey = Arrays.CopyOfRange(data, 0, 16);
            _encryptedToken = Encoding.ASCII.GetBytes(userToken).Xor(TokenKey);
            _encryptChaCha = new ChaChaX([.. _encryptedToken, .. _handshakeKey], ChaChaX.ChaChaIv, 8, forEncryption: true);
            _decryptChaCha = new ChaChaX([.. _handshakeKey, .. _encryptedToken], ChaChaX.ChaChaIv, 8, forEncryption: false);
            _handshakeSent = true;
            var response = await MassService.Instance.JoinServerAsync(_handshakeKey, userId, gameVersion, _encryptedToken, serverId);
            await SendMessageAsync(response);
            return;
        }
        if (!_handshake)
        {
            if (data[0] == 0)
            {
                _handshake = true;
                _handshakeTcs?.SetResult();
                return;
            }
            var reason = ((data[0] == 17) ? "版本已过时，请联系管理员更新版本" : "未知原因");
            _handshakeTcs?.SetException(new AuthenticationException($"未能登入服务器，认证失败: (0x{data[0]:X}){data[0]}，{reason}"));
        }
        _decryptChaCha.ProcessBytes(data, 0, data.Length, data, 0);
        var hash = Crc32.ComputeHash(data, 4, data.Length - 4);
        for (var i = 0; i < hash.Length; i++)
        {
            if (data[i] != hash[i])
            {
                throw new AuthenticationException("未能校验CRC32哈希");
            }
        }
        var sid = data[4];
        byte[] payload = [.. data.Skip(8)];
        await RemoteCallBackAsync(sid, payload);
    }

    private Task RemoteCallBackAsync(ushort sid, byte[] payload)
    {
        if (sid == 1 || sid == 9)
        {
            if (payload[0] != 0)
            {
                var reason = payload[0] switch
                {
                    16 => "模组列表不合法",
                    4 => "服务器启用Filter",
                    _ => "未知原因",
                };
                _authenticationTcs?.SetException(new AuthenticationException($"未能执行进服，认证失败: (0x{payload[0]:X})，{reason}"));
            }
            else
            {
                _authenticationTcs?.SetResult();
            }
        }
        return Task.CompletedTask;
    }

    private async Task HeartbeatCircleAsync()
    {
        while (_connected)
        {
            await Task.Delay(TimeSpan.FromSeconds(30.0));
            if (!_connected)
            {
                break;
            }
            try
            {
                await HeartbeatAsync();
            }
            catch (Exception exception)
            {
                Logger.Warning(exception, "Heartbeat failed.");
            }
        }
    }

    private async Task HeartbeatAsync()
    {
        await SendMessageAsync([]);
    }

    private void Disconnect()
    {
        _connected = false;
        _client.Close();
    }

    public async Task Authentication(string serverIdHash, string modHashList)
    {
        await SendPacketAsync(9, await MassService.Instance.JoinServerAsync(_handshakeKey, userId, gameVersion, serverId, modHashList, serverIdHash));
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10.0));
        _authenticationTcs = new TaskCompletionSource();
        cts.Token.Register(() =>
        {
            _authenticationTcs.TrySetException(new TimeoutException("进服超时"));
        });
        await _authenticationTcs.Task;
    }

    private async Task SendPacketAsync(byte id, byte[] data)
    {
        using MemoryStream memoryStream = new();
        using var binaryWriter = new BinaryWriter(memoryStream);
        binaryWriter.Write(id);
        binaryWriter.Write((byte)136);
        binaryWriter.Write((byte)136);
        binaryWriter.Write((byte)136);
        binaryWriter.Write(data);
        var array = memoryStream.ToArray();
        array = [.. Crc32.ComputeHash(array, 0, array.Length), .. array];
        await SendMessageAsync(array);
    }

    private async Task SendMessageAsync(byte[] data)
    {
        if (_handshake)
        {
            _encryptChaCha.ProcessBytes(data, 0, data.Length, data, 0);
        }
        byte[] array = [.. BitConverter.GetBytes((ushort)data.Length), .. data];
        await _client.GetStream().WriteAsync(array);
    }

    public void Dispose()
    {
        Disconnect();
        GC.SuppressFinalize(this);
    }
}
