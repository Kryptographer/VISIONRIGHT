using System;
using System.IO;
using System.Net;
using System.Threading;

namespace Visionright
{
    internal sealed class LiveRequest
    {
        internal Uri Url;
        internal string Accept = "application/json", Agent = LiveHttp.Agent, ETag;
        internal DateTime? Since;
        internal int MaxBytes = 2 * 1024 * 1024;
        internal bool Redirects = true;
    }

    internal sealed class LiveResponse
    {
        internal int Status;
        internal byte[] Body = new byte[0];
        internal string ETag, Location;
        internal DateTime? Modified;
    }

    // Transport failures only (no route, timeout, TLS, oversized body). An HTTP error status is a normal response.
    internal sealed class LiveException : IOException
    {
        internal readonly bool Throttled;
        internal LiveException(string message, bool throttled = false) : base(message) { Throttled = throttled; }
    }

    internal delegate LiveResponse LiveTransport(LiveRequest request);

    // Plain HTTPS GET with hard limits. The weather service asks every client to identify itself.
    internal static class LiveHttp
    {
        internal const string Agent = "Visionright/1.0 (+https://github.com/Kryptographer/VISIONRIGHT; dashboard widgets)";
        // Yahoo's chart endpoint rejects some non-browser agents.
        internal const string BrowserAgent = "Mozilla/5.0 (compatible; Visionright/1.0; +https://github.com/Kryptographer/VISIONRIGHT)";
        private const int TimeoutMs = 12000;
        private static HttpWebRequest current;

        static LiveHttp()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        }

        // Follows at most three redirects by hand, and only to another HTTPS address on the same services; the framework's
        // own redirect handling would follow a downgrade to HTTP or a hop to any host.
        internal static LiveResponse Get(LiveRequest wanted)
        {
            Uri url = wanted.Url;
            for (int hop = 0; ; hop++)
            {
                LiveResponse result = Once(wanted, url);
                bool moved = result.Status == 301 || result.Status == 302 || result.Status == 303 || result.Status == 307 || result.Status == 308;
                if (!wanted.Redirects || !moved || String.IsNullOrEmpty(result.Location)) return result;
                Uri next;
                if (hop >= 3 || !Uri.TryCreate(url, result.Location, out next) || next.Scheme != Uri.UriSchemeHttps || !Trusted(next.Host) || next.UserInfo.Length != 0)
                    throw new LiveException("Unexpected redirect.");
                url = next;
            }
        }

        private static bool Trusted(string host)
        {
            return host == "weather.gov" || host.EndsWith(".weather.gov", StringComparison.Ordinal) ||
                host == "yahoo.com" || host.EndsWith(".yahoo.com", StringComparison.Ordinal);
        }

        private static LiveResponse Once(LiveRequest wanted, Uri url)
        {
            if (url == null || url.Scheme != Uri.UriSchemeHttps) throw new LiveException("Only HTTPS sources are used.");
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = wanted.Agent;
            request.Accept = wanted.Accept;
            request.Timeout = TimeoutMs;
            request.ReadWriteTimeout = TimeoutMs;
            request.AllowAutoRedirect = false;
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            if (wanted.ETag != null) request.Headers[HttpRequestHeader.IfNoneMatch] = wanted.ETag;
            if (wanted.Since.HasValue) request.IfModifiedSince = wanted.Since.Value;
            Interlocked.Exchange(ref current, request);
            try
            {
                HttpWebResponse response;
                try { response = (HttpWebResponse)request.GetResponse(); }
                catch (WebException error)
                {
                    response = error.Response as HttpWebResponse;
                    if (response == null) throw new LiveException(error.Status == WebExceptionStatus.Timeout ? "Timed out." : "No connection.");
                }
                using (response)
                {
                    var result = new LiveResponse { Status = (int)response.StatusCode, ETag = response.Headers[HttpResponseHeader.ETag],
                        Location = response.Headers[HttpResponseHeader.Location] };
                    DateTime modified = response.LastModified;
                    if (modified.Year > 1990 && response.Headers[HttpResponseHeader.LastModified] != null) result.Modified = modified.ToUniversalTime();
                    if (result.Status == 429) throw new LiveException("Rate limited.", true);
                    using (Stream body = response.GetResponseStream())
                    using (var buffer = new MemoryStream())
                    {
                        var chunk = new byte[16384];
                        int read;
                        while ((read = body.Read(chunk, 0, chunk.Length)) > 0)
                        {
                            if (buffer.Length + read > wanted.MaxBytes) throw new LiveException("Response was larger than expected.");
                            buffer.Write(chunk, 0, read);
                        }
                        result.Body = buffer.ToArray();
                    }
                    return result;
                }
            }
            catch (WebException) { throw new LiveException("No connection."); }
            catch (IOException error) { if (error is LiveException) throw; throw new LiveException("Connection interrupted."); }
            catch (ObjectDisposedException) { throw new LiveException("Connection closed."); }
            finally { Interlocked.CompareExchange(ref current, null, request); }
        }

        // Lets a shutdown stop waiting for a slow server.
        internal static void Cancel()
        {
            HttpWebRequest request = Interlocked.Exchange(ref current, null);
            if (request != null) request.Abort();
        }
    }
}
