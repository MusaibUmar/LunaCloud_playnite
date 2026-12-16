using Playnite.SDK;
using Playnite.SDK.Data;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LunaCloud
{
    public class LunaCloudSettings
    {
        // --- Setup (asked on first start) ---
        public bool SetupDone { get; set; } = false;
        public string Country { get; set; } = "GB";
        public string Library { get; set; } = "standard";

        // --- What to import ---
        public string GameNightFilter { get; set; } = "all";   // all | only | exclude
        public string ExcludeGenres { get; set; } = "";        // comma separated

        // --- Metadata ---
        public bool OverwriteExisting { get; set; } = false;   // false = only fill empty fields
        public bool ImportDescription { get; set; } = true;
        public bool ImportImages { get; set; } = true;
        public bool ImportGenresCompanies { get; set; } = true;
        public bool ImportReleaseDate { get; set; } = true;
        public bool ImportCriticScore { get; set; } = true;
        public bool ImportAgeRating { get; set; } = true;
        public bool ImportFeatures { get; set; } = true;
        public string PlatformName { get; set; } = "Luna Cloud";
        public string TagPrefix { get; set; } = "Luna: ";
        public bool TagTop10 { get; set; } = true;
        public bool TagEditorsPick { get; set; } = true;
        public bool TagNewThisWeek { get; set; } = true;
        public bool TagNewMonth { get; set; } = true;
        public bool TagFeatured { get; set; } = false;

        // --- Claims ---
        public int ClaimWarnDays { get; set; } = 3;            // 0 = off
        public bool NotifyNewClaims { get; set; } = true;
        public string ExpiredClaimAction { get; set; } = "tag"; // tag | hide | remove

        // --- Library changes ---
        public bool NotifyNewGames { get; set; } = true;
        public string RemovedAction { get; set; } = "tag";      // tag | hide | remove

        // --- Playing ---
        public string BrowserPath { get; set; } = DetectBrowser();
        public string BrowserMode { get; set; } = "app";        // app | fullscreen | kiosk

        // --- Advanced ---
        public string ApiUrl { get; set; } = DefaultApiUrl;
        public int CacheHours { get; set; } = 24; // the catalogue changes weekly; minimum 1
        public bool CheckForUpdates { get; set; } = true; // daily GitHub release check (no add-on database auto-update yet)

        public const string DefaultApiUrl = "https://luna-api.lunaplaynite.workers.dev";

        // Claim-only countries can't stream Luna games, whatever library was chosen.
        public bool ClaimsOnlyCountry => Options.IsClaimsOnly(Country);
        public bool WantsStandard => !ClaimsOnlyCountry && (Library == "standard" || Library == "standard_premium" || Library == "standard_claims" || Library == "all");
        public bool WantsPremium => !ClaimsOnlyCountry && (Library == "standard_premium" || Library == "all");
        public bool WantsClaims => ClaimsOnlyCountry || Library == "standard_claims" || Library == "claims" || Library == "all";

        public bool WantsCategory(string category) =>
            category == "standard" ? WantsStandard :
            category == "premium" ? WantsPremium :
            category == "claims" && WantsClaims;

        public static string DetectBrowser()
        {
            var candidates = new[]
            {
                @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Google\Chrome\Application\chrome.exe",
                @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
            };
            return candidates.FirstOrDefault(File.Exists) ?? string.Empty;
        }
    }

    public class Country
    {
        public string Key { get; set; }
        public string Value { get; set; }
        public string Group { get; set; }
    }

    // Choice lists shown in the settings view: value -> label.
    public static class Options
    {
        public const string CloudGroup = "Cloud streaming + claimable games";
        public const string ClaimsGroup = "Claimable PC games only (no streaming)";

        // From Amazon's "Countries & Territories Eligible for Amazon Luna" page (checked 2026-12-02).
        // Ireland is listed there among the Prime Video countries, which can only claim games.
        public static readonly List<Country> Countries = new List<Country>
        {
            Cloud("GB", "United Kingdom"), Cloud("US", "United States"), Cloud("CA", "Canada"), Cloud("DE", "Germany"),
            Cloud("AT", "Austria"), Cloud("FR", "France"), Cloud("IT", "Italy"), Cloud("ES", "Spain"),
            Cloud("PT", "Portugal"), Cloud("PL", "Poland"), Cloud("NL", "Netherlands"), Cloud("BE", "Belgium"),
            Cloud("LU", "Luxembourg"), Cloud("SE", "Sweden"),
            Claims("AU", "Australia"), Claims("BR", "Brazil"), Claims("EG", "Egypt"), Claims("IN", "India"),
            Claims("IE", "Ireland (claims via Prime Video)"), Claims("JP", "Japan"), Claims("MX", "Mexico"), Claims("SA", "Saudi Arabia"),
            Claims("SG", "Singapore"), Claims("ZA", "South Africa"), Claims("TR", "Turkey"), Claims("AE", "United Arab Emirates"),
        };

        public static bool IsClaimsOnly(string code) =>
            Countries.Any(c => c.Key == code && c.Group == ClaimsGroup);

        public static readonly List<KeyValuePair<string, string>> Libraries = new List<KeyValuePair<string, string>>
        {
            Pair("standard", "Luna Standard only"),
            Pair("standard_premium", "Luna Standard + Luna Premium"),
            Pair("standard_claims", "Luna Standard + claimable PC games"),
            Pair("claims", "Claimable PC games only"),
            Pair("all", "Everything (Standard + Premium + claims)"),
        };

        public static readonly List<KeyValuePair<string, string>> GameNight = new List<KeyValuePair<string, string>>
        {
            Pair("all", "All games"), Pair("only", "Only GameNight games"), Pair("exclude", "No GameNight games"),
        };

        public static readonly List<KeyValuePair<string, string>> Actions = new List<KeyValuePair<string, string>>
        {
            Pair("tag", "Keep and tag it"), Pair("hide", "Hide it"), Pair("remove", "Remove it from Playnite"),
        };

        public static readonly List<KeyValuePair<string, string>> BrowserModes = new List<KeyValuePair<string, string>>
        {
            Pair("app", "App window (--app)"), Pair("fullscreen", "App window, fullscreen"), Pair("kiosk", "Kiosk (fullscreen, no browser UI)"),
        };

        public static string CountryName(string code) =>
            Countries.FirstOrDefault(c => c.Key == code).Value ?? code;

        private static Country Cloud(string code, string name) => new Country { Key = code, Value = name, Group = CloudGroup };
        private static Country Claims(string code, string name) => new Country { Key = code, Value = name, Group = ClaimsGroup };

        private static KeyValuePair<string, string> Pair(string key, string value) => new KeyValuePair<string, string>(key, value);
    }

    public class LunaCloudSettingsViewModel : ObservableObject, ISettings
    {
        private readonly LunaCloudLibrary plugin;
        private LunaCloudSettings editingClone;
        private LunaCloudSettings settings;

        public LunaCloudSettings Settings
        {
            get => settings;
            set
            {
                settings = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Country));
                OnPropertyChanged(nameof(IsStreamingCountry));
                OnPropertyChanged(nameof(Libraries));
                OnPropertyChanged(nameof(Library));
            }
        }

        public List<Country> Countries => Options.Countries;
        // Created on first use by the settings view (on the UI thread), grouped into cloud / claim-only.
        private System.Windows.Data.ListCollectionView groupedCountries;
        public System.Windows.Data.ListCollectionView GroupedCountries
        {
            get
            {
                if (groupedCountries == null)
                {
                    groupedCountries = new System.Windows.Data.ListCollectionView(Options.Countries);
                    groupedCountries.GroupDescriptions.Add(new System.Windows.Data.PropertyGroupDescription("Group"));
                }
                return groupedCountries;
            }
        }
        // Claim-only countries can't stream, so "Which games to add" offers only claimable games there.
        public List<KeyValuePair<string, string>> Libraries =>
            Settings.ClaimsOnlyCountry ? Options.Libraries.Where(l => l.Key == "claims").ToList() : Options.Libraries;

        // The view binds to these (not Settings.*) so a country change can update the library choices.
        public string Country
        {
            get => Settings.Country;
            set
            {
                if (value == null || value == Settings.Country || !Options.Countries.Any(c => c.Key == value)) return;
                Settings.Country = value;
                if (Settings.ClaimsOnlyCountry) Settings.Library = "claims";
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsStreamingCountry));
                OnPropertyChanged(nameof(Libraries));
                OnPropertyChanged(nameof(Library));
            }
        }

        public bool IsStreamingCountry => !Settings.ClaimsOnlyCountry;

        public string Library
        {
            get => Settings.Library;
            set
            {
                // WPF pushes null while the Libraries list is being swapped; ignore it and anything not offered.
                if (value == null || value == Settings.Library || !Libraries.Any(l => l.Key == value)) return;
                Settings.Library = value;
                OnPropertyChanged();
            }
        }
        public List<KeyValuePair<string, string>> GameNightOptions => Options.GameNight;
        public List<KeyValuePair<string, string>> ActionOptions => Options.Actions;
        public List<KeyValuePair<string, string>> BrowserModes => Options.BrowserModes;

        public LunaCloudSettingsViewModel(LunaCloudLibrary plugin)
        {
            this.plugin = plugin;
            Settings = plugin.LoadPluginSettings<LunaCloudSettings>() ?? new LunaCloudSettings();

            // Migrate settings saved by 1.0, which pointed at an earlier luna-api.*.workers.dev address.
            if (Uri.TryCreate(Settings.ApiUrl, UriKind.Absolute, out var saved)
                && saved.Host.StartsWith("luna-api.", StringComparison.OrdinalIgnoreCase)
                && saved.Host.EndsWith(".workers.dev", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(Settings.ApiUrl.TrimEnd('/'), LunaCloudSettings.DefaultApiUrl, StringComparison.OrdinalIgnoreCase))
            {
                Settings.ApiUrl = LunaCloudSettings.DefaultApiUrl;
                plugin.SavePluginSettings(Settings);
            }

            // 1.0 defaulted to 6 hours; the catalogue is weekly and checks are cheap (ETag), so 24 is the default now.
            if (Settings.CacheHours == 6)
            {
                Settings.CacheHours = 24;
                plugin.SavePluginSettings(Settings);
            }
        }

        public void BeginEdit() => editingClone = Serialization.GetClone(Settings);
        public void CancelEdit() => Settings = editingClone;

        public void EndEdit()
        {
            if (Settings.ClaimsOnlyCountry) Settings.Library = "claims"; // the only choice that makes sense there
            Settings.SetupDone = true;
            plugin.SavePluginSettings(Settings);
            plugin.OnSettingsSaved();
        }

        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();
            if (!Options.Countries.Any(c => c.Key == Settings.Country))
                errors.Add("Choose your Luna country.");
            if (!Options.Libraries.Any(l => l.Key == Settings.Library))
                errors.Add("Choose which Luna games to add.");
            if ((Settings.WantsStandard || Settings.WantsPremium) && !File.Exists(Settings.BrowserPath))
                errors.Add("Browser not found: " + Settings.BrowserPath);
            if (!Uri.TryCreate(Settings.ApiUrl, UriKind.Absolute, out var api) || api.Scheme != Uri.UriSchemeHttps)
                errors.Add("API URL must be a valid https:// address.");
            if (Settings.CacheHours < 1 || Settings.CacheHours > 168)
                errors.Add("Check for updates every 1 to 168 hours (the catalogue changes about once a week).");
            if (Settings.ClaimWarnDays < 0)
                errors.Add("Claim warning days can't be negative.");
            return errors.Count == 0;
        }
    }
}
