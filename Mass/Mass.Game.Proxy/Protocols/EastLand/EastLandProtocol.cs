using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Mass.Application.Event;
using Mass.Common.Extensions;
using Mass.Game.Proxy.Minecraft.Events;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Minecraft.Protocol;
using Serilog;

namespace Mass.Game.Proxy.Protocols.EastLand;

public class EastLandProtocol : Protocol
{
    private static ILogger Logger { get; } = Log.Logger.Category("EastLand");

    public byte[]? ClientKey { get; set; }

    [SubscribeEvent]
    public void OnServerPluginMessage(EventServerPluginMessage @event)
    {
        var packet = @event.Packet;
        Logger.Debug("[S=>C] {Channel}", packet.Channel);
        if (packet.Channel != "eastlandanticheat") return;
        var byteBuffer = packet.Data.Copy();
        try
        {
            var eastLandPacket = byteBuffer.ReadEastLandPacket();
            if (eastLandPacket.Id == 0)
            {
                var clientKey = Decrypt("97a19f682c416741"u8.ToArray(), eastLandPacket.Data);
                ClientKey = clientKey;
                Logger.Debug("ClientKey: {ClientKey}", Encoding.ASCII.GetString(ClientKey));
            }
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Failed to handle EastLand packet.");
        }
        finally
        {
            byteBuffer.Release();
        }
    }

    private static byte[] Decrypt(byte[] key, byte[] data)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.PKCS7;
        using var cryptoTransform = aes.CreateDecryptor();
        return cryptoTransform.TransformFinalBlock(data, 0, data.Length);
    }

    public static byte[] Decompress(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes, false);
        using var gZipStream = new GZipStream(stream, CompressionMode.Decompress);
        using MemoryStream memoryStream = new();
        gZipStream.CopyTo(memoryStream);
        return memoryStream.ToArray();
    }

    [SubscribeEvent]
    public void OnClientPluginMessage(EventClientPluginMessage @event)
    {
        var packet = @event.Packet;
        Logger.Debug("[C=>S] {Channel}", packet.Channel);
        if (packet.Channel != "eastlandanticheat") return;
        var byteBuffer = packet.Data.Copy();
        try
        {
            var eastLandPacket = byteBuffer.ReadEastLandPacket();
            if (eastLandPacket.Id == 1)
            {
                var bytes = Decrypt(ClientKey!, Decompress(eastLandPacket.Data));
                var propertyValue = Encoding.UTF8.GetString(bytes);
                Logger.Debug("Message: {Message}", propertyValue);
                @event.SetCanceled(true);
            }
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Failed to handle EastLand packet.");
        }
        finally
        {
            byteBuffer.Release();
        }
    }

    [SubscribeEvent]
    public static void OnConnectServer(EventConnectServer @event)
    {
    }
}
