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
    // unchanged catalogue costs a tiny 304 response, and one update behind fetches only the changed games (?since=).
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
                var have = File.Exists(cacheFile) ? Read(cacheFile) : null;
                // since=: the API answers 304 if we're current, or only the changed games if we're one update behind.
                var download = Download(s.ApiUrl, country, etag, have?.last_updated);

                if (download.NotModified)
                {
                    var cached = Read(cacheFile);
                    if (cached != null)
                    {
                        File.SetLastWriteTimeUtc(cacheFile, DateTime.UtcNow); // fresh again for CacheHours
                        return new Result { Data = cached };
                    }
                    download = Download(s.ApiUrl, country, null, null); // cache vanished: fetch in full
                }

                var data = Serialization.FromJson<ApiResponse>(download.Body);
                var body = download.Body;
                if (data?.delta_from != null)
                {
                    var merged = Merge(have, data);
                    if (merged == null) // not the update we have, or a game missing: fetch in full
                    {
                        download = Download(s.ApiUrl, country, null, null);
                        data = Serialization.FromJson<ApiResponse>(download.Body);
                        body = download.Body;
                    }
                    else
                    {
                        data = merged;
                        body = Serialization.ToJson(data);
                    }
                }
                if (data?.games == null || data.games.Count == 0)
                    throw new Exception("API returned no games");
                Directory.CreateDirectory(cacheDir);
                var tmp = cacheFile + ".tmp";
                File.WriteAllText(tmp, body);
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

        // The changed games in `delta` laid over `have`, in the order of delta.ids; null if they don't fit together.
        private static ApiResponse Merge(ApiResponse have, ApiResponse delta)
        {
            if (have?.games == null || delta.ids == null || delta.delta_from != have.last_updated) return null;
            var byId = have.games.Where(g => g.id != null).GroupBy(g => g.id).ToDictionary(g => g.Key, g => g.First());
            foreach (var g in delta.games ?? new System.Collections.Generic.List<ApiGame>())
                if (g.id != null) byId[g.id] = g;
            if (delta.ids.Any(id => id == null || !byId.ContainsKey(id))) return null;
            delta.games = delta.ids.Select(id => byId[id]).ToList();
            delta.delta_from = null;
            delta.ids = null;
            return delta;
        }

        private Download_ Download(string apiUrl, string country, string etag, string since)
        {
            if (!Uri.TryCreate(apiUrl, UriKind.Absolute, out var baseUri) || baseUri.Scheme != Uri.UriSchemeHttps)
                throw new Exception("API URL must be https");

            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            using (var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = MaxResponseBytes })
            {
                http.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
                var request = new HttpRequestMessage(HttpMethod.Get, apiUrl.TrimEnd('/') + "/games?region=" + country
                    + (since != null ? "&since=" + Uri.EscapeDataString(since) : ""));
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
