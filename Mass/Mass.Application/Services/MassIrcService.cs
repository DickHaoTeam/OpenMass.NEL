using System;
using System.Net.Http;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using Mass.Application.Constants;
using Mass.Application.Event;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Mass.Domain.Entities.Mass;
using Microsoft.AspNetCore.Http.Connections.Client;
using Microsoft.AspNetCore.SignalR.Client;
using Serilog;

namespace Mass.Application.Services;

public class MassIrcService
{
    private HubConnection? _connection;

    private bool _connected;

    private static ILogger Logger { get; } = Log.Logger.Category("IRC");

    public static MassIrcService Instance { get; } = new();

    public event Func<EntityMassContent[], Task>? ResultContent;

    public async Task ConnectAsync()
    {
        _connection = new HubConnectionBuilder().WithUrl(MassStore.MassHost + "/api/irc", (HttpConnectionOptions options) =>
        {
            options.AccessTokenProvider = async () => await MassService.Instance.GetIrcTokenAsync();
            options.HttpMessageHandlerFactory = (HttpMessageHandler handler) =>
            {
                if (handler is HttpClientHandler httpClientHandler)
                {
                    httpClientHandler.Proxy = WebProxyHelper.CreateProxied(MassStore.MassServer);
                    httpClientHandler.UseProxy = httpClientHandler.Proxy != null;
                }
                return handler;
            };
            options.WebSocketFactory = async (WebSocketConnectionContext context, CancellationToken cancellationToken) =>
            {
                var ws = new ClientWebSocket();
                Uri uri = context.Uri;
                var uriBuilder = new UriBuilder(uri)
                {
                    Host = new Uri(MassStore.MassServer).Host,
                    Scheme = "ws"
                };
                ws.Options.SetRequestHeader("Host", uri.Host);
                ws.Options.SetRequestHeader("Authorization", "Bearer " + await options.AccessTokenProvider());
                ws.Options.SetRequestHeader(MassStore.VersionName, AssemblyHelper.Version);
                await ws.ConnectAsync(uriBuilder.Uri, cancellationToken);
                return ws;
            };
        }).WithAutomaticReconnect().Build();
        _connection.On("LoginResult", (bool success, string msg) =>
        {
            if (success)
            {
                Logger.Information("Login successful.");
                _connected = true;
            }
            else
            {
                Logger.Information("Login failed: {Message}.", msg);
            }
        });
        _connection.On("Message", (string user, string rank, string msg) =>
        {
            EventBus.Instance.CallBack(new EventIrcMessage(user, rank, msg));
        });
        _connection.On("SystemMessage", (string message) =>
        {
            EventBus.Instance.CallBack(new EventIrcSystemMessage(message));
        });
        _connection.On("PaymentResult", (string orderNumber) =>
        {
            EventBus.Instance.CallBack(new EventPayResult(orderNumber));
        });
        _connection.On("ResultContent", (EntityMassContent[] contents) =>
        {
            ResultContent?.Invoke(contents);
        });
        _connection.Reconnecting += (Exception? _) =>
        {
            _connected = false;
            Logger.Debug("Attempting to reconnect.");
            return Task.CompletedTask;
        };
        _connection.Reconnected += (string? _) =>
        {
            Logger.Debug("Reconnection successful.");
            return Task.CompletedTask;
        };
        _connection.Closed += (Exception? e) =>
        {
            Logger.Error(e, "Connection lost.");
            return Task.CompletedTask;
        };
        await _connection.StartAsync(default);
        Logger.Information("Connection established successfully.");
    }

    public async Task DisconnectAsync()
    {
        if (_connection != null) await _connection.StopAsync(default);
        _connected = false;
        Logger.Information("Disconnected from IRC service.");
    }

    public async Task SendMessageAsync(string message)
    {
        if (_connected && _connection != null)
        {
            await _connection.InvokeAsync("Message", message);
        }
        else
        {
            EventBus.Instance.CallBack(new EventIrcSystemMessage("发送消息失败，连接尚未就绪"));
        }
    }
}
