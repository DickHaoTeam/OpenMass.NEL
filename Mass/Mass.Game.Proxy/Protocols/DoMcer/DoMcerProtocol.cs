using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using DotNetty.Buffers;
using Mass.Application.Event;
using Mass.Common.Extensions;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Minecraft.Protocol;
using Mass.Game.Proxy.Network;
using Serilog;

namespace Mass.Game.Proxy.Protocols.DoMcer;

public class DoMcerProtocol : Protocol
{
    public readonly string ClientId = Guid.NewGuid().ToString();

    private static ILogger Logger { get; } = Log.Logger.Category("DoMCer");

    [SubscribeEvent]
    public void OnServerPluginMessage(EventServerPluginMessage @event)
    {
        var packet = @event.Packet;
        var byteBuffer = packet.Data.Copy();
        try
        {
            switch (packet.Channel)
            {
                case "REGISTER":
                    if (Encoding.UTF8.GetString(byteBuffer.ReadAsBytes(byteBuffer.ReadableBytes))
                        .Contains("CustomSkinLoader"))
                    {
                        Logger.Information("Sending register message");
                        var data2 = Unpooled.Buffer().WriteBytes(Encoding.UTF8.GetBytes(string.Join('\0', "FML|HS",
                            "FML", "FML|MP", "Forge", "CustomSkinLoader", "UView")));
                        Minecraft.SendPluginMessage("REGISTER", data2);
                    }

                    break;
                case "MC|Brand":
                    if (Encoding.UTF8.GetString(byteBuffer.ReadAsBytes(byteBuffer.ReadableBytes))
                        .Contains(" <- dSpigot"))
                    {
                        var data = Unpooled.Buffer().WriteBytes("09666D6C2C666F726765".HexToBytes());
                        Minecraft.SendPluginMessage("MC|Brand", data);
                    }

                    break;
                case "CustomSkinLoader":
                    _ = SendCustomSkin();
                    break;
            }
        }
        finally
        {
            byteBuffer.Release();
        }
    }

    private async Task SendCustomSkin()
    {
        try
        {
            Logger.Information("Sending custom skin message");
            var data = Unpooled.Buffer().WriteBytes("0000000E5061636B6574436C6F7365477569".HexToBytes());
            Minecraft.SendPluginMessage("UView", data);
            data = Unpooled.Buffer().WriteBytes(Encoding.UTF8.GetBytes(ClientId));
            Minecraft.SendPluginMessage("CustomSkinLoader", data);
            await SendImage();
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Failed to send custom skin message");
        }
    }

    private async Task SendImage()
    {
        using HttpClient client = new();
        client.DefaultRequestHeaders.Add("Connection", "keep-alive");
        client.DefaultRequestHeaders.Add("Charset", "UTF-8");
        client.DefaultRequestHeaders.Add("Cache-Control", "no-cache");
        client.DefaultRequestHeaders.Add("Pragma", "no-cache");
        client.DefaultRequestHeaders.Add("User-Agent", "Java/1.8.0_60");
        using MultipartFormDataContent form = new();
        var content =
            "[\"419C05FE9BE71F792B2D76CFC9B67F1ED0FEC7F6\\u0000soundsystem-20120107.jar\",\"070FA623BD47BE6ED9AF84BDD03C8172B188CD8B\\u00004640208077513769652@3@0.jar\",\"99BF196CF2CA7CD630805D1C458ADBE0A99A0006\\u0000config-1.2.1.jar\",\"320A2DFD18513A5F41B4E75729DF684488CBD925\\u0000twitch-6.5.jar\",\"5EB80E4A779F012F4291B46FE0A36ABC357A03BD\\u0000scala-continuations-plugin_2.11.1-1.0.2.jar\",\"EC319FF0AB355F25565B2107A211DB26D2494186\\u0000launchwrapper-1.12.jar\",\"9CE04E34240F674BC72680F8B843B1457383161A\\u0000commons-codec-1.9.jar\",\"0E6647973DF4049A51AFCAE0B1191E887C63B58F\\u0000log4j-api-2.15.1.jar\",\"000FF86C9E10B8EA4DBF8164623D3B6580BA029E\\u00004618827437296985101@3@0.jar\",\"803FF252FEDBD395BAFFD43B37341DC4A150A554\\u0000jna-3.4.0.jar\",\"0BFC353F1258A6FE4DB6A4C546E7F4E49D06BA41\\u0000scala-xml_2.11-1.0.2.jar\",\"A698750C16740FD5B3871425F4CB3BBAA87F529D\\u0000commons-compress-1.8.1.jar\",\"3413ED8D96751B3E9E1A9703FC3D8FD3CD720652\\u00004618419806295460477@3@0.jar\",\"90A3822C38EC8C996E84C16A3477EF632CBC87A3\\u0000commons-lang3-3.3.2.jar\",\"31FBBFF1DDBF98F3AA7377C94D33B0447C646B6E\\u0000httpcore-4.3.2.jar\",\"E9BDD37AE8F111FAA3180A02AB1DBEB9440A8758\\u0000.minecraft\",\"281740B6EBC1C1DAFD65E6F561A54F6EE2423FB5\\u00004663899996118045598@3@0.jar\",\"79846BA34CBD89E2422D74D53752F993DCC2CCAF\\u0000vecmath-1.5.2.jar\",\"D362D58A28F5373B141B9E426E8E160638BFAFCD\\u00004672816195709755108@2@8.jar\",\"0294104AAF1781D6A56A07D561E792C5D0C95F45\\u0000netty-all-4.0.23.Final.jar\",\"81F88CBA916FF220414C9AA3F66BDD9CB07CD327\\u00004672816195671426289@2@8.jar\",\"07190AAD48991720A1FE4B3A3DAF2D35486318EF\\u00004672816195680992971@2@8.jar\",\"7AFE0626116F76479E8FE0A26E8F6D5C11E36695\\u0000scala-swing_2.11-1.0.1.jar\",\"A94B1541B04EB2C231E893F0369A2BD7A88890EB\\u0000scala-continuations-library_2.11-1.0.2.jar\",\"4C72F2E9EAD3F73F63A0D574F13DAF3F4B0338B8\\u00004672816195699798094@2@8.jar\",\"521616DC7487B42BEF0E803BD2FA3FAF668101D7\\u0000lzma-0.0.1.jar\",\"6952FD5954AE64AB03503B3810810A1011F05249\\u00004663899996085643111@3@0.jar\",\"427057882E76D5711AF6BF8008AA2848EFAA4679\\u00004672816195721344264@2@8.jar\",\"D51A7C040A721D13EFDFBD34F8B257B2DF882AD0\\u0000lwjgl_util-2.9.4-nightly-20150209.jar\",\"4333508B8DD8EE72AA4E39AFA713B3A74579B773\\u0000asm-all-5.0.3.jar\",\"CC6A644757AF0CEACCBB4BCBB1B76ACD69084AF1\\u00004626894634154779079@3@0.jar\",\"ADB5FFC55F44B506782CD876BE21FBA6E7303047\\u0000scala-parser-combinators_2.11-1.0.1.jar\",\"4B75825A06139752BD800D9E29C5FD55B8B1B1E4\\u0000netty-1.6.jar\",\"2D9530D0A25DAFFAFFDA7C35037B046B627BB171\\u0000jline-2.13.jar\",\"73E80D0794C39665AEC3F62EEE88CA91676674EF\\u0000librarylwjglopenal-20100824.jar\",\"39C7796B469A600F72380316F6B1F11DB6C2C7C4\\u0000jinput-2.0.5.jar\",\"42CCAF4761F0DFDFA805C9E340D99A755907E2DD\\u0000trove4j-3.0.3.jar\",\"076689F7AC17DB3F03E95BB2EF161CBBF959F6FA\\u0000forge-1.8.9-11.15.1.1722.jar\",\"B94D6EA6A821CE5BFE2C1048710A8DD93857884C\\u0000akka-actor_2.11-2.3.3.jar\",\"A60A5E993C98C864010053CB901B7EAB25306568\\u0000gson-2.2.4.jar\",\"B46E2EC31CDC1F02923F8C0374671D6D5884CD3E\\u00004618424574399199550@3@0.jar\",\"F5A1492D1AA29054455685AC959172852076AC22\\u0000javassist-1.12.jar\",\"697517568C68E78AE0B4544145AF031C81082DFE\\u0000lwjgl-2.9.4-nightly-20150209.jar\",\"56220BEADCC3FC57A343780AAEB7E34C3D691587\\u00004620273813222949778@3@0.jar\",\"6C0AEFAE854C2CA19A75A283CEA224B212B17297\\u0000scala-library-2.11.1.jar\",\"8F363B35FD4DF1389F3CD9408C5BE2B23B61E9A0\\u00004672816195690538733@2@8.jar\",\"AC84D139DD6D223B551DC6F0F23D76D12631207B\\u00004620702952524438419@3@0.jar\",\"A7087FD6B59AB33A1152031DFB2547D2FFD3C67A\\u00001.8.9.jar\",\"9C6C59B742D8E038A15F64C1AA273A893A658424\\u0000realms-1.7.59.jar\",\"9DDF7B048A8D701BE231C0F4F95FD986198FD2D8\\u0000oshi-core-1.1.jar\",\"306816FB57CF94F108A43C95731B08934DCAE15C\\u0000jopt-simple-4.6.jar\",\"E12FE1FDA814BD348C1579329C86943D2CD3C6A6\\u0000jutils-1.0.0.jar\",\"4526510DFD5009954301DF204AEF2EA50232A1FE\\u0000scala-actors-migration_2.11-1.1.0.jar\",\"80ABDC65EAEA2BE3B74B8B527D267342673F2480\\u00004620273813196076442@3@0.jar\",\"7A81F23C01A16797AA844B2CA3ECBCD8FBAE45C3\\u00004624103992226684617@3@0.jar\",\"5C5E304366F75F9EAA2E8CCA546A1FB6109348B3\\u0000libraryjavasound-20101123.jar\",\"FA0353471AAB70D5189F953F3984092C374059DB\\u00004620273813159696403@3@0.jar\",\"47D99359C55845FD91A9FD37D5EEE1AE8BB8BF7D\\u0000scala-compiler-2.11.1.jar\",\"63D216A9311CCA6BE337C1E458E587F99D382B84\\u0000icu4j-core-mojang-51.2.jar\",\"4BAFF23209F18E76AE5EE5E27D8F17FAA9BC91BB\\u0000scala-reflect-2.11.1.jar\",\"F6F66E966C70A83FFBDB6F17A0919EAF7C8ACA7F\\u0000commons-logging-1.1.3.jar\",\"C73B5636FAF089D9F00E8732A829577DE25237EE\\u0000codecjorbis-20101023.jar\",\"B1B6EA3B7E4AA4F492509A4952029CD8E48019AD\\u0000commons-io-2.4.jar\",\"87E2987FFA166D192B322B11FDCEE4861B40AD23\\u00004672816195730710794@2@8.jar\",\"9C6EF172E8DE35FD8D4D8783E4821E57CDEF7445\\u0000guava-17.0.jar\",\"18F4247FF4572A074444572CEE34647C43E7C9C7\\u0000httpclient-4.3.3.jar\",\"56D28800D86CB73D5A44E6353915E9CC046B6BFC\\u0000authlib-1.5.21.jar\",\"FBB83DC03700A6F97E4F7382261831205C1A46B4\\u0000log4j-core-2.15.1.jar\",\"12F031CFE88FEF5C1DD36C563C0A3A69BD7261DA\\u0000codecwav-20101023.jar\"]";
        form.Add(new ByteArrayContent(GenerateRandomBmp()), "file", ClientId + ".jpg");
        form.Add(new StringContent(content), "check", ClientId + ".jpg");
        var response =
            await client.PostAsync(
                "https://upload.server.domcer.com:25566/uploadJpg?key=fea2c199-0341-0fe8-c1f6-8ea2fd831b3b&type=" +
                ClientId, form);
        var responseText = await response.Content.ReadAsStringAsync();
        var text = JsonDocument.Parse(responseText).RootElement.GetProperty("data").GetString();
        var data = Unpooled.Buffer().WriteBytes(Encoding.UTF8.GetBytes(ClientId + ":" + text));
        Minecraft.SendPluginMessage("CustomSkinLoader", data);
    }

    private static byte[] GenerateRandomBmp()
    {
        var num = 3686400;
        var value = 54 + num;
        using MemoryStream memoryStream = new();
        memoryStream.Write("BM"u8);
        memoryStream.Write(BitConverter.GetBytes(value));
        memoryStream.Write(BitConverter.GetBytes(0));
        memoryStream.Write(BitConverter.GetBytes(54));
        memoryStream.Write(BitConverter.GetBytes(40));
        memoryStream.Write(BitConverter.GetBytes(1280));
        memoryStream.Write(BitConverter.GetBytes(960));
        memoryStream.Write(BitConverter.GetBytes((short)1));
        memoryStream.Write(BitConverter.GetBytes((short)24));
        memoryStream.Write(BitConverter.GetBytes(0));
        memoryStream.Write(BitConverter.GetBytes(num));
        memoryStream.Write(BitConverter.GetBytes(2835));
        memoryStream.Write(BitConverter.GetBytes(2835));
        memoryStream.Write(BitConverter.GetBytes(0));
        memoryStream.Write(BitConverter.GetBytes(0));
        Random random = new();
        var array = new byte[num];
        random.NextBytes(array);
        memoryStream.Write(array);
        return memoryStream.ToArray();
    }
}
