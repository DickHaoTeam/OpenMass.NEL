using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Serilog;

namespace Mass.Game.Launcher.Helpers;

public static class DownloadHelper
{
    private static ILogger Logger { get; } = Log.Logger.Category("Download");

    public static async Task DownloadAllAsync(List<(string url, string path)> downloadList, Action<int>? progress = null, int maxConcurrency = 4, CancellationToken cancellationToken = default)
    {
        var total = downloadList.Count;
        var completed = 0;
        foreach (var (url, destinationPath) in downloadList)
        {
            await DownloadAsync(url, destinationPath, (int p) =>
            {
                var value = (int)((completed + p / 100.0) / total * 100.0);
                progress?.Invoke(value);
            }, maxConcurrency, cancellationToken);
            completed++;
            progress?.Invoke((int)(completed / (double)total * 100.0));
        }
    }

    public static async Task DownloadAsync(string url, string destinationPath, Action<int>? progress = null, int maxConcurrency = 4, CancellationToken cancellationToken = default)
    {
        using var client = new HttpClient(new HttpClientHandler
        {
            MaxConnectionsPerServer = 8,
            AutomaticDecompression = DecompressionMethods.All
        });
        client.Timeout = TimeSpan.FromMinutes(10.0);
        await DownloadAsync(client, url, destinationPath, progress, maxConcurrency, cancellationToken);
    }

    public static async Task DownloadAsync(HttpClient httpClient, string url, string destinationPath, Action<int>? progress = null, int maxConcurrency = 4, CancellationToken cancellationToken = default)
    {
        Logger.Debug("Downloading '{Path}' from '{Url}'", destinationPath, url);
        DirectoryHelper.Create(Path.GetDirectoryName(destinationPath)!);
        using var headReq = new HttpRequestMessage(HttpMethod.Head, url);
        using HttpResponseMessage headResp = await httpClient.SendAsync(headReq, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        try
        {
            headResp.EnsureSuccessStatusCode();
            var contentLength = headResp.Content.Headers.ContentLength;
            if (contentLength.HasValue && contentLength.GetValueOrDefault() >= 1048576 && maxConcurrency >= 2)
            {
                try
                {
                    await SafeMultiSegmentDownloadAsync(httpClient, url, destinationPath, contentLength.Value, progress, maxConcurrency, cancellationToken);
                    return;
                }
                catch (Exception exception)
                {
                    Logger.Warning(exception, "Range download failed, fallback to single download");
                }
            }
        }
        catch (HttpRequestException)
        {
        }
        await SingleDownloadAsync(httpClient, url, destinationPath, progress, cancellationToken);
    }

    private static async Task SafeMultiSegmentDownloadAsync(HttpClient httpClient, string url, string path, long totalSize, Action<int>? progress, int maxConcurrency, CancellationToken ct)
    {
        using var probeReq = new HttpRequestMessage(HttpMethod.Get, url);
        probeReq.Headers.Range = new RangeHeaderValue(0L, 0L);
        using HttpResponseMessage probeResp = await httpClient.SendAsync(probeReq, HttpCompletionOption.ResponseHeadersRead, ct);
        if (probeResp.StatusCode != HttpStatusCode.PartialContent)
        {
            throw new InvalidOperationException("Range not supported");
        }
        using var mmf = MemoryMappedFile.CreateFromFile(path, FileMode.Create, null, totalSize, MemoryMappedFileAccess.ReadWrite);
        (long Start, long End)[] ranges = CalculateRanges(maxConcurrency, totalSize);
        using var semaphore = new SemaphoreSlim(maxConcurrency);
        ConcurrentBag<Exception> errors = [];
        var downloaded = 0L;
        var sw = Stopwatch.StartNew();
        var lastReported = -1;
        await Task.WhenAll(ranges.Select(DownloadRangeAsync));
        if (!errors.IsEmpty)
        {
            throw new AggregateException(errors);
        }
        progress?.Invoke(100);

        async Task DownloadRangeAsync((long Start, long End) range)
        {
            await semaphore.WaitAsync(ct);
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, url);
                req.Headers.Range = new RangeHeaderValue(range.Start, range.End);
                using HttpResponseMessage resp = await httpClient.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
                if (resp.StatusCode != HttpStatusCode.PartialContent)
                {
                    throw new InvalidOperationException("Invalid range response");
                }
                var contentRange = resp.Content.Headers.ContentRange;
                if (contentRange == null || contentRange.From != range.Start || contentRange.To != range.End)
                {
                    throw new InvalidOperationException("Range mismatch");
                }
                await using Stream net = await resp.Content.ReadAsStreamAsync(ct);
                await using MemoryMappedViewStream view = mmf.CreateViewStream(range.Start, range.End - range.Start + 1, MemoryMappedFileAccess.Write);
                var buffer = new byte[8192];
                var remaining = range.End - range.Start + 1;
                while (remaining > 0)
                {
                    var read = await net.ReadAsync(buffer.AsMemory(0, (int)Math.Min(buffer.Length, remaining)), ct);
                    if (read <= 0)
                    {
                        throw new IOException("Unexpected end of stream");
                    }
                    await view.WriteAsync(buffer.AsMemory(0, read), ct);
                    remaining -= read;
                    var totalRead = Interlocked.Add(ref downloaded, read);
                    ReportProgress(totalRead);
                }
            }
            catch (Exception item)
            {
                errors.Add(item);
            }
            finally
            {
                semaphore.Release();
            }
        }

        void ReportProgress(long totalRead)
        {
            if (progress != null && sw.ElapsedMilliseconds >= 150)
            {
                sw.Restart();
                var percent = (int)(totalRead * 100 / totalSize);
                if (percent > lastReported)
                {
                    lastReported = percent;
                    progress(percent);
                }
            }
        }
    }

    private static async Task SingleDownloadAsync(HttpClient httpClient, string url, string path, Action<int>? progress, CancellationToken ct)
    {
        using HttpResponseMessage resp = await httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();
        var total = resp.Content.Headers.ContentLength.GetValueOrDefault();
        var totalRead = 0L;
        await using Stream input = await resp.Content.ReadAsStreamAsync(ct);
        await using var output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 8192, useAsync: true);
        var buffer = new byte[8192];
        var sw = Stopwatch.StartNew();
        var lastReported = -1;
        int read;
        while ((read = await input.ReadAsync(buffer, ct)) > 0)
        {
            await output.WriteAsync(buffer.AsMemory(0, read), ct);
            totalRead += read;
            if (total > 0 && sw.ElapsedMilliseconds > 150)
            {
                sw.Restart();
                var percent = (int)(totalRead * 100 / total);
                if (percent > lastReported)
                {
                    lastReported = percent;
                    progress?.Invoke(percent);
                }
            }
        }
        progress?.Invoke(100);
    }

    private static (long Start, long End)[] CalculateRanges(int segments, long total)
    {
        segments = Math.Min(segments, (int)Math.Max(1L, total / 1048576));
        var size = total / segments;
        return [.. Enumerable.Range(0, segments).Select((int i) =>
        {
            var start = i * size;
            var end = ((i == segments - 1) ? (total - 1) : ((i + 1) * size - 1));
            return (start, end);
        })];
    }
}
