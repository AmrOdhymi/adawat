using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Adawat.Core;
using Adawat.Core.Translation;

namespace Adawat.App;

/// <summary>
/// A simple one-shot result card for the "Select Region" mode of Translate Screen: it shows the
/// translation of the dragged rectangle with auto RTL/LTR direction, Copy and Close.
/// </summary>
public sealed class RegionTranslateWindow : Window
{
    public static void ShowResult(string translated, string source, string target, Rect anchor)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            var window = new RegionTranslateWindow(translated, source, target, anchor);
            window.Show();
            window.Activate();
        });
    }

    private RegionTranslateWindow(string translated, string source, string target, Rect anchor)
    {
        var rtl = TranslationCatalog.IsRtl(target);
        var direction = rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        var screenLeft = SystemParameters.VirtualScreenLeft;
        var screenTop = SystemParameters.VirtualScreenTop;
        var screenWidth = Math.Max(360, SystemParameters.VirtualScreenWidth);
        var screenHeight = Math.Max(220, SystemParameters.VirtualScreenHeight);
        var width = Math.Clamp(anchor.Width, 340, 560);
        var maxHeight = Math.Min(420, screenHeight - 24);
        var left = Math.Clamp(anchor.X, screenLeft + 12, screenLeft + screenWidth - width - 12);
        var top = Math.Clamp(anchor.Y, screenTop + 12, screenTop + screenHeight - maxHeight - 12);

        Title = "Region translation";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = left;
        Top = top;
        Width = width;
        SizeToContent = SizeToContent.Height;
        MaxHeight = maxHeight;
        FontFamily = Theme.Font;

        var pairLabel = UI.Text($"{TranslationCatalog.Name(source)} → {TranslationCatalog.Name(target)}", 11.5, FontWeights.SemiBold, Theme.Accent);
        pairLabel.Margin = new Thickness(0, 0, 10, 0);

        var closeButton = UI.IconButton("\uE711", () => Close(), "Close", 24);
        var copyButton = UI.Button("Copy", () =>
        {
            Adawat.Core.Clipboard.CopyText(translated);
            Sounds.Tick();
            Hud.Shared.ShowMessage(L10n.T("Translation copied"), Hud.Style.Success);
        }, icon: "\uE8C8");
        copyButton.MinHeight = 26;
        copyButton.Margin = new Thickness(0, 0, 4, 0);

        var header = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, 8), Background = Brushes.Transparent };
        DockPanel.SetDock(closeButton, Dock.Right);
        header.Children.Add(closeButton);
        DockPanel.SetDock(copyButton, Dock.Right);
        header.Children.Add(copyButton);
        header.Children.Add(pairLabel);
        header.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ChangedButton != MouseButton.Left) return;
            if (e.OriginalSource is DependencyObject sourceElement && IsButton(sourceElement)) return;
            if (e.LeftButton != MouseButtonState.Pressed) return;
            try { DragMove(); } catch (InvalidOperationException) { }
            e.Handled = true;
        };

        var body = new TextBlock
        {
            Text = translated,
            FontFamily = Theme.Font,
            FontSize = 14.5,
            Foreground = Theme.Ink,
            TextWrapping = TextWrapping.Wrap,
            FlowDirection = direction,
            TextAlignment = TextAlignment.Left,
            LineHeight = 22,
        };
        var scroll = new ScrollViewer
        {
            Content = body,
            MaxHeight = 280,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            FlowDirection = direction,
            Focusable = false,
        };
        var bodyFrame = new Border
        {
            Child = scroll,
            Background = Theme.Field,
            Padding = new Thickness(10, 8, 10, 8),
            CornerRadius = Theme.SmallRadius,
            FlowDirection = direction,
        };

        var stack = new StackPanel();
        stack.Children.Add(header);
        stack.Children.Add(bodyFrame);

        Content = new Border
        {
            Child = stack,
            Background = Theme.Surface,
            BorderBrush = Theme.LineStrong,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(14, 10, 14, 12),
            CornerRadius = Theme.MediumRadius,
            Effect = new DropShadowEffect
            {
                BlurRadius = 20, ShadowDepth = 5, Direction = 270, Opacity = 0.24, Color = Theme.ShadowColor,
            },
        };

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                Close();
                e.Handled = true;
            }
        };

        SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(this).Handle;
            Native.RoundCorners(handle, !Theme.IsGraphite);
            Native.DarkTitleBar(handle, Theme.CurrentMode == AppThemeMode.Dark);
        };
    }

    private static bool IsButton(DependencyObject? source)
    {
        while (source != null)
        {
            if (source is Button) return true;
            source = source switch
            {
                Visual => VisualTreeHelper.GetParent(source),
                FrameworkContentElement content => content.Parent,
                _ => null,
            };
        }
        return false;
    }

    /// <summary>Renders the result card for snapshot checks.</summary>
    internal static FrameworkElement Preview()
    {
        var window = new RegionTranslateWindow(
            "الطقس لطيف اليوم.\nهذا نص تجريبي لترجمة منطقة محددة فقط دون قراءة الشاشة كاملة.",
            "en", "ar", new Rect(0, 0, 440, 140));
        var content = (FrameworkElement)window.Content;
        content.Width = 440;
        return content;
    }
}
