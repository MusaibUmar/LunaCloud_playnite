using Playnite.SDK;
using Playnite.SDK.Data;
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;

namespace LunaCloud
{
    // Fetches /games for one country, with a local cache so Playnite works offline and
    // calls the API at most once per CacheHours (minimum 1 hour). Uses ETags, so an
    // unchanged catalogue costs a tiny 304 response instead of ~400 KB.
    public class ApiClient
    {
        private static readonly ILogger logger = LogManager.GetLogger();
        private const long MaxResponseBytes = 20 * 1024 * 1024;
        private readonly string cacheDir;
        private readonly string userAgent;

        // The version goes in the User-Agent so the API's anonymous usage counts can tell
        // plugin versions apart (nothing else about the user is sent).
        public ApiClient(string cacheDir, Version pluginVersion)
        {
            this.cacheDir = cacheDir;
            userAgent = "LunaCloudPlaynite/" + (pluginVersion?.ToString() ?? "unknown");
        }

        public class Result
        {
            public ApiResponse Data;
            public bool FromStaleCache; // network failed, older cache used
            public string Error;
        }

        public Result Load(LunaCloudSettings s)
        {
            // Only known country codes reach the file name and the URL (no path tricks from an edited settings file).
            var country = Options.Countries.Any(c => c.Key == s.Country) ? s.Country : "GB";
            var cacheFile = Path.Combine(cacheDir, $"cache_{country}.json");
            var etagFile = cacheFile + ".etag";
            var cacheAge = File.Exists(cacheFile) ? DateTime.UtcNow - File.GetLastWriteTimeUtc(cacheFile) : TimeSpan.MaxValue;

            if (cacheAge < TimeSpan.FromHours(Math.Min(168, Math.Max(1, s.CacheHours))))
            {
                var cached = Read(cacheFile);
                if (cached != null) return new Result { Data = cached };
            }

            try
            {
                var etag = File.Exists(cacheFile) && File.Exists(etagFile) ? File.ReadAllText(etagFile).Trim() : null;
                var download = Download(s.ApiUrl, country, etag);

                if (download.NotModified)
                {
                    var cached = Read(cacheFile);
                    if (cached != null)
                    {
                        File.SetLastWriteTimeUtc(cacheFile, DateTime.UtcNow); // fresh again for CacheHours
                        return new Result { Data = cached };
                    }
                    download = Download(s.ApiUrl, country, null); // cache vanished: fetch in full
                }

                var data = Serialization.FromJson<ApiResponse>(download.Body);
                if (data?.games == null || data.games.Count == 0)
                    throw new Exception("API returned no games");
                Directory.CreateDirectory(cacheDir);
                var tmp = cacheFile + ".tmp";
                File.WriteAllText(tmp, download.Body);
                if (File.Exists(cacheFile)) File.Delete(cacheFile);
                File.Move(tmp, cacheFile);
                if (download.ETag != null) File.WriteAllText(etagFile, download.ETag);
                return new Result { Data = data };
            }
            catch (Exception e)
            {
                logger.Error(e, "Luna API request failed");
                var cached = Read(cacheFile);
                return cached != null
                    ? new Result { Data = cached, FromStaleCache = true, Error = e.Message }
                    : new Result { Error = e.Message };
            }
        }

        private class Download_
        {
            public bool NotModified;
            public string Body;
            public string ETag;
        }

        private Download_ Download(string apiUrl, string country, string etag)
        {
            if (!Uri.TryCreate(apiUrl, UriKind.Absolute, out var baseUri) || baseUri.Scheme != Uri.UriSchemeHttps)
                throw new Exception("API URL must be https");

            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            using (var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = MaxResponseBytes })
            {
                http.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
                var request = new HttpRequestMessage(HttpMethod.Get, apiUrl.TrimEnd('/') + "/games?region=" + country);
                if (etag != null) request.Headers.TryAddWithoutValidation("If-None-Match", etag);

                var response = http.SendAsync(request).GetAwaiter().GetResult();
                if (response.StatusCode == HttpStatusCode.NotModified)
                    return new Download_ { NotModified = true };
                if ((int)response.StatusCode == 429)
                    throw new Exception("the Luna API is busy (rate limited); try again in a minute");
                if (response.StatusCode == HttpStatusCode.BadRequest)
                    throw new Exception($"the Luna API doesn't support the country {country} yet. Check for a plugin or API update, or pick another country in the settings.");
                response.EnsureSuccessStatusCode();
                return new Download_
                {
                    Body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult(),
                    ETag = response.Headers.ETag?.ToString(),
                };
            }
        }

        private static ApiResponse Read(string file)
        {
            try
            {
                return File.Exists(file) ? Serialization.FromJsonFile<ApiResponse>(file) : null;
            }
            catch (Exception e)
            {
                logger.Error(e, "Luna cache unreadable");
                return null;
            }
        }
    }
}
