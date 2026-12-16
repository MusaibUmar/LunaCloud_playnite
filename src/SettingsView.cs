using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;

namespace LunaCloud
{
    // Built in code (no XAML) so the plugin compiles with plain csc.
    public class LunaCloudSettingsView : UserControl
    {
        private readonly StackPanel panel = new StackPanel { Margin = new Thickness(20) };

        public LunaCloudSettingsView()
        {
            Header("1. Your Luna country", first: true);
            Note("Luna's catalogue and descriptions are loaded for this country, in its language.");
            GroupedCombo("GroupedCountries", "Country");
            Note("In claim-only countries Luna can't stream games, so only claimable PC games are added, in English. "
               + "Their list comes from luna.amazon.com and may differ slightly from what your account sees.");

            Header("2. Which games to add");
            Combo("Libraries", "Library");
            Note("Standard and Premium games are streamed in your browser. Claimable games are free PC games you claim with Prime. "
               + "Claim-only countries can only add claimable games.");

            Header("Filters");
            // GameNight is a streaming feature, so it's hidden for claim-only countries.
            StreamingOnly(Label("GameNight games:"), Combo("GameNightOptions", "Settings.GameNightFilter"));
            Label("Skip these genres (comma separated, e.g. Tabletop, Party):");
            Text("Settings.ExcludeGenres");

            Header("Metadata");
            Check("Settings.OverwriteExisting", "Overwrite existing metadata (otherwise only empty fields are filled, so your edits are kept)");
            Check("Settings.ImportDescription", "Description (in your country's language)");
            Check("Settings.ImportImages", "Cover, background and icon (untick to let other metadata plugins provide them)");
            Check("Settings.ImportGenresCompanies", "Genres, developers and publishers");
            Check("Settings.ImportReleaseDate", "Release date");
            Check("Settings.ImportCriticScore", "Critic score (Metacritic)");
            Check("Settings.ImportAgeRating", "Age rating");
            Check("Settings.ImportFeatures", "Features (game modes, controllers, GameNight)");
            Label("Platform name for streamed games:");
            Text("Settings.PlatformName");
            Label("Tag prefix:");
            Text("Settings.TagPrefix");
            Label("Weekly tags:");
            Check("Settings.TagTop10", "Top 10");
            Check("Settings.TagEditorsPick", "Editor's Pick");
            Check("Settings.TagNewThisWeek", "New This Week (came to Luna in this week's update)");
            Check("Settings.TagNewMonth", "New this <month> (e.g. \"New this December\": games added this month)");
            Check("Settings.TagFeatured", "Featured");

            Header("Claimable games");
            Label("Warn me when a claim ends within this many days (0 = off):");
            Text("Settings.ClaimWarnDays");
            Check("Settings.NotifyNewClaims", "Notify me about new games to claim");
            Label("When a claim expires:");
            Combo("ActionOptions", "Settings.ExpiredClaimAction");

            Header("Library changes");
            Check("Settings.NotifyNewGames", "Notify me when Luna adds games");
            Label("When a game leaves Luna:");
            Combo("ActionOptions", "Settings.RemovedAction");

            Header("Playing");
            Label("Browser (Edge or Chrome):");
            Text("Settings.BrowserPath");
            Label("Window:");
            Combo("BrowserModes", "Settings.BrowserMode");

            Header("Advanced");
            Label("Check for catalogue updates every this many hours (1–168):");
            Text("Settings.CacheHours");
            Note("Luna's catalogue changes about once a week. Checks that find nothing new cost almost nothing, so 24 hours is a good default.");
            Check("Settings.CheckForUpdates", "Tell me when a new version of this plugin is available (checks GitHub once a day)");

            Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        }

        private void Header(string text, bool first = false) =>
            panel.Children.Add(new TextBlock { Text = text, FontWeight = FontWeights.Bold, FontSize = 15, Margin = new Thickness(0, first ? 0 : 18, 0, 6) });

        private void StreamingOnly(params FrameworkElement[] elements)
        {
            foreach (var e in elements)
                e.SetBinding(VisibilityProperty, new Binding("IsStreamingCountry") { Converter = new BooleanToVisibilityConverter() });
        }

        private TextBlock Label(string text) => Add(new TextBlock { Text = text, Margin = new Thickness(0, 6, 0, 2) });

        private T Add<T>(T element) where T : UIElement
        {
            panel.Children.Add(element);
            return element;
        }

        private void Note(string text) =>
            panel.Children.Add(new TextBlock { Text = text, Opacity = 0.7, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 4) });

        private void Text(string path)
        {
            var box = new TextBox { Margin = new Thickness(0, 0, 0, 4) };
            box.SetBinding(TextBox.TextProperty, new Binding(path) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
            panel.Children.Add(box);
        }

        private void Check(string path, string label)
        {
            var check = new CheckBox { Content = label, Margin = new Thickness(0, 2, 0, 2) };
            check.SetBinding(ToggleButton.IsCheckedProperty, new Binding(path) { Mode = BindingMode.TwoWay });
            panel.Children.Add(check);
        }

        // A combo box with a bold header above each group (itemsPath must be a grouped collection view).
        private void GroupedCombo(string itemsPath, string valuePath)
        {
            var combo = Combo(itemsPath, valuePath);
            combo.MaxDropDownHeight = 420;
            // Grouped items scroll a whole group at a time unless scrolling is per pixel.
            ScrollViewer.SetCanContentScroll(combo, false);
            var header = new FrameworkElementFactory(typeof(TextBlock));
            header.SetBinding(TextBlock.TextProperty, new Binding("Name"));
            header.SetValue(TextBlock.FontWeightProperty, FontWeights.Bold);
            header.SetValue(TextBlock.OpacityProperty, 0.8);
            header.SetValue(FrameworkElement.MarginProperty, new Thickness(4, 6, 0, 2));
            combo.GroupStyle.Add(new GroupStyle { HeaderTemplate = new DataTemplate { VisualTree = header } });
        }

        private ComboBox Combo(string itemsPath, string valuePath)
        {
            var combo = new ComboBox { DisplayMemberPath = "Value", SelectedValuePath = "Key", Margin = new Thickness(0, 0, 0, 4), MaxWidth = 420, HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 300 };
            combo.SetBinding(ItemsControl.ItemsSourceProperty, new Binding(itemsPath));
            combo.SetBinding(Selector.SelectedValueProperty, new Binding(valuePath) { Mode = BindingMode.TwoWay });
            panel.Children.Add(combo);
            return combo;
        }
    }
}
