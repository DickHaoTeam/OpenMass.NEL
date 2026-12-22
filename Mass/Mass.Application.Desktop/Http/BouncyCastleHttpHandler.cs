using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Tls;
using Org.BouncyCastle.Tls.Crypto.Impl.BC;

namespace Mass.Application.Desktop.Http;

internal sealed class BouncyCastleHttpHandler(CookieContainer cookies, IWebProxy? proxy) : HttpMessageHandler
{
    private sealed class OpenSsl102TlsClient(string host) : DefaultTlsClient(new BcTlsCrypto(new SecureRandom()))
    {
        protected override ProtocolVersion[] GetSupportedVersions()
        {
            return
            [
                ProtocolVersion.TLSv12,
                ProtocolVersion.TLSv11,
                ProtocolVersion.TLSv10
            ];
        }

        protected override int[] GetSupportedCipherSuites()
        {
            return
            [
                49196, 49195, 49200, 49199, 159, 158, 49188, 49187, 49192, 49191,
                49162, 49161, 49172, 49171, 157, 156, 61, 60, 53, 47,
                10, 165, 163, 161, 107, 106, 105, 104, 57, 56,
                55, 54, 49202, 49198, 49194, 49190, 49167, 49157, 164, 162,
                160, 103, 64, 63, 62, 51, 50, 49, 48, 49201,
                49197, 49193, 49189, 49166, 49156, 154, 153, 152, 151, 150
            ];
        }

        protected override IList<int> GetSupportedGroups(IList<int> namedGroupRoles)
            => [23, 25, 28, 27, 24, 26, 22, 14, 13, 11, 12, 9, 10];

        protected override IList<SignatureAndHashAlgorithm> GetSupportedSignatureAlgorithms()
            =>
            [
                new(6, 1), new(6, 2), new(6, 3),
                new(5, 1), new(5, 2), new(5, 3),
                new(4, 1), new(4, 2), new(4, 3),
                new(3, 1), new(3, 2), new(3, 3),
                new(2, 1), new(2, 2), new(2, 3)
            ];

        protected override IList<ProtocolName> GetProtocolNames()
 => null!;

        public override IDictionary<int, byte[]> GetClientExtensions()
        {
            IDictionary<int, byte[]> clientExtensions = base.GetClientExtensions();
            Dictionary<int, byte[]> dictionary = new()
            {
                [0] = clientExtensions[0],
                [11] = TlsExtensionsUtilities.CreateSupportedPointFormatsExtension([0, 1, 2]),
                [10] = clientExtensions[10],
                [35] = [],
                [13] = clientExtensions[13],
                [15] = [1],
                [21] = []
            };
            return dictionary;
        }

        protected override IList<ServerName> GetSniServerNames()
            => [new ServerName(0, Encoding.ASCII.GetBytes(host))];

        public override TlsAuthentication GetAuthentication()
 => new ServerAuthentication(host);
    }

    private sealed class ServerAuthentication(string host) : TlsAuthentication
    {
        public void NotifyServerCertificate(TlsServerCertificate serverCertificate)
        {
            Certificate certificate = serverCertificate.Certificate;
            using X509Certificate2 x509Certificate = X509CertificateLoader.LoadCertificate(certificate.GetCertificateAt(0).GetEncoded());
            using X509Chain x509Chain = new();
            List<X509Certificate2> list = [];
            x509Chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
            for (var i = 1; i < certificate.Length; i++)
            {
                X509Certificate2 x509Certificate2 = X509CertificateLoader.LoadCertificate(certificate.GetCertificateAt(i).GetEncoded());
                list.Add(x509Certificate2);
                x509Chain.ChainPolicy.ExtraStore.Add(x509Certificate2);
            }
            var flag = x509Chain.Build(x509Certificate) && x509Certificate.MatchesHostname(host);
            foreach (X509Certificate2 item in list)
            {
                item.Dispose();
            }
            if (flag)
            {
                return;
            }
            throw new HttpRequestException("TLS certificate validation failed for " + host + ".");
        }

        public TlsCredentials GetClientCredentials(Org.BouncyCastle.Tls.CertificateRequest certificateRequest)
 => null!;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        HttpRequestMessage current = request;
        var redirectCount = 0;
        while (redirectCount <= 10)
        {
            HttpResponseMessage response = await SendOnceAsync(current, cancellationToken);
            if (IsRedirect(response.StatusCode) && response.Headers.Location != null)
            {
                if (redirectCount == 10)
                {
                    response.Dispose();
                    throw new HttpRequestException("HTTP redirect limit exceeded.");
                }
                var redirectUri = response.Headers.Location.IsAbsoluteUri ? response.Headers.Location : new Uri(current.RequestUri!, response.Headers.Location);
                HttpRequestMessage nextRequest = await CreateRedirectRequestAsync(current, redirectUri, response.StatusCode, cancellationToken);
                response.Dispose();
                current = nextRequest;
                redirectCount++;
                continue;
            }
            return response;
        }
        throw new HttpRequestException("HTTP redirect limit exceeded.");
    }

    private async Task<HttpResponseMessage> SendOnceAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Uri uri = request.RequestUri ?? throw new InvalidOperationException("Request URI is required.");
        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return await SendWithSystemHandlerAsync(request, cancellationToken);
        }
        var proxyUri = proxy?.GetProxy(uri);
        var useProxy = proxyUri != null && proxyUri.IsAbsoluteUri && proxyUri != uri;
        var host = useProxy ? proxyUri!.Host : uri.Host;
        var port = useProxy ? proxyUri!.Port : (uri.Port <= 0 ? 443 : uri.Port);
        using TcpClient tcp = new();
        await tcp.ConnectAsync(host, port, cancellationToken);
        await using NetworkStream network = tcp.GetStream();
        if (useProxy)
        {
            await EstablishConnectTunnelAsync(network, uri, cancellationToken);
        }
        var tls = new TlsClientProtocol(network);
        tls.Connect(new OpenSsl102TlsClient(uri.Host));
        var body = ((request.Content == null) ? [] : (await request.Content.ReadAsByteArrayAsync(cancellationToken)));
        await WriteRequestAsync(tls.Stream, request, uri, body, cancellationToken);
        HttpResponseMessage response = await ReadResponseAsync(tls.Stream, request, cancellationToken);
        tls.Close();
        return response;
    }

    private static bool IsRedirect(HttpStatusCode statusCode)
 => (uint)(statusCode - 301) <= 2u || (uint)(statusCode - 307) <= 1u;

    private static async Task<HttpRequestMessage> CreateRedirectRequestAsync(HttpRequestMessage source, Uri redirectUri, HttpStatusCode statusCode, CancellationToken cancellationToken)
    {
        var switchToGet = statusCode == HttpStatusCode.SeeOther || ((uint)(statusCode - 301) <= 1u && source.Method == HttpMethod.Post);
        var redirect = new HttpRequestMessage(switchToGet ? HttpMethod.Get : source.Method, redirectUri)
        {
            Version = source.Version,
            VersionPolicy = source.VersionPolicy
        };
        foreach (KeyValuePair<string, IEnumerable<string>> header in source.Headers)
        {
            if (!header.Key.Equals("Host", StringComparison.OrdinalIgnoreCase) && (!header.Key.Equals("Authorization", StringComparison.OrdinalIgnoreCase) || string.Equals(source.RequestUri?.Host, redirectUri.Host, StringComparison.OrdinalIgnoreCase)))
            {
                redirect.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
        }
        if (!switchToGet && source.Content != null)
        {
            redirect.Content = new ByteArrayContent(await source.Content.ReadAsByteArrayAsync(cancellationToken));
            foreach (KeyValuePair<string, IEnumerable<string>> header2 in source.Content.Headers)
            {
                redirect.Content.Headers.TryAddWithoutValidation(header2.Key, header2.Value);
            }
        }
        return redirect;
    }

    private async Task<HttpResponseMessage> SendWithSystemHandlerAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var handler = new HttpClientHandler
        {
            UseCookies = true,
            CookieContainer = cookies,
            AutomaticDecompression = DecompressionMethods.All,
            AllowAutoRedirect = false,
            UseProxy = (proxy != null),
            Proxy = proxy
        };
        using var client = new HttpClient(handler);
        return await client.SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellationToken);
    }

    private async Task WriteRequestAsync(Stream stream, HttpRequestMessage request, Uri uri, byte[] body, CancellationToken cancellationToken)
    {
        StringBuilder stringBuilder = new();
        stringBuilder.Append(request.Method.Method).Append(' ').Append(uri.PathAndQuery)
            .Append(" HTTP/1.1\r\n");
        stringBuilder.Append("Host: ").Append(uri.Host);
        if (!uri.IsDefaultPort)
        {
            stringBuilder.Append(':').Append(uri.Port);
        }
        stringBuilder.Append("\r\n");
        var hasAcceptEncoding = false;
        var hasCookie = false;
        foreach (KeyValuePair<string, IEnumerable<string>> header in request.Headers)
        {
            if (!IsManagedHeader(header.Key))
            {
                if (header.Key.Equals("Accept-Encoding", StringComparison.OrdinalIgnoreCase))
                {
                    hasAcceptEncoding = true;
                }
                if (header.Key.Equals("Cookie", StringComparison.OrdinalIgnoreCase))
                {
                    hasCookie = true;
                }
                stringBuilder.Append(header.Key).Append(": ").Append(string.Join(", ", header.Value))
                    .Append("\r\n");
            }
        }
        if (request.Content != null)
        {
            foreach (KeyValuePair<string, IEnumerable<string>> header in request.Content.Headers)
            {
                if (!IsManagedHeader(header.Key))
                {
                    stringBuilder.Append(header.Key).Append(": ").Append(string.Join(", ", header.Value))
                        .Append("\r\n");
                }
            }
        }
        if (!hasAcceptEncoding)
        {
            stringBuilder.Append("Accept-Encoding: gzip, deflate, br\r\n");
        }
        if (!hasCookie)
        {
            var cookieHeader = cookies.GetCookieHeader(uri);
            if (!string.IsNullOrWhiteSpace(cookieHeader))
            {
                stringBuilder.Append("Cookie: ").Append(cookieHeader).Append("\r\n");
            }
        }
        stringBuilder.Append("Connection: close\r\n");
        stringBuilder.Append("Content-Length: ").Append(body.Length).Append("\r\n\r\n");
        var bytes = Encoding.ASCII.GetBytes(stringBuilder.ToString());
        await stream.WriteAsync(bytes, cancellationToken);
        if (body.Length != 0)
        {
            await stream.WriteAsync(body, cancellationToken);
        }
        await stream.FlushAsync(cancellationToken);
    }

    private async Task<HttpResponseMessage> ReadResponseAsync(Stream stream, HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var bytes = await ReadHeadersAsync(stream, cancellationToken);
        var array = Encoding.ASCII.GetString(bytes).Split("\r\n");
        var array2 = array[0].Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
        if (array2.Length < 2 || !int.TryParse(array2[1], out var statusCode))
        {
            throw new HttpRequestException("Invalid HTTP response status line.");
        }
        List<(string Name, string Value)> headers = [];
        foreach (var item4 in array.Skip(1))
        {
            if (item4.Length != 0)
            {
                var num = item4.IndexOf(':');
                if (num > 0)
                {
                    var item = item4.Substring(0, num);
                    headers.Add((item, item4.Substring(num + 1).Trim()));
                }
            }
        }
        var contentLength = headers.FirstOrDefault(((string Name, string Value) x) => x.Name.Equals("Content-Length", StringComparison.OrdinalIgnoreCase)).Value;
        byte[] body;
        if (headers.FirstOrDefault(((string Name, string Value) x) => x.Name.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase)).Value?.Contains("chunked", StringComparison.OrdinalIgnoreCase) ?? false)
        {
            body = await ReadChunkedBodyAsync(stream, cancellationToken);
        }
        else if (!string.IsNullOrWhiteSpace(contentLength) && int.TryParse(contentLength, out var result))
        {
            body = await ReadExactAsync(stream, (uint)result, cancellationToken);
        }
        else
        {
            body = await ReadToEndAsync(stream, cancellationToken);
        }
        foreach (var item5 in headers.Where(((string Name, string Value) x) => x.Name.Equals("Set-Cookie", StringComparison.OrdinalIgnoreCase)))
        {
            cookies.SetCookies(request.RequestUri!, item5.Value);
        }
        var contentEncoding = headers.FirstOrDefault(((string Name, string Value) x) => x.Name.Equals("Content-Encoding", StringComparison.OrdinalIgnoreCase)).Value;
        body = DecodeBody(body, contentEncoding);
        var httpResponseMessage = new HttpResponseMessage((HttpStatusCode)statusCode)
        {
            RequestMessage = request,
            Content = new ByteArrayContent(body)
        };
        foreach (var item6 in headers)
        {
            if (!item6.Name.Equals("Content-Length", StringComparison.OrdinalIgnoreCase) && !item6.Name.Equals("Content-Encoding", StringComparison.OrdinalIgnoreCase) && !httpResponseMessage.Headers.TryAddWithoutValidation(item6.Name, item6.Value))
            {
                httpResponseMessage.Content.Headers.TryAddWithoutValidation(item6.Name, item6.Value);
            }
        }
        return httpResponseMessage;
    }

    private static bool IsManagedHeader(string name)
    {
        return name.Equals("Host", StringComparison.OrdinalIgnoreCase)
            || name.Equals("Connection", StringComparison.OrdinalIgnoreCase)
            || name.Equals("Content-Length", StringComparison.OrdinalIgnoreCase)
            || name.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase)
            || name.Equals("Proxy-Connection", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task EstablishConnectTunnelAsync(Stream stream, Uri uri, CancellationToken cancellationToken)
    {
        var bytes = Encoding.ASCII.GetBytes($"CONNECT {uri.Host}:{uri.Port} HTTP/1.1\r\nHost: {uri.Host}:{uri.Port}\r\nConnection: keep-alive\r\n\r\n");
        await stream.WriteAsync(bytes, cancellationToken);
        await stream.FlushAsync(cancellationToken);
        var statusLine = Encoding.ASCII.GetString(await ReadHeadersAsync(stream, cancellationToken));
        var parts = statusLine.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2 || parts[1] != "200")
        {
            throw new HttpRequestException("Proxy CONNECT failed: " + (parts.ElementAtOrDefault(1) ?? "unknown"));
        }
    }

    private static async Task<byte[]> ReadHeadersAsync(Stream stream, CancellationToken cancellationToken)
    {
        using MemoryStream buffer = new();
        var window = new Queue<byte>(4);
        var one = new byte[1];
        while (buffer.Length <= 65536)
        {
            if (await stream.ReadAsync(one, cancellationToken) == 0)
            {
                throw new EndOfStreamException();
            }
            buffer.WriteByte(one[0]);
            window.Enqueue(one[0]);
            if (window.Count > 4)
            {
                window.Dequeue();
            }
            if (window.Count == 4 && window.SequenceEqual(new byte[4] { 13, 10, 13, 10 }))
            {
                return buffer.ToArray();
            }
        }
        throw new HttpRequestException("HTTP response headers exceeded 64 KiB.");
    }

    private static async Task<byte[]> ReadExactAsync(Stream stream, uint length, CancellationToken cancellationToken)
    {
        var result = new byte[length];
        int read;
        for (var offset = 0; offset < (int)length; offset += read)
        {
            read = await stream.ReadAsync(result.AsMemory(offset, (int)length - offset), cancellationToken);
            if (read == 0)
            {
                throw new EndOfStreamException();
            }
        }
        return result;
    }

    private static async Task<byte[]> ReadToEndAsync(Stream stream, CancellationToken cancellationToken)
    {
        using MemoryStream result = new();
        await stream.CopyToAsync(result, cancellationToken);
        return result.ToArray();
    }

    private static async Task<byte[]> ReadChunkedBodyAsync(Stream stream, CancellationToken cancellationToken)
    {
        using MemoryStream result = new();
        while (true)
        {
            var num = Convert.ToInt32((await ReadLineAsync(stream, cancellationToken)).Split(';', 2)[0].Trim(), 16);
            if (num == 0)
            {
                break;
            }
            var chunk = await ReadExactAsync(stream, (uint)num, cancellationToken);
            await ReadExactAsync(stream, 2u, cancellationToken);
            await result.WriteAsync(chunk, cancellationToken);
        }
        await ReadLineAsync(stream, cancellationToken);
        return result.ToArray();
    }

    private static async Task<string> ReadLineAsync(Stream stream, CancellationToken cancellationToken)
    {
        using MemoryStream buffer = new();
        var one = new byte[1];
        while (await stream.ReadAsync(one, cancellationToken) != 0)
        {
            if (one[0] == 10)
            {
                return Encoding.ASCII.GetString(buffer.ToArray());
            }
            if (one[0] != 13)
            {
                buffer.WriteByte(one[0]);
            }
        }
        throw new EndOfStreamException();
    }

    private static byte[] DecodeBody(byte[] body, string? contentEncoding)
    {
        if (string.IsNullOrWhiteSpace(contentEncoding))
        {
            return body;
        }
        var encodings = contentEncoding.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Array.Reverse(encodings);
        foreach (var encoding in encodings)
        {
            using var input = new MemoryStream(body);
            using MemoryStream output = new();
            Stream decompressor = encoding.ToLowerInvariant() switch
            {
                "br" => new BrotliStream(input, CompressionMode.Decompress),
                "gzip" => new GZipStream(input, CompressionMode.Decompress),
                "deflate" => new DeflateStream(input, CompressionMode.Decompress),
                _ => input,
            };
            decompressor.CopyTo(output);
            if (decompressor != input)
            {
                decompressor.Dispose();
            }
            body = output.ToArray();
        }
        return body;
    }
}
