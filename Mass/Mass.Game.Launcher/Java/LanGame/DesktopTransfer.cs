using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Mass.Application.Desktop;
using Mass.Application.Desktop.Helpers;
using Mass.Application.Desktop.Security;
using Mass.Common.Extensions;
using Mass.Domain.Desktop.Entities.LanGame;
using Mass.Game.Launcher.Entities;
using Mass.Game.Launcher.Entities.Transfer;
using Mass.Game.Launcher.Helpers;
using Serilog;

namespace Mass.Game.Launcher.Java.LanGame;

public class DesktopTransfer : IDisposable
{
    private record TransferCallBack(DesktopTransfer Transfer, ushort Sid, byte[] Data)
    {
        public T As<T>() where T : new()
 => JavaRpcUnpacker.Unpack<T>(Data);
    }

    private static readonly ILogger Logger = Log.Logger.Category("Transfer");

    public bool Connected;

    private readonly WebRtc _rtc;

    private readonly long _rtcSessionId;

    private readonly DesktopSession _session;

    private readonly byte[] _random;

    private readonly byte[] _encryptKey;

    private readonly ChaChaX _decryptChaCha;

    private readonly ChaChaX _encryptChaCha;

    private readonly TcpClient _client = new();

    private readonly EntityLanGameRoom _room;

    private bool _connected;

    private readonly List<byte> _buffer = [];

    private bool _handshake;

    private readonly Dictionary<ushort, Func<TransferCallBack, Task>> _callbacks = [];

    private bool _enableRtc;

    private TaskCompletionSource? _handshakeTcs;

    private TaskCompletionSource? _joinRoomTcs;

    private TaskCompletionSource? _channelReadyTcs;

    public event Action<byte[]>? OnDataReceived;

    public event Action? OnDisconnect;

    public DesktopTransfer(DesktopSession session, EntityLanGameRoom room)
    {
        _session = session;
        _room = room;
        var (decryptChaCha, encryptChaCha, random, key) = TokenHelper.GenerateKey(session.Md5Token);
        _decryptChaCha = decryptChaCha;
        _encryptChaCha = encryptChaCha;
        _random = random;
        _encryptKey = TokenHelper.EncryptKey(random, key);
        _rtcSessionId = RandomSessionId();
        _rtc = new WebRtc(session, $"ws://{room.Ip}:8900/{_rtcSessionId}/{_session.UserId}/{random.ToBase64Url()}/{_encryptKey.ToBase64Url()}");
        _rtc.OnDataChannelOpen += DataChannelOpen;
        _rtc.OnDataChannelError += DataChannelError;
        _rtc.OnDataChannelClose += DataChannelClose;
        _rtc.OnBinaryMessage += BinaryMessage;
        RegisterCallBack(257, HandleLoginResponseAsync);
        RegisterCallBack(513, HandleGameDataResponseAsync);
        RegisterCallBack(514, HandleJoinRoomResponseAsync);
        RegisterCallBack(516, HandlePlayerLeaveResponseAsync);
    }

    public void Dispose()
    {
        try
        {
            _rtc.Dispose();
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Error closing web rtc service.");
        }
        try
        {
            Disconnect();
        }
        catch (Exception exception2)
        {
            Logger.Error(exception2, "Error closing client.");
        }
        GC.SuppressFinalize(this);
    }

    private void DataChannelOpen(string peerId)
    {
        Connected = true;
        _channelReadyTcs?.SetResult();
    }

    private void DataChannelError(Exception e)
    {
        Connected = false;
        _channelReadyTcs?.SetException(e);
    }

    private void DataChannelClose(string peerId)
    {
        Connected = false;
        OnDisconnect?.Invoke();
    }

    private void BinaryMessage(string peerId, byte[] data)
    {
        OnDataReceived?.Invoke(data);
    }

    private Task HandleGameDataResponseAsync(TransferCallBack callback)
    {
        OnDataReceived?.Invoke(callback.Data.AsSpan(4).ToArray());
        return Task.CompletedTask;
    }

    private Task HandleLoginResponseAsync(TransferCallBack callback)
    {
        EntityLoginResponse response = callback.As<EntityLoginResponse>();
        var code = (EnumLoginCode)response.Code;
        switch (code)
        {
            case EnumLoginCode.Success:
                _handshake = true;
                _handshakeTcs?.SetResult();
                Logger.Debug("Transfer server login success.");
                break;
            case EnumLoginCode.Busy:
            case EnumLoginCode.Invalid:
                _handshakeTcs?.SetException(new Exception(code switch
                {
                    EnumLoginCode.Invalid => "登录失败",
                    EnumLoginCode.Busy => "中转服务器忙",
                    _ => throw new NotSupportedException(),
                }));
                Logger.Debug("Transfer server login failed cause by {Reason}.", code);
                break;
            default:
                _handshakeTcs?.SetException(new Exception("未知原因"));
                Logger.Error("Unknown login response code {Code}.", response.Code);
                break;
        }
        return Task.CompletedTask;
    }

    private Task HandlePlayerLeaveResponseAsync(TransferCallBack callback)
    {
        EntityPlayerLeaveResponse response = callback.As<EntityPlayerLeaveResponse>();
        Logger.Debug("Player leave: {UserId}", response.UserId);
        return Task.CompletedTask;
    }

    private async Task HandleJoinRoomResponseAsync(TransferCallBack callback)
    {
        EntityJoinRoomResponse response = callback.As<EntityJoinRoomResponse>();
        switch ((EnumJoinRoomCode)response.Code)
        {
            case EnumJoinRoomCode.Success:
            case EnumJoinRoomCode.SuccessAlreadyInRoom:
                _enableRtc = response.EnableRtc;
                break;
            case EnumJoinRoomCode.RoomFull:
                _joinRoomTcs?.SetException(new Exception("房间已满"));
                Logger.Debug("Room login failed: room full.");
                return;
            case EnumJoinRoomCode.RoomNotExist:
                _joinRoomTcs?.SetException(new Exception("房间不存在"));
                Logger.Debug("Room login failed: room not exist.");
                return;
            case EnumJoinRoomCode.NoPermission:
                _joinRoomTcs?.SetException(new Exception("权限不足"));
                Logger.Debug("Room login failed: no permission.");
                return;
            default:
                _joinRoomTcs?.SetException(new Exception("未知原因"));
                Logger.Error("Unknown join room response code {Code}.", response.Code);
                return;
        }
        try
        {
            if (_enableRtc)
            {
                await ConnectWebRtc();
            }
        }
        catch (Exception exception)
        {
            _joinRoomTcs?.SetException(exception);
            return;
        }
        _joinRoomTcs?.SetResult();
        Logger.Debug("Room login success.");
    }

    private async Task ConnectWebRtc()
    {
        Logger.Debug("RTC enabled, starting WebRTC with sessionId={SessionId}", _rtcSessionId);
        _rtc.SetCompressionEnabled(true);
        _rtc.StartWebRtc("Any");
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10.0));
        _channelReadyTcs = new TaskCompletionSource();
        cts.Token.Register(() =>
        {
            _channelReadyTcs.TrySetException(new TimeoutException("打开隧道超时"));
        });
        await _channelReadyTcs.Task;
    }

    private void RegisterCallBack(ushort sid, Func<TransferCallBack, Task> callback)
    {
        _callbacks[sid] = callback;
        Logger.Debug("Registered Transfer handler for SID {Sid}: {Callback}", sid, callback.Method.Name);
    }

    public async Task ConnectAsync()
    {
        await _client.ConnectAsync(IPAddress.Parse(_room.Ip), _room.Port);
        _connected = true;
        Logger.Debug("Connected to transfer server at {Ip}:{Port}.", _room.Ip, _room.Port);
        await _rtc.ConnectSignalServerAsync();
        _ = ReceiveAsync();
        await HandshakeAsync();
        await JoinRoomAsync();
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
            Logger.Debug("Transfer server disconnected.");
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "An error occurred while listening on the transfer server.");
        }
    }

    private void Disconnect()
    {
        Connected = false;
        _connected = false;
        _client.Close();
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
            await ReceiveControlDataAsync(data);
            _buffer.RemoveRange(0, 2 + length);
        }
    }

    private async Task ReceiveControlDataAsync(byte[] data)
    {
        if (_handshake)
        {
            _decryptChaCha.ProcessBytes(data, 0, data.Length, data, 0);
        }
        var sid = BitConverter.ToUInt16(data, 0);
        byte[] payload = [.. data.Skip(2)];
        await RemoteCallBackAsync(new TransferCallBack(this, sid, payload));
    }

    private async Task RemoteCallBackAsync(TransferCallBack callBack)
    {
        var handler = _callbacks.GetValueOrDefault(callBack.Sid);
        if (handler == null)
        {
            Logger.Debug("Callback unknown Transfer handler for SID {Sid}", callBack.Sid);
            return;
        }
        Logger.Debug("Callback Transfer handler for SID {Sid}: {Callback}", callBack.Sid, handler.Method.Name);
        try
        {
            await handler(callBack);
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Error in Transfer handler for SID {Sid}", callBack.Sid);
        }
    }

    private async Task SendMessageAsync(object[] values)
    {
        var data = JavaRpcPacker.Pack(values);
        if (_handshake)
        {
            _encryptChaCha.ProcessBytes(data, 0, data.Length, data, 0);
        }
        await SendMessageAsync(data);
    }

    private async Task SendMessageAsync(byte[] data)
    {
        byte[] frame = [.. BitConverter.GetBytes((ushort)data.Length), .. data];
        await _client.GetStream().WriteAsync(frame);
    }

    private async Task HandshakeAsync()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10.0));
        _handshakeTcs = new TaskCompletionSource();
        cts.Token.Register(() =>
        {
            _handshakeTcs.TrySetException(new TimeoutException("登录超时"));
        });
        await SendMessageAsync(
        [
            (ushort)257,
            _random,
            _encryptKey,
            Convert.ToUInt32(_session.UserId)
        ]);
        await _handshakeTcs.Task;
        _ = HeartbeatCircleAsync();
    }

    private async Task JoinRoomAsync()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10.0));
        _joinRoomTcs = new TaskCompletionSource();
        cts.Token.Register(() =>
        {
            _joinRoomTcs.TrySetException(new TimeoutException("加入房间超时"));
        });
        await SendMessageAsync(
        [
            (ushort)514,
            _room.HostId,
            _room.RoomId,
            _rtcSessionId
        ]);
        await _joinRoomTcs.Task;
    }

    private async Task HeartbeatAsync()
    {
        await SendMessageAsync(Array.Empty<byte>());
    }

    public async Task SendDataAsync(byte[] data)
    {
        if (!_enableRtc)
        {
            await SendMessageAsync(
            [
                (ushort)513,
                _room.HostId,
                data
            ]);
        }
        else
        {
            _rtc.SendData(data, "Any");
        }
    }

    private static long RandomSessionId()
 => (BitConverter.ToInt64(RandomNumberGenerator.GetBytes(8)) & 0x7FFFFFFFFFFFFFFFL) % 9223372036854775806L;
}
