using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.WebSockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Mass.Application.Desktop;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Mass.Game.Launcher.Entities;
using Serilog;

namespace Mass.Game.Launcher.Java.LanGame;

public class WebRtc(DesktopSession session, string url) : IDisposable
{
    public static readonly ILogger Logger = Log.Logger.Category("WebRtc");

    private static readonly object GlobalLock = new();

    private static bool _sslInitialized;

    private readonly ClientWebSocket _socket = new();

    private bool _compression;

    private TaskCompletionSource? _handshakeTcs;

    private EntityTurnAuthServer _turnAuthServer = null!;

    private long _expirationTimestamp;

    private readonly Dictionary<string, nint> _peerHandles = [];

    private readonly Dictionary<string, List<EntityWebSocketMessage>> _pendingSignalsByPeer = [];

    private readonly Dictionary<nint, List<GCHandle>> _gcHandlesByHandle = [];

    private readonly Dictionary<nint, WebRtcCompressor> _compressorsByHandle = [];

    private readonly Dictionary<string, PendingBuffer> _pendingDataByPeer = [];

    private string? _currentRemoteId;

    public event Action<string>? OnDataChannelOpen;

    public event Action<Exception>? OnDataChannelError;

    public event Action<string>? OnDataChannelClose;

    public event Action<string, byte[]>? OnBinaryMessage;

    public void Dispose()
    {
        try
        {
            _socket.Dispose();
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Error dispose socket");
        }
        try
        {
            foreach (var value in _peerHandles.Values)
            {
                WebRtcNative.Quit(value);
            }
        }
        catch (Exception exception2)
        {
            Logger.Error(exception2, "Error quit web rtc");
        }
        GC.SuppressFinalize(this);
    }

    public void SetCompressionEnabled(bool enabled)
    {
        Logger.Debug("Compression {State}.", enabled ? "enabled" : "disabled");
        _compression = enabled;
    }

    public async Task ConnectSignalServerAsync()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10.0));
        _handshakeTcs = new TaskCompletionSource();
        await _socket.ConnectAsync(new Uri(url), CancellationToken.None);
        Logger.Debug("Connected to signal server at {Url}.", url);
        _ = ReceiveLoopAsync();
        Logger.Debug("Waiting for handshake (TURN auth).");
        await _handshakeTcs.Task;
        Logger.Debug("Handshake complete. TURN servers: {Count}, expires in {Seconds}s.", _turnAuthServer.TurnAuthServers.Count, _turnAuthServer.ExpirationInSeconds);
    }

    public void StartWebRtc(string peerId = "Any")
    {
        Logger.Debug("Scheduling WebRTC install for peer {PeerId}.", peerId);
        Task.Run(() =>
        {
            InstallWebRtc(peerId);
        }).ContinueWith((Task t) =>
        {
            if (t.Exception != null)
            {
                Logger.Error(t.Exception, "Failed to start WebRTC.");
                OnDataChannelError?.Invoke(t.Exception);
            }
        }, TaskContinuationOptions.OnlyOnFaulted);
    }

    private void InstallWebRtc(string peerId)
    {
        Logger.Debug("InstallWebRtc started for peer {PeerId}.", peerId);
        nint handle;
        lock (GlobalLock)
        {
            if (!_sslInitialized)
            {
                Logger.Debug("Initializing SSL (first time).");
                WebRtcNative.InitializeSSL();
                _sslInitialized = true;
            }
            handle = WebRtcNative.CreateConductor(peerId);
            Logger.Debug("Conductor created. Handle={Handle}, PeerId={PeerId}.", handle, peerId);
            foreach (EntityTurnResponse server in _turnAuthServer.TurnAuthServers)
            {
                foreach (var serverUrl in server.Urls)
                {
                    Logger.Debug("Adding TURN server config: Url={Url}, Username={Username}.", serverUrl, server.Username);
                    WebRtcNative.AddServerConfig(handle, serverUrl, server.Username, server.Password);
                }
            }
            Logger.Debug("Initializing peer connection. Handle={Handle}.", handle);
            WebRtcNative.InitializePeerConnection(handle);
            RegisterCallback<WebRtcNative.DataBinaryMessageCallback>(handle, DataBinaryMessageCallback, WebRtcNative.RegisterOnDataBinaryMessageCallback);
            RegisterCallback<WebRtcNative.IceCandidateCallback>(handle, IceCandidateCallback, WebRtcNative.RegisterOnIceCandidateCallback);
            RegisterCallback<WebRtcNative.DataChannelStateChangeCallback>(handle, DataChannelOpenCallback, WebRtcNative.RegisterOnDataChannelOpenCallback);
            RegisterCallback<WebRtcNative.DataChannelStateChangeCallback>(handle, DataChannelCloseCallback, WebRtcNative.RegisterOnDataChannelCloseCallback);
            RegisterCallback<WebRtcNative.SuccessCallback>(handle, SuccessCallback, WebRtcNative.RegisterOnSuccessCallback);
            Logger.Debug("All native callbacks registered. Handle={Handle}.", handle);
            if (_compression)
            {
                _compressorsByHandle[handle] = new WebRtcCompressor();
                Logger.Debug("Compressor created for Handle={Handle}.", handle);
            }
            _peerHandles[peerId] = handle;
            Logger.Debug("PeerHandle registered. PeerId={PeerId}, Handle={Handle}.", peerId, handle);
            if (!string.IsNullOrEmpty(_currentRemoteId) && _currentRemoteId != peerId)
            {
                Logger.Debug("Also mapping currentRemoteId={RemoteId} to Handle={Handle}.", _currentRemoteId, handle);
                _peerHandles[_currentRemoteId] = handle;
            }
            if (_pendingDataByPeer.TryGetValue(peerId, out var pending))
            {
                Logger.Debug("Clearing pending data buffer for PeerId={PeerId}, Length={Length}.", peerId, pending.Length);
                pending.Clear();
            }
            var pendingPeers = _pendingSignalsByPeer.Keys.ToList();
            if (pendingPeers.Count > 0)
            {
                Logger.Debug("Flushing {Count} pending signal peer(s): [{Keys}].", pendingPeers.Count, string.Join(", ", pendingPeers));
                foreach (var key in pendingPeers)
                {
                    List<EntityWebSocketMessage> signals = _pendingSignalsByPeer[key];
                    Logger.Debug("Replaying {Count} pending signal(s) for peer {Key}.", signals.Count, key);
                    foreach (EntityWebSocketMessage signal in signals)
                    {
                        HandleSessionDescription(handle, signal);
                    }
                }
                _pendingSignalsByPeer.Clear();
            }
        }
        Logger.Debug("Entering WebRtcNative.Run loop. Handle={Handle}.", handle);
        WebRtcNative.Run(handle);
        Logger.Debug("WebRtcNative.Run exited. Handle={Handle}. Waiting 2s before cleanup.", handle);
        Thread.Sleep(2000);
        Logger.Debug("Releasing pinned callbacks. Handle={Handle}.", handle);
        ReleasePinnedCallbacks(handle);
        if (_compressorsByHandle.TryGetValue(handle, out var compressor))
        {
            Logger.Debug("Resetting and removing compressor. Handle={Handle}.", handle);
            compressor.Reset();
            _compressorsByHandle.Remove(handle);
        }
        Logger.Debug("Deleting conductor. Handle={Handle}.", handle);
        WebRtcNative.DeleteConductor(handle);
        Logger.Debug("InstallWebRtc complete. PeerId={PeerId}.", peerId);
    }

    private async Task ReceiveLoopAsync()
    {
        Logger.Debug("ReceiveLoop started. SocketState={State}.", _socket.State);
        while (_socket.State == WebSocketState.Open)
        {
            try
            {
                await ReceiveAsync();
            }
            catch (EndOfStreamException)
            {
                Logger.Debug("Signal server disconnected.");
                break;
            }
            catch (Exception exception)
            {
                Logger.Error(exception, "An error occurred while listening on the signal server.");
            }
        }
        Logger.Debug("ReceiveLoop exited. SocketState={State}.", _socket.State);
    }

    private async Task ReceiveAsync()
    {
        var buffer = ArrayPool<byte>.Shared.Rent(4096);
        using MemoryStream ms = new();
        WebSocketReceiveResult result;
        do
        {
            result = await _socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                throw new TaskCanceledException();
            }
            if (result.MessageType != WebSocketMessageType.Text)
            {
                throw new ArgumentException($"[WebRTC] Unknown message type: {result.MessageType}");
            }
            ms.Write(buffer, 0, result.Count);
        }
        while (!result.EndOfMessage);
        var json = Encoding.UTF8.GetString(ms.ToArray());
        Logger.Debug("Signal message received. Length={Length} bytes.", ms.Length);
        var message = JsonHelper.Deserialize<EntityWebSocketMessage>(json);
        if (message == null)
        {
            Logger.Warning("Failed to deserialize signal message.");
            return;
        }
        if (message.Message.Contains("Username"))
        {
            Logger.Debug("Received TURN auth message from server.");
            try
            {
                _turnAuthServer = JsonHelper.Deserialize<EntityTurnAuthServer>(message.Message) ?? throw new InvalidOperationException("TURN auth payload was null.");
                _expirationTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + _turnAuthServer.ExpirationInSeconds;
                Logger.Debug("TURN auth parsed. Servers={Count}, ExpiresAt={Timestamp}.", _turnAuthServer.TurnAuthServers.Count, _expirationTimestamp);
                _handshakeTcs?.SetResult();
            }
            catch (Exception exception)
            {
                Logger.Error(exception, "Failed to parse TURN auth message.");
                _handshakeTcs?.SetException(exception);
            }
        }
        else if (!message.Message.Contains("offer") && !message.Message.Contains("answer") && !message.Message.Contains("ice_candidate") && !message.Message.Contains("reconnect"))
        {
            Logger.Debug("Unrecognized signal message content. From={From}.", message.From);
        }
        else
        {
            var kind = (message.Message.Contains("offer") ? "offer" : (message.Message.Contains("answer") ? "answer" : (message.Message.Contains("ice_candidate") ? "ice_candidate" : "reconnect")));
            Logger.Debug("Routing signal message. From={From}, To={To}, Type={Type}.", message.From, message.To, kind);
            HandleSignalMessage(message);
        }
    }

    private void HandleSignalMessage(EntityWebSocketMessage signal)
    {
        Logger.Debug("HandleSignalMessage. From={From}.", signal.From);
        nint handle;
        lock (GlobalLock)
        {
            handle = GetHandle(signal.From);
            if (handle == IntPtr.Zero)
            {
                Logger.Debug("No handle found for peer {From}. Queuing signal as pending.", signal.From);
                _pendingSignalsByPeer.TryAdd(signal.From, []);
                _pendingSignalsByPeer[signal.From].Add(signal);
                if (signal.Message.Contains("offer"))
                {
                    _currentRemoteId = signal.From;
                    Logger.Debug("Recorded currentRemoteId={RemoteId} from pending offer.", _currentRemoteId);
                }
                return;
            }
            Logger.Debug("Resolved handle {Handle} for peer {From}. Registering mapping.", handle, signal.From);
            _peerHandles.TryAdd(signal.From, handle);
        }
        HandleSessionDescription(handle, signal);

        nint GetHandle(string from)
        {
            if (_peerHandles.TryGetValue(from, out var value) && value != IntPtr.Zero)
            {
                return value;
            }
            if (_peerHandles.TryGetValue("Any", out value) && value != IntPtr.Zero)
            {
                return value;
            }
            return _peerHandles.Values.FirstOrDefault((nint i) => i != IntPtr.Zero);
        }
    }

    private void HandleSessionDescription(nint handle, EntityWebSocketMessage signal)
    {
        var desc = JsonHelper.Deserialize<EntitySessionDescription>(signal.Message);
        if (desc == null)
        {
            Logger.Warning("Failed to deserialize session description.");
            return;
        }
        Logger.Debug("HandleSessionDescription. Handle={Handle}, Type={Type}, From={From}.", handle, desc.Type, signal.From);
        if (desc.Type == "offer")
        {
            _currentRemoteId = signal.From;
            Logger.Debug("Processing offer. Setting currentRemoteId={RemoteId}, SdpLength={Length}.", _currentRemoteId, desc.Sdp.Length);
            WebRtcNative.OnOfferRequest(handle, desc.Sdp);
        }
        else if (desc.Type == "answer")
        {
            Logger.Debug("Processing answer. SdpLength={Length}.", desc.Sdp.Length);
            WebRtcNative.OnOfferReply(handle, desc.Type, desc.Sdp);
        }
        else if (desc.Type == "ice_candidate")
        {
            Logger.Debug("Processing ICE candidate. Mid={Mid}, Index={Index}.", desc.Mid, desc.Index);
            _ = RetrySetIceCandidateAsync(handle, desc);
        }
        else
        {
            Logger.Warning("Unknown description type: {Type}", desc.Type);
        }
    }

    private async Task RetrySetIceCandidateAsync(nint handle, EntitySessionDescription desc, int retryCount = 5)
    {
        Logger.Debug("AddIceCandidate attempt. Handle={Handle}, Mid={Mid}, Index={Index}, RetriesLeft={Retries}.", handle, desc.Mid, desc.Index, retryCount);
        var added = WebRtcNative.AddIceCandidate(handle, desc.Mid, desc.Index, desc.Sdp);
        if (!added && retryCount > 0)
        {
            Logger.Debug("AddIceCandidate failed. Will retry in 1s. RetriesLeft={Retries}.", retryCount - 1);
            await Task.Delay(1000);
            await RetrySetIceCandidateAsync(handle, desc, retryCount - 1);
        }
        else if (!added)
        {
            Logger.Warning("AddIceCandidate failed after all retries. Handle={Handle}, Mid={Mid}.", handle, desc.Mid);
        }
        else
        {
            Logger.Debug("AddIceCandidate succeeded. Handle={Handle}, Mid={Mid}.", handle, desc.Mid);
        }
    }

    private void ReleasePinnedCallbacks(nint handle)
    {
        if (_gcHandlesByHandle.TryGetValue(handle, out var handles))
        {
            Logger.Debug("Releasing {Count} pinned callback(s) for Handle={Handle}.", handles.Count, handle);
            foreach (GCHandle item in handles)
            {
                item.Free();
            }
            _gcHandlesByHandle.Remove(handle);
        }
        else
        {
            Logger.Debug("No pinned callbacks to release for Handle={Handle}.", handle);
        }
    }

    private void RegisterCallback<T>(nint handle, T callback, Action<nint, T> register) where T : Delegate
    {
        Logger.Debug("Registering callback {CallbackType} for Handle={Handle}.", typeof(T).Name, handle);
        var item = GCHandle.Alloc(callback);
        if (!_gcHandlesByHandle.TryGetValue(handle, out var list))
        {
            list = [];
            _gcHandlesByHandle[handle] = list;
        }
        list.Add(item);
        register(handle, callback);
    }

    private void DataBinaryMessageCallback(string peerId, nint dataPtr, int length)
    {
        if (length <= 0)
        {
            return;
        }
        var array = new byte[length];
        Marshal.Copy(dataPtr, array, 0, length);
        if (_compression)
        {
            nint handle;
            lock (GlobalLock)
            {
                _peerHandles.TryGetValue(peerId, out handle);
            }
            if (handle != IntPtr.Zero && _compressorsByHandle.TryGetValue(handle, out var compressor))
            {
                array = compressor.Decompress(array);
            }
        }
        OnBinaryMessage?.Invoke(NormalizePeerId(peerId), array);
    }

    private string NormalizePeerId(string peerId)
    {
        if (peerId == "Any" && !string.IsNullOrEmpty(_currentRemoteId))
        {
            return _currentRemoteId;
        }
        return peerId;
    }

    private void IceCandidateCallback(string peerId, string mid, int index, string sdp)
    {
        Logger.Debug("Local ICE candidate generated. PeerId={PeerId}, Mid={Mid}, Index={Index}.", peerId, mid, index);
        var desc = new EntitySessionDescription
        {
            Type = "ice_candidate",
            Mid = mid,
            Index = index,
            Sdp = sdp
        };
        _ = SendSessionDescriptionAsync(desc, peerId);
    }

    private async Task SendSessionDescriptionAsync(EntitySessionDescription desc, string peerId)
    {
        if (_socket.State != WebSocketState.Open)
        {
            Logger.Debug("SendSessionDescription skipped. Socket not open. State={State}.", _socket.State);
            return;
        }
        var normalized = NormalizePeerId(peerId);
        if (!long.TryParse(normalized, out var to))
        {
            Logger.Debug("SendSessionDescription skipped. PeerId '{PeerId}' is not a valid long.", normalized);
            return;
        }
        var json = JsonHelper.Serialize(new EntityWebSocketMessage
        {
            Type = 1,
            From = session.UserId,
            To = to,
            Message = JsonHelper.Serialize(desc)
        });
        var bytes = Encoding.UTF8.GetBytes(json);
        await _socket.SendAsync(bytes, WebSocketMessageType.Text, endOfMessage: true, CancellationToken.None);
        Logger.Debug("Sent {Type} to peer {To} successfully.", desc.Type, to);
    }

    private void DataChannelOpenCallback(string peerId)
    {
        Logger.Debug("DataChannel opened. PeerId={PeerId}.", peerId);
        lock (GlobalLock)
        {
            var handle = IntPtr.Zero;
            if (_peerHandles.TryGetValue(peerId, out var value) && value != IntPtr.Zero)
            {
                handle = value;
            }
            else if (_peerHandles.TryGetValue("Any", out var anyValue) && anyValue != IntPtr.Zero)
            {
                handle = anyValue;
            }
            if (handle == IntPtr.Zero)
            {
                Logger.Warning("DataChannelOpen: could not resolve handle for PeerId={PeerId}.", peerId);
            }
            else
            {
                _peerHandles[peerId] = handle;
                _peerHandles["Any"] = handle;
                if (!string.IsNullOrEmpty(_currentRemoteId))
                {
                    _peerHandles[_currentRemoteId] = handle;
                }
                Logger.Debug("PeerHandle mappings updated on open. Handle={Handle}, PeerId={PeerId}, RemoteId={RemoteId}.", handle, peerId, _currentRemoteId);
            }
        }
        FlushPendingData(peerId);
        OnDataChannelOpen?.Invoke(NormalizePeerId(peerId));
    }

    private void DataChannelCloseCallback(string peerId)
    {
        Logger.Debug("DataChannel closed. PeerId={PeerId}.", peerId);
        var normalized = NormalizePeerId(peerId);
        OnDataChannelClose?.Invoke(normalized);
        lock (GlobalLock)
        {
            _peerHandles.Remove(peerId);
            _peerHandles.Remove("Any");
            if (!string.IsNullOrEmpty(_currentRemoteId))
            {
                _peerHandles.Remove(_currentRemoteId);
            }
            _pendingSignalsByPeer.Remove(normalized);
            _pendingSignalsByPeer.Remove(peerId);
            _pendingDataByPeer.Remove(normalized);
            _pendingDataByPeer.Remove(peerId);
        }
        Logger.Debug("Cleaned up state after close. PeerId={PeerId}, Key={Key}.", peerId, normalized);
    }

    private void SuccessCallback(string peerId, string type, string sdp)
    {
        Logger.Debug("SuccessCallback. PeerId={PeerId}, Type={Type}, SdpLength={Length}.", peerId, type, sdp.Length);
        if (type == "offer")
        {
            Logger.Debug("Sending local offer to peer {PeerId}.", peerId);
            var desc = new EntitySessionDescription
            {
                Type = "offer",
                Sdp = sdp
            };
            _ = SendSessionDescriptionAsync(desc, peerId);
        }
        else if (type == "answer")
        {
            var target = (string.IsNullOrEmpty(_currentRemoteId) ? peerId : _currentRemoteId);
            Logger.Debug("Sending local answer to peer {TargetPeer} (currentRemoteId={RemoteId}).", target, _currentRemoteId);
            var desc = new EntitySessionDescription
            {
                Type = "answer",
                Sdp = sdp
            };
            _ = SendSessionDescriptionAsync(desc, target);
        }
        else
        {
            Logger.Warning("SuccessCallback received unknown type: {Type}.", type);
        }
    }

    private void FlushPendingData(string peerId)
    {
        var normalized = NormalizePeerId(peerId);
        nint handle;
        PendingBuffer? pending;
        lock (GlobalLock)
        {
            if (!_peerHandles.TryGetValue(peerId, out handle) || handle == IntPtr.Zero)
            {
                _peerHandles.TryGetValue("Any", out handle);
            }
            if (handle == IntPtr.Zero)
            {
                Logger.Debug("FlushPendingData: no handle found. Skipping. PeerId={PeerId}.", peerId);
                return;
            }
            if (!_pendingDataByPeer.TryGetValue(normalized, out pending))
            {
                _pendingDataByPeer.TryGetValue(peerId, out pending);
            }
        }
        if (pending != null && pending.Length > 0)
        {
            Logger.Debug("Flushing {Length} bytes of pending data. PeerId={PeerId}, Handle={Handle}.", pending.Length, peerId, handle);
            var data = pending.ToArray();
            if (!WebRtcNative.GetChannelReady(handle))
            {
                Logger.Debug("Channel not ready. Pending data NOT flushed. PeerId={PeerId}.", peerId);
                return;
            }
            WebRtcNative.DataChannelSendData(handle, data, data.Length);
            pending.Clear();
            Logger.Debug("Pending data flushed successfully. Bytes={Length}.", data.Length);
        }
    }

    public bool SendData(byte[] data, string peerId = "Any")
    {
        var normalized = NormalizePeerId(peerId);
        nint handle;
        lock (GlobalLock)
        {
            if ((!_peerHandles.TryGetValue(peerId, out handle) || handle == IntPtr.Zero) && (!_peerHandles.TryGetValue(normalized, out handle) || handle == IntPtr.Zero) && (!_peerHandles.TryGetValue("Any", out handle) || handle == IntPtr.Zero))
            {
                if (!_pendingDataByPeer.TryGetValue(normalized, out var pending))
                {
                    pending = new PendingBuffer();
                    _pendingDataByPeer[normalized] = pending;
                }
                return pending.Append(data);
            }
        }
        if (!WebRtcNative.GetChannelReady(handle))
        {
            if (!_pendingDataByPeer.TryGetValue(normalized, out var pending))
            {
                pending = new PendingBuffer();
                _pendingDataByPeer[normalized] = pending;
            }
            return pending.Append(data);
        }
        var payload = data;
        if (_compression && _compressorsByHandle.TryGetValue(handle, out var compressor))
        {
            payload = compressor.Compress(data);
        }
        return WebRtcNative.DataChannelSendData(handle, payload, payload.Length);
    }
}
