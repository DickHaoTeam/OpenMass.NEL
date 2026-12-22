using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Mass.Application.Desktop.Security;
using Mass.Common.Extensions;
using Mass.Domain.Mobile.Entities;
using Mass.Domain.Mobile.Entities.RentalGame;
using Serilog;

namespace Mass.Application.Mobile;

public class MobileAuthentication(MobileSession session) : IDisposable
{
    private static readonly ILogger Logger = Log.Logger.Category("Authentication");

    private TcpClient _client = new();

    private EntityLinkServer? _linkServer;

    private readonly SemaphoreSlim _reconnectLock = new(1, 1);

    private readonly SemaphoreSlim _sendLock = new(1, 1);

    private readonly SemaphoreSlim _encryptLock = new(1, 1);

    private readonly SemaphoreSlim _sendSignal = new(0);

    private readonly ConcurrentQueue<byte[]> _sendQueue = new();

    private readonly CancellationTokenSource _lifetimeCts = new();

    private DateTime _lastReconnectTime = DateTime.MinValue;

    private int _connectionGeneration;

    private int _deferredReconnectGeneration = -1;

    private int _unrespondedHeartbeatCount;

    private bool _online;

    private bool _disposed;

    private bool _connected;

    private bool _handshake;

    private ChaChaX? _encryptChaCha;

    private ChaChaX? _decryptChaCha;

    private TaskCompletionSource? _handshakeTcs;

    private TaskCompletionSource? _authenticationTcs;

    private readonly List<byte> _buffer = [];

    private byte[] _r1Key = [];

    private byte[] _r2Key = [];

    public bool IsOnline => _online;

    public event Func<int, string, JsonElement, Task>? MessageReceived;

    public async Task ConnectAsync(EntityLinkServer linkServer)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _linkServer = linkServer;
        await ConnectCoreAsync();
    }

    private async Task ConnectCoreAsync()
    {
        if (_linkServer == null)
        {
            throw new InvalidOperationException("未指定 Link Server");
        }
        var generation = ++_connectionGeneration;
        CloseConnection();
        _client = new TcpClient();
        await _client.ConnectAsync(IPAddress.Parse(_linkServer.Ip), _linkServer.Port, _lifetimeCts.Token);
        _connected = true;
        _ = ReceiveAsync(_client, generation);
        await HandshakeCoreAsync();
        _ = HeartbeatCircleAsync(generation);
        await AuthenticationCoreAsync();
    }

    private async Task ReconnectAfterAsync(TimeSpan delay)
    {
        try
        {
            await Task.Delay(delay, _lifetimeCts.Token);
            await ReconnectAsync();
        }
        catch (OperationCanceledException) when (_lifetimeCts.IsCancellationRequested)
        {
        }
    }

    private void ScheduleDeferredReconnect(TimeSpan delay)
    {
        var generation = _connectionGeneration;
        if (Interlocked.CompareExchange(ref _deferredReconnectGeneration, generation, -1) == -1)
        {
            _ = DeferredReconnectAfterAsync(delay, generation);
        }
    }

    private async Task DeferredReconnectAfterAsync(TimeSpan delay, int generation)
    {
        try
        {
            await Task.Delay(delay, _lifetimeCts.Token);
            if (generation == _connectionGeneration)
            {
                await ReconnectAsync();
            }
        }
        catch (OperationCanceledException) when (_lifetimeCts.IsCancellationRequested)
        {
        }
        finally
        {
            Interlocked.CompareExchange(ref _deferredReconnectGeneration, -1, generation);
        }
    }

    private async Task ReconnectAsync()
    {
        if (_disposed || _linkServer == null)
        {
            return;
        }
        await _reconnectLock.WaitAsync(_lifetimeCts.Token);
        try
        {
            if (_disposed)
            {
                return;
            }
            TimeSpan elapsed = DateTime.UtcNow - _lastReconnectTime;
            if (elapsed < TimeSpan.FromSeconds(15.0))
            {
                await Task.Delay(TimeSpan.FromSeconds(15.0) - elapsed, _lifetimeCts.Token);
            }
            _lastReconnectTime = DateTime.UtcNow;
            Logger.Information("Reconnecting to mobile Link Server {Ip}:{Port}.", _linkServer.Ip, _linkServer.Port);
            await ConnectCoreAsync();
        }
        catch (OperationCanceledException) when (_lifetimeCts.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            Logger.Warning(exception, "Failed to reconnect to mobile Link Server.");
            _ = ReconnectAfterAsync(TimeSpan.FromSeconds(15.0));
        }
        finally
        {
            _reconnectLock.Release();
        }
    }

    private async Task HandshakeCoreAsync()
    {
        if (_handshake)
        {
            return;
        }
        if (!_connected)
        {
            throw new InvalidOperationException("请先连接 Link Server");
        }
        _r1Key = RandomNumberGenerator.GetBytes(16);
        var data = RsaEncrypt(_r1Key, "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEArht9ioo6tc3Z7On/80iYjNI+HpxnEpSc0tXC9JLykvwkxluZiLPrlvO6sgkkPsQMBXudGRu335dBCVdwfMefY7wswrQG51U+Nw3xfSSRgSptNV8PcmNjh6EYAluRSy7AZLcWc6+qJ6fJFOeABGYxNwMVvbpDC0R+t7BtcmQCk+4uXP2dsRjJSs6ALlfT7iEs8IL7iRfu1IvomTAc6eJarStgxEBTWdV/d2XfoIshbNYQ9ziBk0iWzHoI15UXFWLL+jZwhQYwzB0f+ilckgFT0IFKU4msUUQ7io4CBY2iI1G0BnSQYwpm84WR0HrgKL7uoxtJQ98iPk2GbZgWFv1OTwIDAQAB");
        _handshakeTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await SendRawAsync(data);
        await SendRawAsync("3f17d36cec77e47f1d301c0cc41cd73f".HexToBytes());
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10.0));
        using CancellationTokenRegistration registration = cts.Token.Register(() =>
        {
            _handshakeTcs?.TrySetException(new TimeoutException("握手超时"));
        });
        await _handshakeTcs.Task;
    }

    private async Task AuthenticationCoreAsync()
    {
        if (_online)
        {
            return;
        }
        if (!_handshake)
        {
            throw new InvalidOperationException("请先完成握手");
        }
        var key = DecodeToken(session.Md5Token);
        if (key.Length != 16 && key.Length != 24 && key.Length != 32)
        {
            throw new CryptographicException($"登录 Token 解码后的 AES 密钥长度不合法: {key.Length}");
        }
        var random = RandomNumberGenerator.GetBytes(16);
        var payload = JsonSerializer.Serialize(new
        {
            uid = long.Parse(session.UserId),
            s1 = random.ToHex(),
            s2 = EncryptEcb(random, key).ToHex(),
            is_zip = false
        });
        _authenticationTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await SendPacketAsync(0, "LoginV2", Encoding.UTF8.GetBytes(payload));
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10.0));
        using CancellationTokenRegistration registration = cts.Token.Register(() =>
        {
            _authenticationTcs?.TrySetException(new TimeoutException("移动端认证超时"));
        });
        await _authenticationTcs.Task;
    }

    public static byte[] RsaEncrypt(byte[] data, string key)
    {
        var keyBytes = Convert.FromBase64String(key);
        using var rsa = RSA.Create();
        rsa.ImportSubjectPublicKeyInfo(keyBytes, out _);
        return rsa.Encrypt(data, RSAEncryptionPadding.Pkcs1);
    }

    public static byte[] RsaDecrypt(byte[] data, string key)
    {
        var keyBytes = Convert.FromBase64String(key);
        using var rsa = RSA.Create();
        rsa.ImportRSAPrivateKey(keyBytes, out _);
        return rsa.Decrypt(data, RSAEncryptionPadding.Pkcs1);
    }

    private static byte[] DecodeToken(string token)
    {
        var normalized = token.Trim().Replace('-', '+').Replace('_', '/');
        normalized = normalized.PadRight(normalized.Length + (4 - normalized.Length % 4) % 4, '=');
        return Convert.FromBase64String(normalized);
    }

    private static byte[] EncryptEcb(byte[] data, byte[] key)
    {
        using var aes = Aes.Create();
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.None;
        aes.Key = key;
        return aes.EncryptEcb(data, PaddingMode.None);
    }

    private async Task HeartbeatCircleAsync(int generation)
    {
        while (_connected && generation == _connectionGeneration && !_lifetimeCts.IsCancellationRequested)
        {
            try
            {
                var hasQueued = await _sendSignal.WaitAsync(TimeSpan.FromSeconds(10.0), _lifetimeCts.Token);
                if (!_connected || generation != _connectionGeneration)
                {
                    if (hasQueued && !_sendQueue.IsEmpty)
                    {
                        _sendSignal.Release();
                    }
                    break;
                }
                if (hasQueued)
                {
                    using MemoryStream batch = new();
                    while (_sendQueue.TryDequeue(out var queued))
                    {
                        batch.Write(EncodeVarInt((uint)queued.Length));
                        batch.Write(queued);
                    }
                    if (batch.Length > 0)
                    {
                        await SendRawAsync(batch.ToArray());
                    }
                }
                else
                {
                    await HeartbeatAsync();
                    if (_online)
                    {
                        var heartbeatCount = Interlocked.Increment(ref _unrespondedHeartbeatCount);
                        if (heartbeatCount == 3)
                        {
                            await Task.Delay(TimeSpan.FromSeconds(2.0), _lifetimeCts.Token);
                            if (_unrespondedHeartbeatCount >= 3 && generation == _connectionGeneration)
                            {
                                Logger.Warning("Link server fake dead detected after {Count} unanswered heartbeats.", heartbeatCount);
                                _ = ReconnectAsync();
                                break;
                            }
                        }
                    }
                }
            }
            catch (OperationCanceledException) when (_lifetimeCts.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                Logger.Warning(exception, "Heartbeat failed.");
                _ = ReconnectAsync();
                break;
            }
        }
    }

    private async Task HeartbeatAsync()
    {
        await SendRawAsync(new byte[1]);
    }

    private async Task SendMessageAsync(byte[] data)
    {
        await _encryptLock.WaitAsync(_lifetimeCts.Token);
        try
        {
            if (_handshake)
            {
                _encryptChaCha!.ProcessBytes(data, 0, data.Length, data, 0);
            }
            _sendQueue.Enqueue(data);
            _sendSignal.Release();
        }
        finally
        {
            _encryptLock.Release();
        }
    }

    public async Task SendAsync(int serverId, string method, object data)
    {
        if (!_online)
        {
            throw new InvalidOperationException("移动端 Link Server 尚未登录");
        }
        await SendPacketAsync(serverId, method, Encoding.UTF8.GetBytes(JsonSerializer.Serialize(data)));
    }

    public Task GameStartAsync(EntityRentalGameItem server)
    {
        var game_info = JsonSerializer.Serialize(new
        {
            gameType = "RentalGame",
            id = server.EntityId,
            room_name = server.Name,
            min_level = server.MinLevel,
            res_name = server.Name
        });
        return SendAsync(0, "GameStart", new
        {
            strict_mode = true,
            game_id = server.EntityId,
            game_type = 10,
            game_info = game_info,
            play_iids = Array.Empty<string>(),
            is_free_play = false
        });
    }

    private async Task SendPacketAsync(int serverId, string method, byte[] payload)
    {
        if (Encoding.ASCII.GetByteCount(method) > 255)
        {
            throw new ArgumentOutOfRangeException(nameof(method));
        }
        using MemoryStream stream = new();
        stream.Write(EncodeVarInt((uint)serverId));
        stream.WriteByte(0);
        stream.WriteByte((byte)method.Length);
        stream.Write(Encoding.ASCII.GetBytes(method));
        stream.Write(payload);
        await SendMessageAsync(stream.ToArray());
    }

    private async Task SendRawAsync(byte[] data)
    {
        await _sendLock.WaitAsync(_lifetimeCts.Token);
        try
        {
            await _client.GetStream().WriteAsync(data, _lifetimeCts.Token);
        }
        finally
        {
            _sendLock.Release();
        }
    }

    private async Task ReceiveAsync(TcpClient client, int generation)
    {
        try
        {
            while (_connected && generation == _connectionGeneration)
            {
                var buffer = new byte[4096];
                await ReceiveDataAsync(client, generation, buffer);
            }
        }
        catch (Exception ex) when (ex is EndOfStreamException || ex is IOException)
        {
            if (generation == _connectionGeneration)
            {
                _handshakeTcs?.TrySetException(ex);
                _authenticationTcs?.TrySetException(ex);
                CloseConnection();
                Logger.Debug("Auth server disconnected.");
                if (!_disposed)
                {
                    _ = ReconnectAsync();
                }
            }
        }
        catch (Exception exception)
        {
            if (generation == _connectionGeneration)
            {
                _handshakeTcs?.TrySetException(exception);
                _authenticationTcs?.TrySetException(exception);
                CloseConnection();
                Logger.Error(exception, "An error occurred while listening on the auth server.");
                if (!_disposed)
                {
                    _ = ReconnectAsync();
                }
            }
        }
    }

    private async Task ReceiveDataAsync(TcpClient client, int generation, byte[] buffer)
    {
        var read = await client.GetStream().ReadAsync(buffer, _lifetimeCts.Token);
        if (generation != _connectionGeneration)
        {
            return;
        }
        if (read == 0)
        {
            throw new EndOfStreamException();
        }
        _buffer.AddRange(buffer.Take(read));
        while (generation == _connectionGeneration)
        {
            if (!_handshake)
            {
                if (_buffer.Count < 256)
                {
                    break;
                }
                byte[] encryptedR2 = [.. _buffer.GetRange(0, 256)];
                _buffer.RemoveRange(0, 256);
                CompleteHandshake(encryptedR2);
                continue;
            }
            if (!TryDecodeVarInt(_buffer, out var length, out var bytesRead))
            {
                break;
            }
            if (length < 0)
            {
                throw new InvalidDataException("收到负数数据包长度");
            }
            if (_buffer.Count < bytesRead + length)
            {
                break;
            }
            _buffer.RemoveRange(0, bytesRead);
            byte[] data = [.. _buffer.GetRange(0, length)];
            _buffer.RemoveRange(0, length);
            try
            {
                if (await ReceiveControlDataAsync(data))
                {
                    break;
                }
            }
            catch (Exception exception) when (_deferredReconnectGeneration == generation)
            {
                Logger.Debug(exception, "Ignoring a mobile Link frame while a deferred reconnect is pending.");
            }
        }
    }

    private async Task<bool> ReceiveControlDataAsync(byte[] data)
    {
        if (data.Length == 0)
        {
            return false;
        }
        var cipherPreview = Convert.ToHexString(data.AsSpan(0, Math.Min(data.Length, 24)));
        _decryptChaCha!.ProcessBytes(data, 0, data.Length, data, 0);
        if (!TryDecodeVarInt(data, out var serverId, out var offset) || data.Length < offset + 2)
        {
            throw new InvalidDataException($"移动端认证响应头不完整: length={data.Length}, cipher={cipherPreview}, plain={Convert.ToHexString(data.AsSpan(0, Math.Min(data.Length, 24)))}");
        }
        var flags = data[offset++];
        var methodLength = data[offset++];
        if (data.Length < offset + methodLength)
        {
            throw new InvalidDataException($"移动端认证响应方法名不完整: length={data.Length}, serverId={serverId}, flags=0x{flags:X2}, methodLength={methodLength}, cipher={cipherPreview}, plain={Convert.ToHexString(data.AsSpan(0, Math.Min(data.Length, 24)))}");
        }
        var method = Encoding.ASCII.GetString(data, offset, methodLength);
        offset += methodLength;
        Memory<byte> payload = data.AsMemory(offset);
        Logger.Debug("Received mobile Link frame: Length={Length}, ServerId={ServerId}, Flags=0x{Flags:X2}, Method={Method}, PayloadLength={PayloadLength}.",
        [
            data.Length,
            serverId,
            flags,
            method,
            payload.Length
        ]);
        using var json = JsonDocument.Parse(payload);
        var code = (json.RootElement.TryGetProperty("code", out JsonElement codeEl) ? codeEl.GetInt32() : (-1));
        Interlocked.Exchange(ref _unrespondedHeartbeatCount, 0);
        if ((flags & 2) != 0)
        {
            var delay = TimeSpan.FromSeconds(Random.Shared.Next(5, 606));
            ScheduleDeferredReconnect(delay);
            Logger.Information("Mobile Link server scheduled a reconnect via {Method}; current connection remains active for {Delay}.", method, delay);
            return false;
        }
        if (code == 16777222)
        {
            ScheduleDeferredReconnect(TimeSpan.FromMinutes(1.0));
            return false;
        }
        if (method == "LoginV2" && code == 0)
        {
            _online = true;
            _authenticationTcs?.TrySetResult();
            return false;
        }
        if (method != "LoginV2")
        {
            Func<int, string, JsonElement, Task>? handler = MessageReceived;
            JsonElement payloadClone = json.RootElement.Clone();
            if (handler != null)
            {
                await handler(serverId, method, payloadClone);
            }
            return false;
        }
        _authenticationTcs?.TrySetException(new AuthenticationException($"移动端认证失败: (0x{code:X}) {code}"));
        ScheduleDeferredReconnect(TimeSpan.FromSeconds(Random.Shared.Next(0, 6)));
        return false;
    }

    private void CompleteHandshake(byte[] encryptedR2)
    {
        _r2Key = RsaDecrypt(encryptedR2, "MIIEpAIBAAKCAQEAx/Ipxphk+HO16oMY8HBOpauKgrdBnuQpH3LhJzsEkgYVK88ObW8w5ts3e0+UWCRJYoCwxPT2CPKeUvJr86gt3ajaOSXEej9iudOUcU6C5bARmkET5EXGvRLH7dnqJt0X2oGUG7H4Okit8+4UydcbjLs3VfXZba73+zqVUWhJPnpm5bnVzrsqu/mDo/EuClH9zp8oWz2RQfyCdVPtCwmY8wg/nrrUZNVV/AbgchuTedUHgs0IQ7eqUEZTVWrUFkkv82OvWUlu2RFxfFw4e9cTzEJJVPGxLmowFpFNKzp206jP3uL23VdnHrI8m4CGOqIlyfXgfCfIu/NxbLnzRnbQpQIDAQABAoIBAEvGXciy1olGKOpAVsJAfb3RfgO9+bOC2obdnbClcDz66ykYJmqY2hqTd7pW1Wx2DA21ochy4Y9Qi2n6D6le0ksQA+vmgUinHv43zikGzRrJGFKyWRyIySG8rWJZ1KB35+NaekvorZ9BDhPE5cH8sKcsCHOeYZFs3vQqJo6cjC2NwBSC+8HzeO+Btcgz88FX46tFvNokeGuJqZEEcfhss5dggEdHiUKTJsRXIdxwXqnYv08uPEzn/ogsnCBc5+ujwwds2qxiua599J8lY5KbB3/kBVqtea2MYUX/JUNEAIQRm7ygJ0DJJKRjPO0vYnkxXWC2waY5cRBpKQiTmJVwvf0CgYEA7xA8816Y42zRk5eU1ngmVX1GEoVkK6wf0obIgSMHlrwKl5u4rb3Vu8qGIPZ/OPw6zIr+sfAmsR2hFy6mAjQrLsGoGmegU1s6Ogr5fqMw55/OWv7tEhfI+myX2N9xw9IpodBsFfvd8yDDMmByiFtFx1oGu41VbbAJZdvsdlBIyV8CgYEA1hx5DspkRth44zIzgV+7EmCRSghCJ0c85MJwohpXX2wKg09gWm9AuuH74DEo0akIZGIRUZqxelMh3dc/mKmQmoMRbfMJojb7fytw3CtZEDNiXXDBtrZW2FFrwixK8XzFCKjYxwqOCt+kYbQcCz7MABWUb+heUxH+QMYtXTRr8HsCgYEAqup6GSktt5NKNvItmDQofABng8BYgJy716FDYogv2cWw8PmFTLonP+6ofJKfHJfAVhKdy4u9re1YCaHxUCwKH5CW5eHmjxHvDCZif/aedUsclpQh3EijCN9wpL4DsRPlben8DK+Y3EU1KSQpXnGa7s7fd2GxjQ1JesiEQ4Zcs5MCgYEAkdfpOgLw1TUk+xU58jkkMztmG/iOHzUuLGCp2jF5LH1ql9Ecv90iSWofaLHzrQSnu8D1LRHjLICuA+9X2YQ/BJCc8bjn6f/rxc7wXHiGfTuTGDTzLqL7evPTI/uJvP6RM/nXV5U/9fYqgYbux1YqHTCV4Lh2b71E5BhZ1DAeCjsCgYA5taKd1CCN1KyflOpiDJPskQSBdF9wO+P+dUdmFZDNccUFk2rNQ63idcH/n2L258Wf9SiI2dDjaaxUEetP3Ei75eHf4ixw22zlZ/kl+/BPWBdmTb+22xzoVMnt/ya/kvEC27/GAbrV4v+c5WFTs+ExWWkYbrpYJ6LnxAHiNf7/Uw==");
        if (_r2Key.Length != 16)
        {
            throw new CryptographicException($"服务端握手密钥长度不合法: {_r2Key.Length}");
        }
        _encryptChaCha = new ChaChaX([.. _r1Key, .. _r2Key], ChaChaX.ChaChaIv, 8, forEncryption: true);
        _decryptChaCha = new ChaChaX([.. _r2Key, .. _r1Key], ChaChaX.ChaChaIv, 8, forEncryption: false);
        _handshake = true;
        _handshakeTcs?.TrySetResult();
    }

    private static byte[] EncodeVarInt(uint value)
    {
        var list = new List<byte>(5);
        do
        {
            var b = (byte)(value & 0x7F);
            value >>= 7;
            if (value != 0)
            {
                b |= 0x80;
            }
            list.Add(b);
        }
        while (value != 0);
        return [.. list];
    }

    private static bool TryDecodeVarInt(IReadOnlyList<byte> data, out int value, out int bytesRead)
    {
        value = 0;
        bytesRead = 0;
        for (var i = 0; i < Math.Min(data.Count, 5); i++)
        {
            var b = data[i];
            value |= (b & 0x7F) << 7 * i;
            bytesRead++;
            if ((b & 0x80) == 0)
            {
                return true;
            }
        }
        if (data.Count >= 5)
        {
            throw new InvalidDataException("VarInt 长度超过 5 字节");
        }
        return false;
    }

    private void CloseConnection()
    {
        _connected = false;
        _handshake = false;
        _online = false;
        _encryptChaCha = null;
        _decryptChaCha = null;
        _r1Key = [];
        _r2Key = [];
        _handshakeTcs = null;
        _authenticationTcs = null;
        Interlocked.Exchange(ref _unrespondedHeartbeatCount, 0);
        _buffer.Clear();
        while (_sendQueue.TryDequeue(out _))
        {
        }
        while (_sendSignal.Wait(0))
        {
        }
        _sendSignal.Release();
        _client.Close();
    }

    private void Disconnect()
    {
        if (!_disposed)
        {
            _disposed = true;
            _lifetimeCts.Cancel();
            _connectionGeneration++;
            CloseConnection();
        }
    }

    public void Dispose()
    {
        Disconnect();
        _lifetimeCts.Dispose();
        GC.SuppressFinalize(this);
    }
}
