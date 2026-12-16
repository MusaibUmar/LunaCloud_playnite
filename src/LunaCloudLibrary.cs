using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Windows.Controls;

namespace LunaCloud
{
    public class LunaCloudLibrary : LibraryPlugin
    {
        private static readonly ILogger logger = LogManager.GetLogger();

        private const string PlayLink = "Play on Luna";
        private const string ClaimLink = "Claim on Luna";
        private const string TrailerLink = "Trailer";
        private const string SteamLink = "Steam reviews", IgdbLink = "IGDB";
        private static readonly HashSet<string> ManagedLinks = new HashSet<string> { PlayLink, ClaimLink, TrailerLink, SteamLink, IgdbLink };
        private const string SourceName = "Amazon Luna";

        // Base names of tags this plugin manages (prefixed with the TagPrefix setting).
        private const string TStandard = "Standard", TPremium = "Premium", TClaim = "Claim (PC)",
            TTop10 = "Top 10", TEditors = "Editor's Pick", TNew = "New This Week", TFeatured = "Featured",
            TClaimSoon = "Claim Ends This Week", TClaimExpired = "Claim Expired", TRemoved = "Removed";
        // Where a claimed game is redeemed (the API's claim_store), shown as "Claim on <store>" tags.
        // Source stays "Amazon Luna", so unclaimed games are never mistaken for games owned on that store.
        private static readonly Dictionary<string, string> ClaimStores = new Dictionary<string, string>
        {
            ["amazon"] = "Amazon Games", ["epic"] = "Epic Games Store", ["gog"] = "GOG", ["legacy"] = "Legacy Games",
            ["ubisoft"] = "Ubisoft Connect", ["ea"] = "EA app", ["steam"] = "Steam", ["battlenet"] = "Battle.net",
        };
        private static string ClaimStoreTag(string store) => "Claim on " + store;
        // "New this December": games that came to Luna this calendar month (UTC); the tag goes when the month ends.
        // Its name changes monthly, so it's matched by prefix instead of being in ManagedTags.
        private const string NewMonthTag = "New this ";
        private static readonly string[] ManagedTags =
            new[] { TStandard, TPremium, TClaim, TTop10, TEditors, TNew, TFeatured, TClaimSoon, TClaimExpired, TRemoved }
                .Concat(ClaimStores.Values.Select(ClaimStoreTag)).ToArray();

        private static string StoreName(ApiGame g) =>
            IsClaim(g) && g.claim_store != null && ClaimStores.TryGetValue(g.claim_store, out var name) ? name : null;

        private readonly ApiClient api;
        private readonly UpdateChecker updates;
        private Dictionary<string, ApiGame> pendingSync;   // set by GetGames, applied in OnLibraryUpdated
        private List<ApiGame> pendingNew;
        private bool pendingFirstImport;

        public LunaCloudSettingsViewModel settings { get; set; }
        private LunaCloudSettings S => settings.Settings;

        public override Guid Id { get; } = Guid.Parse("8e6edfad-5ea7-40e8-a7b9-7d53be7898ef");
        public override string Name => "Amazon Luna (Cloud)";
        public override LibraryClient Client { get; } = null;

        // Shown by Playnite as this library's (and these games' source) icon.
        public override string LibraryIcon { get; } =
            Path.Combine(Path.GetDirectoryName(typeof(LunaCloudLibrary).Assembly.Location), "icon.png");

        public LunaCloudLibrary(IPlayniteAPI api) : base(api)
        {
            settings = new LunaCloudSettingsViewModel(this);
            var pluginDir = Path.GetDirectoryName(typeof(LunaCloudLibrary).Assembly.Location);
            this.api = new ApiClient(GetPluginUserDataPath(), UpdateChecker.InstalledVersion(pluginDir));
            updates = new UpdateChecker(api, GetPluginUserDataPath(), pluginDir);
            Properties = new LibraryPluginProperties { HasSettings = true };
        }

        // ---------- Setup ----------

        public override IEnumerable<MainMenuItem> GetMainMenuItems(GetMainMenuItemsArgs args)
        {
            yield return new MainMenuItem
            {
                MenuSection = "@Amazon Luna (Cloud)",
                Description = "Run setup again (country and games)",
                Action = _ => PlayniteApi.MainView.OpenPluginSettings(Id),
            };
        }

        public override void OnApplicationStarted(OnApplicationStartedEventArgs args)
        {
            if (S.CheckForUpdates) updates.CheckInBackground();

            if (!S.SetupDone)
            {
                // First start after install: ask for country and library.
                PlayniteApi.MainView.OpenPluginSettings(Id);
            }
        }

        public void OnSettingsSaved()
        {
            PlayniteApi.Notifications.Add(new NotificationMessage("LunaCloud_saved",
                "Amazon Luna settings saved. Update your library (Update Game Library → Amazon Luna (Cloud)) to apply them.",
                NotificationType.Info));
        }

        public override ISettings GetSettings(bool firstRunSettings) => settings;

        public override UserControl GetSettingsView(bool firstRunSettings) =>
            new LunaCloudSettingsView { DataContext = settings };

        // ---------- Rules ----------

        private static string GameId(ApiGame g) => g.category == "claims" ? "claim:" + g.id : g.id;
        private static bool IsClaim(ApiGame g) => g.category == "claims";

        private static DateTime? ParseUtc(string iso) =>
            DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d)
                ? d : (DateTime?)null;

        private static bool ClaimExpired(ApiGame g) => IsClaim(g) && ParseUtc(g.claim_end) is DateTime end && end <= DateTime.UtcNow;

        private static bool ClaimEndsWithin(ApiGame g, int days) =>
            IsClaim(g) && ParseUtc(g.claim_end) is DateTime end && end > DateTime.UtcNow && end <= DateTime.UtcNow.AddDays(days);

        private bool Included(ApiGame g)
        {
            if (!S.WantsCategory(g.category)) return false;
            if (ClaimExpired(g) && S.ExpiredClaimAction == "remove") return false;
            if (!IsClaim(g))
            {
                if (S.GameNightFilter == "only" && g.gamenight != true) return false;
                if (S.GameNightFilter == "exclude" && g.gamenight == true) return false;
            }
            var excluded = (S.ExcludeGenres ?? "").Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
            return !(g.genres ?? new List<string>()).Any(genre => excluded.Any(x => string.Equals(x, genre, StringComparison.OrdinalIgnoreCase)));
        }

        private List<string> WantedTags(ApiGame g)
        {
            var tags = new List<string> { g.category == "premium" ? TPremium : IsClaim(g) ? TClaim : TStandard };
            if (S.TagTop10 && g.top_new_rank != null) tags.Add(TTop10);
            if (S.TagEditorsPick && g.editors_pick == true) tags.Add(TEditors);
            if (S.TagNewThisWeek && g.status == "new") tags.Add(TNew);
            if (S.TagNewMonth && ParseUtc(g.added_at) is DateTime added && added.Year == DateTime.UtcNow.Year && added.Month == DateTime.UtcNow.Month)
                tags.Add(NewMonthTag + added.ToString("MMMM", CultureInfo.InvariantCulture));
            if (S.TagFeatured && g.featured == true) tags.Add(TFeatured);
            if (StoreName(g) != null) tags.Add(ClaimStoreTag(StoreName(g)));
            if (ClaimExpired(g)) tags.Add(TClaimExpired);
            else if (ClaimEndsWithin(g, 7)) tags.Add(TClaimSoon);
            return tags.Select(t => S.TagPrefix + t).ToList();
        }

        private static List<string> Features(ApiGame g)
        {
            var list = new List<string>();
            list.AddRange(g.game_modes ?? new List<string>());
            list.AddRange(g.inputs ?? new List<string>());
            if (g.gamenight == true) list.Add("GameNight");
            return list.Distinct().ToList();
        }

        private static string AgeRatingName(ApiGame g) =>
            g.age_rating?.text == null ? null : $"{g.age_rating.system} {g.age_rating.text}".Trim();

        private static ReleaseDate? Release(ApiGame g)
        {
            if (DateTime.TryParseExact(g.release_date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                return new ReleaseDate(d.Year, d.Month, d.Day);
            return g.release_year != null ? new ReleaseDate(g.release_year.Value) : (ReleaseDate?)null;
        }

        private static string ClaimByText(ApiGame g) =>
            ParseUtc(g.claim_end) is DateTime end ? "Claim by " + end.ToLocalTime().ToString("d MMM yyyy HH:mm") : null;

        // The Steam rating if it has a label or percentage to show, else null.
        private static SteamRating Steam(ApiGame g)
        {
            var st = g.ratings?.steam;
            return st != null && st.count > 0 && (!string.IsNullOrWhiteSpace(st.label) || st.percent != null) ? st : null;
        }

        private static int? Igdb(ApiGame g) =>
            g.ratings?.igdb?.score is int s && s >= 0 && s <= 100 ? s : (int?)null;

        // "Very Positive on Steam · IGDB 72" (notifications); null if neither score is known.
        private static string RatingShort(ApiGame g)
        {
            var parts = new List<string>();
            var st = Steam(g);
            if (st != null) parts.Add(!string.IsNullOrWhiteSpace(st.label) ? st.label + " on Steam" : st.percent + "% positive on Steam");
            if (Igdb(g) != null) parts.Add("IGDB " + Igdb(g));
            return parts.Count > 0 ? string.Join(" \u00B7 ", parts) : null;
        }

        // "Steam: Very Positive (90% of 20,469 reviews) · IGDB: 72/100" (description and notes).
        private static string RatingLong(ApiGame g)
        {
            var parts = new List<string>();
            var st = Steam(g);
            if (st != null)
            {
                var count = st.count.Value.ToString("N0", CultureInfo.InvariantCulture);
                var stats = st.percent != null ? $"{st.percent}% of {count} reviews" : $"{count} reviews";
                parts.Add(!string.IsNullOrWhiteSpace(st.label) ? $"Steam: {st.label} ({stats})" : $"Steam: {stats} positive");
            }
            if (Igdb(g) != null) parts.Add($"IGDB: {Igdb(g)}/100");
            return parts.Count > 0 ? string.Join(" \u00B7 ", parts) : null;
        }

        private static string ClaimNotes(ApiGame g) =>
            string.Join("\n", new[] { ClaimByText(g), RatingLong(g) }.Where(x => x != null)) is string n && n.Length > 0 ? n : null;

        private static string DescriptionHtml(ApiGame g)
        {
            var sb = new StringBuilder();
            if (StoreName(g) != null)
                sb.Append("<p><b>Claim on Luna, then redeem in: ").Append(WebUtility.HtmlEncode(StoreName(g))).Append("</b></p>");
            if (IsClaim(g) && RatingLong(g) != null)
                sb.Append("<p>").Append(WebUtility.HtmlEncode(RatingLong(g))).Append("</p>");
            foreach (var para in (g.description ?? "").Replace("\r", "").Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries))
                sb.Append("<p>").Append(WebUtility.HtmlEncode(para.Trim()).Replace("\n", "<br>")).Append("</p>");
            var extra = new List<string>();
            if (g.languages?.Count > 0) extra.Add("<b>Languages:</b> " + WebUtility.HtmlEncode(string.Join(", ", g.languages)));
            if (g.video_quality?.Count > 0) extra.Add("<b>Video:</b> " + WebUtility.HtmlEncode(string.Join(", ", g.video_quality)));
            if (IsClaim(g) && ClaimByText(g) != null) extra.Add("<b>" + WebUtility.HtmlEncode(ClaimByText(g)) + "</b>");
            if (extra.Count > 0) sb.Append("<p>").Append(string.Join("<br>", extra)).Append("</p>");
            return sb.ToString();
        }

        // ---------- URL safety ----------
        // Everything from the API is treated as untrusted: only https URLs on Luna or Amazon media
        // hosts are used, and URLs are re-encoded by Uri so they can't smuggle browser arguments.

        private static string SafeUrl(string url, Func<string, bool> hostAllowed)
        {
            if (string.IsNullOrWhiteSpace(url) || url.Length > 2048) return null;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)) return null;
            if (uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo) || !uri.IsDefaultPort) return null;
            return hostAllowed(uri.Host.ToLowerInvariant()) ? uri.AbsoluteUri : null;
        }

        // Exact Luna site hosts only (a prefix check would allow e.g. luna.amazon.evil.example).
        private static readonly HashSet<string> LunaHosts = new HashSet<string>
        {
            "luna.amazon.co.uk", "luna.amazon.com", "luna.amazon.ca", "luna.amazon.de", "luna.amazon.fr", "luna.amazon.it",
            "luna.amazon.es", "luna.amazon.pl", "luna.amazon.nl", "luna.amazon.se", "luna.amazon.com.be",
        };

        private static string LunaPage(string url) => SafeUrl(url, LunaHosts.Contains);

        // m.media-amazon.com, images-na.ssl-images-amazon.com, ...
        private static string Media(string url) =>
            SafeUrl(url, h => h == "m.media-amazon.com" || h.EndsWith(".media-amazon.com") || h.EndsWith(".ssl-images-amazon.com"));

        private List<Link> Links(ApiGame g)
        {
            var links = new List<Link>();
            var page = LunaPage(g.url);
            if (page != null) links.Add(new Link(IsClaim(g) ? ClaimLink : PlayLink, page));
            var trailer = Media(g.trailer_url);
            if (trailer != null) links.Add(new Link(TrailerLink, trailer));
            if (IsClaim(g))
            {
                var steam = Steam(g) != null ? SafeUrl(g.ratings.steam.url, h => h == "store.steampowered.com") : null;
                if (steam != null) links.Add(new Link(SteamLink, steam));
                var igdb = Igdb(g) != null ? SafeUrl(g.ratings.igdb.url, h => h == "www.igdb.com" || h == "igdb.com") : null;
                if (igdb != null) links.Add(new Link(IgdbLink, igdb));
            }
            return links;
        }

        // ---------- Import ----------

        public override IEnumerable<GameMetadata> GetGames(LibraryGetGamesArgs args)
        {
            if (!S.SetupDone)
            {
                PlayniteApi.Notifications.Add(new NotificationMessage("LunaCloud_setup",
                    "Amazon Luna: choose your country and which games to add.", NotificationType.Info,
                    () => PlayniteApi.MainView.OpenPluginSettings(Id)));
                return new List<GameMetadata>();
            }

            var result = api.Load(S);
            if (result.Data == null)
            {
                PlayniteApi.Notifications.Add(new NotificationMessage("LunaCloud_error",
                    "Amazon Luna: couldn't load the Luna catalogue, and there's no saved copy yet: " + result.Error, NotificationType.Error));
                return new List<GameMetadata>();
            }
            if (result.FromStaleCache)
            {
                PlayniteApi.Notifications.Add(new NotificationMessage("LunaCloud_stale",
                    "Amazon Luna: the Luna API is unreachable, using the last saved catalogue.", NotificationType.Info));
            }
            PlayniteApi.Notifications.Remove("LunaCloud_error");

            var all = new Dictionary<string, ApiGame>();
            foreach (var g in result.Data.games.Where(g => !string.IsNullOrEmpty(g.id) && !string.IsNullOrEmpty(g.name)))
                all[GameId(g)] = g;

            var existing = new HashSet<string>(PlayniteApi.Database.Games.Where(x => x.PluginId == Id).Select(x => x.GameId));
            var included = all.Values.Where(Included).ToList();

            pendingSync = all;
            pendingFirstImport = existing.Count == 0;
            pendingNew = included.Where(g => !existing.Contains(GameId(g))).ToList();
            return included.Select(ToMetadata).ToList();
        }

        private GameMetadata ToMetadata(ApiGame g)
        {
            bool claim = IsClaim(g);
            var m = new GameMetadata
            {
                GameId = GameId(g),
                Name = g.name,
                Source = new MetadataNameProperty(SourceName),
                Platforms = new HashSet<MetadataProperty>
                {
                    claim ? (MetadataProperty)new MetadataSpecProperty("pc_windows") : new MetadataNameProperty(S.PlatformName)
                },
                IsInstalled = !claim,
                Tags = new HashSet<MetadataProperty>(WantedTags(g).Select(t => new MetadataNameProperty(t))),
                Links = Links(g),
                Regions = new HashSet<MetadataProperty> { new MetadataNameProperty(Options.CountryName(S.Country)) },
            };
            if (S.ImportDescription) m.Description = DescriptionHtml(g);
            if (S.ImportImages)
            {
                var cover = Media(g.images?.portrait);
                var background = Media(g.images?.background) ?? Media(g.images?.landscape);
                var icon = Media(g.images?.icon);
                if (cover != null) m.CoverImage = new MetadataFile(cover);
                if (background != null) m.BackgroundImage = new MetadataFile(background);
                if (icon != null) m.Icon = new MetadataFile(icon);
            }
            if (S.ImportGenresCompanies)
            {
                m.Genres = Props(g.genres);
                m.Developers = Props(g.developers);
                m.Publishers = Props(g.publishers);
            }
            if (S.ImportReleaseDate) m.ReleaseDate = Release(g);
            if (S.ImportCriticScore) m.CriticScore = g.metacritic_score;
            if (S.ImportAgeRating && AgeRatingName(g) != null) m.AgeRatings = Props(new List<string> { AgeRatingName(g) });
            if (S.ImportFeatures) m.Features = Props(Features(g));
            return m;
        }

        private static HashSet<MetadataProperty> Props(IEnumerable<string> names) =>
            names == null ? null : new HashSet<MetadataProperty>(names.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => new MetadataNameProperty(n.Trim())));

        // ---------- Sync existing games ----------

        public override void OnLibraryUpdated(OnLibraryUpdatedEventArgs args)
        {
            if (pendingSync == null) return;
            try
            {
                Sync(pendingSync);
                Notify(pendingSync.Values.ToList(), pendingNew, pendingFirstImport);
            }
            catch (Exception e)
            {
                logger.Error(e, "Amazon Luna sync failed");
            }
            pendingSync = null;
            pendingNew = null;
        }

        private void Sync(Dictionary<string, ApiGame> all)
        {
            var db = PlayniteApi.Database;
            var managedIds = new HashSet<Guid>(ManagedTags
                .Select(n => db.Tags.FirstOrDefault(t => t.Name == S.TagPrefix + n)?.Id)
                .Where(id => id != null).Select(id => id.Value)
                .Concat(db.Tags.Where(t => t.Name != null && t.Name.StartsWith(S.TagPrefix + NewMonthTag)).Select(t => t.Id)));

            using (db.BufferedUpdate())
            {
                foreach (var game in db.Games.Where(x => x.PluginId == Id).ToList())
                {
                    all.TryGetValue(game.GameId, out var g);
                    if (g != null && !Included(g))
                    {
                        db.Games.Remove(game); // filtered out by the user's settings
                        continue;
                    }

                    bool changed = false;
                    var tags = (game.TagIds ?? new List<Guid>()).Where(t => !managedIds.Contains(t)).ToList();

                    if (g == null) // no longer on Luna
                    {
                        if (S.RemovedAction == "remove") { db.Games.Remove(game); continue; }
                        tags.Add(db.Tags.Add(S.TagPrefix + TRemoved).Id);
                        if (S.RemovedAction == "hide" && !game.Hidden) { game.Hidden = true; changed = true; }
                    }
                    else
                    {
                        tags.AddRange(WantedTags(g).Select(n => db.Tags.Add(n).Id));
                        if (ClaimExpired(g) && S.ExpiredClaimAction == "hide" && !game.Hidden) { game.Hidden = true; changed = true; }
                        changed |= UpdateFields(game, g);
                    }

                    if (!SameIds(game.TagIds, tags)) { game.TagIds = tags.Distinct().ToList(); changed = true; }
                    if (changed) db.Games.Update(game);
                }
            }
        }

        // Applies metadata to an existing game. Fills empty fields, or overwrites when the user chose that.
        private bool UpdateFields(Game game, ApiGame g)
        {
            var db = PlayniteApi.Database;
            bool ow = S.OverwriteExisting, changed = false;

            void Ids(List<Guid> current, List<Guid> wanted, Action<List<Guid>> set)
            {
                if (wanted.Count == 0 || !(ow || current == null || current.Count == 0) || SameIds(current, wanted)) return;
                set(wanted);
                changed = true;
            }

            if (S.ImportDescription && (ow || string.IsNullOrEmpty(game.Description)) && game.Description != DescriptionHtml(g))
            { game.Description = DescriptionHtml(g); changed = true; }

            if (S.ImportGenresCompanies)
            {
                Ids(game.GenreIds, (g.genres ?? new List<string>()).Select(n => db.Genres.Add(n).Id).ToList(), v => game.GenreIds = v);
                Ids(game.DeveloperIds, (g.developers ?? new List<string>()).Select(n => db.Companies.Add(n).Id).ToList(), v => game.DeveloperIds = v);
                Ids(game.PublisherIds, (g.publishers ?? new List<string>()).Select(n => db.Companies.Add(n).Id).ToList(), v => game.PublisherIds = v);
            }
            if (S.ImportFeatures)
                Ids(game.FeatureIds, Features(g).Select(n => db.Features.Add(n).Id).ToList(), v => game.FeatureIds = v);
            if (S.ImportAgeRating && AgeRatingName(g) != null)
                Ids(game.AgeRatingIds, new List<Guid> { db.AgeRatings.Add(AgeRatingName(g)).Id }, v => game.AgeRatingIds = v);
            Ids(game.RegionIds, new List<Guid> { db.Regions.Add(Options.CountryName(S.Country)).Id }, v => game.RegionIds = v);

            if (S.ImportReleaseDate && Release(g) is ReleaseDate rd && (ow || game.ReleaseDate == null) && !rd.Equals(game.ReleaseDate))
            { game.ReleaseDate = rd; changed = true; }
            if (S.ImportCriticScore && g.metacritic_score != null && (ow || game.CriticScore == null) && game.CriticScore != g.metacritic_score)
            { game.CriticScore = g.metacritic_score; changed = true; }

            // Structural fields are always kept in line with the API.
            if (!IsClaim(g))
            {
                var platform = db.Platforms.Add(S.PlatformName).Id;
                if (game.PlatformIds == null || game.PlatformIds.Count != 1 || game.PlatformIds[0] != platform)
                { game.PlatformIds = new List<Guid> { platform }; changed = true; }
            }
            else if (ClaimNotes(g) != null && game.Notes != ClaimNotes(g))
            { game.Notes = ClaimNotes(g); changed = true; }

            var wantedLinks = Links(g);
            var keep = (game.Links ?? new ObservableCollection<Link>()).Where(l => !ManagedLinks.Contains(l.Name)).ToList();
            var current = (game.Links ?? new ObservableCollection<Link>()).Where(l => ManagedLinks.Contains(l.Name))
                .Select(l => l.Name + "|" + l.Url).OrderBy(x => x);
            if (!current.SequenceEqual(wantedLinks.Select(l => l.Name + "|" + l.Url).OrderBy(x => x)))
            {
                game.Links = new ObservableCollection<Link>(keep.Concat(wantedLinks));
                changed = true;
            }
            return changed;
        }

        private static bool SameIds(List<Guid> a, List<Guid> b) =>
            new HashSet<Guid>(a ?? new List<Guid>()).SetEquals(b ?? new List<Guid>());

        // ---------- Notifications ----------

        private void Notify(List<ApiGame> all, List<ApiGame> newGames, bool firstImport)
        {
            if (!firstImport && newGames != null)
            {
                var streams = newGames.Where(g => !IsClaim(g)).ToList();
                var claims = newGames.Where(IsClaim).ToList();
                if (S.NotifyNewGames && streams.Count > 0)
                    NotifyList("LunaCloud_new_" + DateTime.UtcNow.ToString("yyyyMMdd"), "new on Luna", streams);
                if (S.NotifyNewClaims && claims.Count > 0)
                    NotifyList("LunaCloud_newclaims_" + DateTime.UtcNow.ToString("yyyyMMdd"), "new free PC games to claim", claims);
            }

            if (S.ClaimWarnDays > 0)
            {
                foreach (var g in all.Where(g => Included(g) && ClaimEndsWithin(g, S.ClaimWarnDays)))
                {
                    var gameId = GameId(g);
                    PlayniteApi.Notifications.Add(new NotificationMessage("LunaCloud_claim_" + g.id,
                        $"Amazon Luna: claim {g.name}{(StoreName(g) != null ? $" ({StoreName(g)})" : "")} before {ParseUtc(g.claim_end)?.ToLocalTime():d MMM HH:mm}." +
                        (RatingShort(g) != null ? $" {RatingShort(g)}." : ""),
                        NotificationType.Info, () => SelectGame(gameId)));
                }
            }
        }

        private void NotifyList(string id, string what, List<ApiGame> games)
        {
            var names = string.Join(", ", games.Take(5).Select(g => StoreName(g) != null ? $"{g.name} ({StoreName(g)})" : g.name)) + (games.Count > 5 ? $" and {games.Count - 5} more" : "");
            var first = GameId(games[0]);
            PlayniteApi.Notifications.Add(new NotificationMessage(id, $"Amazon Luna: {games.Count} {what}: {names}",
                NotificationType.Info, () => SelectGame(first)));
        }

        private void SelectGame(string gameId)
        {
            var game = PlayniteApi.Database.Games.FirstOrDefault(x => x.PluginId == Id && x.GameId == gameId);
            if (game != null) PlayniteApi.MainView.SelectGame(game.Id);
        }

        // ---------- Playing ----------

        public override IEnumerable<PlayController> GetPlayActions(GetPlayActionsArgs args)
        {
            if (args.Game.PluginId != Id) yield break;
            // Re-validate at launch time too: links can be edited by the user or by other plugins.
            var url = LunaPage(args.Game.Links?.FirstOrDefault(l => l.Name == PlayLink)?.Url);
            if (url == null) yield break;

            var browser = S.BrowserPath;
            if (!File.Exists(browser))
            {
                PlayniteApi.Dialogs.ShowErrorMessage("Set a valid browser in the Amazon Luna (Cloud) settings.", "Amazon Luna");
                yield break;
            }

            bool edge = Path.GetFileName(browser).Equals("msedge.exe", StringComparison.OrdinalIgnoreCase);
            // url is a validated, percent-encoded https Luna URL (no spaces or quotes), and is quoted as well.
            var quoted = "\"" + url + "\"";
            string arguments =
                S.BrowserMode == "kiosk" ? $"--kiosk {quoted}" + (edge ? " --edge-kiosk-type=fullscreen" : "") :
                S.BrowserMode == "fullscreen" ? $"--app={quoted} --start-fullscreen" :
                $"--app={quoted}";

            // If the browser is already running, it may hand the window to that process and exit,
            // so Playnite records only a short session. A separate profile would fix that (planned for v2).
            yield return new AutomaticPlayController(args.Game)
            {
                Name = PlayLink,
                Type = AutomaticPlayActionType.File,
                Path = browser,
                Arguments = arguments,
                WorkingDir = Path.GetDirectoryName(browser),
                TrackingMode = TrackingMode.Process,
            };
        }
    }
}
