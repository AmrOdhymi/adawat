using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Adawat.Core;

namespace Adawat.App;

/// <summary>The four-page guide shown on first run: the app, the taskbar strip, files and tools, and where to find it.</summary>
public static class WelcomeWindow
{
    private static ToolWindow? _open;

    public static void Present()
    {
        if (_open != null) { WindowLifecycle.ActivateIfOpen(_open); return; }
        _open = Make(0);
        _open.Closed += (_, _) =>
        {
            _open = null;
            Settings.Current.HasSeenWelcome = true;
            Settings.Current.Save();
        };
        _open.Present();
    }

    public static ToolWindow Make(int startPage)
    {
        var window = new ToolWindow("Welcome to Adawat", 580);
        var page = Math.Clamp(startPage, 0, 3);
        var host = new ContentControl { Height = 380 };
        var dots = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var back = UI.Button("Back", () => { }, false);
        var next = UI.Button("Continue", () => { }, true);
        void Show()
        {
            page = Math.Clamp(page, 0, 3);
            host.Content = page switch { 0 => Intro(), 1 => Strip(), 2 => Tools(), _ => Finish() };
            dots.Children.Clear();
            for (var i = 0; i < 4; i++)
                dots.Children.Add(new Border { Width = 7, Height = 7, CornerRadius = new CornerRadius(4), Margin = new Thickness(3, 0, 3, 0), Background = i == page ? Theme.Accent : Theme.Hairline });
            back.Visibility = page == 0 ? Visibility.Hidden : Visibility.Visible;
            ((TextBlock)((StackPanel)next.Content).Children[0]).Text = L10n.T(page == 3 ? "Get Started" : "Continue");
        }
        back.Click += (_, _) => { page = Math.Max(0, page - 1); Show(); };
        next.Click += (_, _) => { if (page == 3) window.CloseOnce(); else { page++; Show(); } };
        window.Body = host;
        window.Leading(back);
        window.Trailing(next);
        window.Leading(dots);
        Show();
        return window;
    }

    private static StackPanel Centered(params UIElement[] children)
    {
        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var child in children)
        {
            if (child is FrameworkElement f) f.HorizontalAlignment = HorizontalAlignment.Center;
            stack.Children.Add(child);
        }
        return stack;
    }

    private static UIElement Intro()
    {
        var icon = new Image { Source = new BitmapImage(new Uri("pack://application:,,,/Assets/AppIcon-256.png")), Width = 112, Height = 112, Margin = new Thickness(0, 0, 0, 18) };
        var title = UI.Text("Welcome to Adawat", 26, FontWeights.Bold);
        title.FontFamily = Theme.Display;
        var text = UI.Text("Network, music, sensors and handy tools — right on your taskbar.", 14, color: Theme.Muted, wrap: true);
        text.TextAlignment = TextAlignment.Center;
        text.MaxWidth = 380;
        text.Margin = new Thickness(0, 10, 0, 0);
        return Centered(icon, title, text);
    }

    private static UIElement Strip()
    {
        var title = UI.Text("Your taskbar strip", 22, FontWeights.Bold);
        var lead = UI.Text("One quiet strip next to the clock. Click any capsule to open it.", 12.5, color: Theme.Muted, wrap: true);
        lead.TextAlignment = TextAlignment.Center;
        lead.MaxWidth = 420;
        lead.Margin = new Thickness(0, 8, 0, 18);

        var grid = new Grid { Width = 452 };
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.RowDefinitions.Add(new RowDefinition());
        grid.RowDefinitions.Add(new RowDefinition());

        void Add(int row, int column, FrameworkElement badge, string heading, string detail)
        {
            var content = new Grid();
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            badge.Margin = new Thickness(0, 0, 10, 0);
            badge.VerticalAlignment = VerticalAlignment.Top;
            content.Children.Add(badge);
            var words = new StackPanel();
            words.Children.Add(UI.Text(heading, 12, FontWeights.SemiBold));
            var body = UI.Text(detail, 10.5, color: Theme.Muted, wrap: true);
            body.Margin = new Thickness(0, 2, 0, 0);
            words.Children.Add(body);
            Grid.SetColumn(words, 1);
            content.Children.Add(words);
            var card = new Border
            {
                Background = Theme.Surface,
                BorderBrush = Theme.Hairline,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(11, 10, 11, 10),
                Margin = new Thickness(column == 0 ? 0 : 5, row == 0 ? 0 : 10, column == 1 ? 0 : 5, row == 1 ? 10 : 0),
                Child = content,
            }.Radius("Theme.RadiusLarge");
            Grid.SetRow(card, row);
            Grid.SetColumn(card, column);
            grid.Children.Add(card);
        }

        Border Badge(FrameworkElement glyph)
        {
            glyph.HorizontalAlignment = HorizontalAlignment.Center;
            glyph.VerticalAlignment = VerticalAlignment.Center;
            return new Border
            {
                Width = 32,
                Height = 32,
                CornerRadius = new CornerRadius(9),
                Background = Theme.AccentSoft,
                Child = glyph,
            };
        }

        var dot = new System.Windows.Shapes.Ellipse { Width = 10, Height = 10, Fill = Theme.Accent };
        Add(0, 0, Badge(dot), "Accent dot", "Click for the menu. Drag it up for the Quick Wheel.");
        Add(1, 0, Badge(UI.Icon("\uE968", 14, Theme.Accent)), "Network", "Hover for top programs. Click for full usage.");
        Add(0, 1, Badge(UI.Icon("\uE8D6", 14, Theme.Accent)), "Music", "Click to open the player, or drop audio and video files.");
        Add(1, 1, Badge(UI.Icon("\uE9D9", 14, Theme.Accent)), "Sensors", "CPU, memory, GPU, FPS and disk. Choose a layout in Settings.");
        return Centered(title, lead, grid);
    }

    private static UIElement Tools()
    {
        var settings = Settings.Current;
        var title = UI.Text("Quick tools and files", 22, FontWeights.Bold);
        var lead = UI.Text("Drag files and press a key to open a wheel, or use the Quick Wheel for everyday tools.", 12.5, color: Theme.Muted, wrap: true);
        lead.TextAlignment = TextAlignment.Center;
        lead.MaxWidth = 430;
        lead.Margin = new Thickness(0, 8, 0, 16);

        var caps = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var (key, mode) in new[] { (settings.ConvertKey, "Convert"), (settings.ToolsKey, "Tools"), (settings.ActionsKey, "Actions") })
        {
            if (key == ModifierKey.None) continue;
            var inner = new StackPanel();
            var symbol = UI.Text(key switch { ModifierKey.Shift => "⇧", ModifierKey.Ctrl => "Ctrl", _ => "Alt" }, 15, FontWeights.SemiBold);
            symbol.HorizontalAlignment = HorizontalAlignment.Center;
            var name = UI.Text(Tray.Key(key), 10.5, color: Theme.Muted);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            inner.Children.Add(symbol);
            inner.Children.Add(name);
            var cap = new Border
            {
                Width = 76,
                Height = 58,
                Background = Theme.Surface,
                BorderBrush = Theme.Hairline,
                BorderThickness = new Thickness(1),
                Child = inner,
                Margin = new Thickness(5, 0, 5, 0),
                Padding = new Thickness(0, 8, 0, 0),
            }.Radius("Theme.RadiusMedium");
            var column = new StackPanel();
            column.Children.Add(cap);
            var caption = UI.Text(mode, 11, color: Theme.Muted);
            caption.HorizontalAlignment = HorizontalAlignment.Center;
            caption.Margin = new Thickness(0, 6, 0, 0);
            column.Children.Add(caption);
            caps.Children.Add(column);
        }
        if (caps.Children.Count == 0)
            caps.Children.Add(UI.Text("Set wheel keys in Settings.", 11.5, color: Theme.Muted));

        var shortcut = settings.QuickWheelHotkey.Contains('+') ? settings.QuickWheelHotkey.Replace("+", " + ") : settings.QuickWheelHotkey;
        var quickContent = new Grid();
        quickContent.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        quickContent.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        quickContent.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var quickBadge = new Border
        {
            Width = 32,
            Height = 32,
            CornerRadius = new CornerRadius(9),
            Background = Theme.AccentSoft,
            Margin = new Thickness(0, 0, 10, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = UI.Icon("\uE71D", 14, Theme.Accent),
        };
        ((TextBlock)quickBadge.Child).HorizontalAlignment = HorizontalAlignment.Center;
        quickContent.Children.Add(quickBadge);
        var quickWords = new StackPanel();
        quickWords.Children.Add(UI.Text("Quick Wheel", 12.5, FontWeights.SemiBold));
        var quickDetail = UI.Text("Screenshots, QR codes, translation, clipboard, notepad and more.", 10.5, color: Theme.Muted, wrap: true);
        quickDetail.Margin = new Thickness(0, 2, 0, 0);
        quickWords.Children.Add(quickDetail);
        Grid.SetColumn(quickWords, 1);
        quickContent.Children.Add(quickWords);
        var shortcutPill = new Border
        {
            Background = Theme.AccentSoft,
            Padding = new Thickness(9, 4, 9, 4),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(10, 0, 0, 0),
            Child = UI.Text(shortcut, 11, FontWeights.SemiBold, Theme.Accent),
        }.Radius("Theme.RadiusSmall");
        Grid.SetColumn(shortcutPill, 2);
        quickContent.Children.Add(shortcutPill);
        var quick = new Border
        {
            Width = 430,
            Background = Theme.Surface,
            BorderBrush = Theme.Hairline,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(14, 11, 14, 11),
            Margin = new Thickness(0, 20, 0, 0),
            Child = quickContent,
        }.Radius("Theme.RadiusLarge");
        return Centered(title, lead, caps, quick);
    }

    private static UIElement Finish()
    {
        var check = new Border
        {
            Width = 72,
            Height = 72,
            CornerRadius = new CornerRadius(36),
            Background = Theme.AccentSoft,
            Margin = new Thickness(0, 0, 0, 18),
            Child = UI.Icon("\uE73E", 30, Theme.Accent),
        };
        ((TextBlock)check.Child).HorizontalAlignment = HorizontalAlignment.Center;
        var title = UI.Text("You're all set", 24, FontWeights.Bold);
        var text = UI.Text("Find the accent dot next to the clock. Click it for Settings, Floats and more.", 14, color: Theme.Muted, wrap: true);
        text.TextAlignment = TextAlignment.Center;
        text.MaxWidth = 380;
        text.Margin = new Thickness(0, 10, 0, 0);
        return Centered(check, title, text);
    }
}
