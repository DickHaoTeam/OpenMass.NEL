using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Mass.Application.Mobile;
using Mass.Application.Mobile.Helpers;
using Mass.Application.Netease;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.Mobile.Entities;
using Serilog;

namespace Mass.Game.Launcher.Cpp;

public class CppGameAuthenticator(MobileSession session, string gameId, EnumGameType type) : IDisposable
{
    private readonly HttpListener _httpListener = new();

    private static ILogger Logger { get; } = Log.Logger.Category("BedrockAuth");

    public void StartListen(int port)
    {
        _httpListener.Prefixes.Add($"http://127.0.0.1:{port}/");
        _httpListener.Start();
        Task.Run(ListenAsync);
    }

    private async Task ListenAsync()
    {
        while (_httpListener.IsListening)
        {
            try
            {
                HttpListenerContext context = await _httpListener.GetContextAsync();
                _ = AcceptAsync(context);
            }
            catch (Exception exception)
            {
                Logger.Error(exception, "An error occurred while listening for Game connections");
            }
        }
    }

    private async Task AcceptAsync(HttpListenerContext context)
    {
        byte[] bytes;
        try
        {
            bytes = await CallBackAsync(context);
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Failed to log in to the authentication service.");
            bytes = [];
        }
        HttpListenerResponse response = context.Response;
        response.AddHeader("Access-Control-Allow-Origin", "*");
        response.AddHeader("Access-Control-Allow-Headers", "Content-Type");
        response.ContentType = "text/html";
        response.ContentLength64 = bytes.Length;
        Stream outputStream = response.OutputStream;
        await outputStream.WriteAsync(bytes, 0, bytes.Length);
        outputStream.Close();
        context.Response.Close();
    }

    private async Task<byte[]> CallBackAsync(HttpListenerContext context)
    {
        if (context.Request.HttpMethod != "POST")
        {
            return [];
        }
        using var reader = new StreamReader(context.Request.InputStream, context.Request.ContentEncoding);
        var dto = JsonHelper.Deserialize<EntityAuthenticationDto>(HttpHelper.DecryptAuthentication((await reader.ReadToEndAsync()).HexToBytes()))
            ?? throw new InvalidDataException("Invalid authentication payload.");
        dto.Bit = "64";
        dto.EngineVersion = session.PatchInfo.EngineVersion;
        var gameTypeName = type switch
        {
            EnumGameType.NetGame => "NetworkGame",
            EnumGameType.ServerGame => "RentalGame",
            _ => throw new System.Runtime.CompilerServices.SwitchExpressionException(type),
        };
        dto.NeteaseSid = gameId + ":" + gameTypeName;
        dto.OsName = "android";
        dto.PatchVersion = session.PatchInfo.PatchVersion;
        dto.UserId = uint.Parse(session.UserId);
        var result = await NeteaseMobile.Instance.AuthenticationAsync(session.UserId, session.Token, dto);
        return Encoding.UTF8.GetBytes(result);
    }

    public void Dispose()
    {
        _httpListener.Stop();
        GC.SuppressFinalize(this);
    }
}
