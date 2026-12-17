using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Adawat.Core;

namespace Adawat.App;

/// <summary>
/// Queued top-of-screen alerts in the same visual language as <see cref="Hud"/>: a rounded card on
/// the active monitor, topmost and non-activating. Unlike the click-through Hud, the alert card can
/// be hovered to pause its timer or clicked to dismiss it; queued alerts appear one after another.
/// </summary>
public static class AlertNotifier
{
    private static readonly Queue<(string Title, string Detail)> Pending = new();
    private static AlertToast? _toast;
    private static bool _showing;

    public static void Show(string title, string detail)
    {
        var app = Application.Current;
        if (app is null || app.Dispatcher.HasShutdownStarted) return;
        if (!app.Dispatcher.CheckAccess())
        {
            app.Dispatcher.BeginInvoke(new Action(() => Show(title, detail)));
            return;
        }
        Pending.Enqueue((L10n.T(title), L10n.T(detail)));
        ShowNext();
    }

    public static void ShowTest() =>
        Show("Test alert", "This is how Adawat warns you when a sensor crosses its limit.");

    private static void ShowNext()
    {
        if (_showing || Pending.Count == 0) return;
        var next = Pending.Dequeue();
        _showing = true;
        if (_toast is null)
        {
            _toast = new AlertToast();
            _toast.Dismissed += OnDismissed;
        }
        _toast.Present(next.Title, next.Detail);
    }

    private static void OnDismissed()
    {
        _showing = false;
        ShowNext();
    }

    public static void Shutdown()
    {
        Pending.Clear();
        _showing = false;
        if (_toast is null) return;
        _toast.Dismissed -= OnDismissed;
        if (!WindowLifecycle.IsClosingOrClosed(_toast)) WindowLifecycle.CloseOnce(_toast);
        _toast = null;
    }
}

/// <summary>The alert card window. It never takes focus; hovering pauses the auto-dismiss timer.</summary>
internal sealed class AlertToast : Window
{
    private readonly DispatcherTimer _hideTimer = new() { Interval = TimeSpan.FromSeconds(6) };
    private readonly TextBlock _icon = new()
    {
        FontFamily = Theme.Icons,
        FontSize = 16,
        VerticalAlignment = VerticalAlignment.Top,
        Margin = new Thickness(0, 1, 0, 0),
    };
    private readonly TextBlock _title = new()
    {
        FontFamily = Theme.Font,
        FontSize = 12.5,
        FontWeight = FontWeights.SemiBold,
        Foreground = Theme.OnHud,
        TextWrapping = TextWrapping.Wrap,
        MaxWidth = 320,
    };
    private readonly TextBlock _detail = new()
    {
        FontFamily = Theme.Font,
        FontSize = 11.5,
        Foreground = Theme.HudMuted,
        TextWrapping = TextWrapping.Wrap,
        MaxWidth = 320,
        Margin = new Thickness(0, 2, 0, 0),
    };
    private bool _fading;

    public event Action? Dismissed;

    public AlertToast()
    {
        WindowLifecycle.Track(this);
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        FlowDirection = Theme.Direction;
        Cursor = Cursors.Hand;

        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(_title);
        text.Children.Add(_detail);
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(_icon);
        row.Children.Add(new Border { Width = 10 });
        row.Children.Add(text);

        Content = new Border
        {
            Margin = new Thickness(18),
            Padding = new Thickness(14, 10, 16, 10),
            Background = Theme.HudBg,
            BorderBrush = Theme.LineStrong,
            BorderThickness = new Thickness(1),
            Effect = new DropShadowEffect
            {
                BlurRadius = 18,
                ShadowDepth = 4,
                Direction = 270,
                Opacity = 0.24,
                Color = Theme.ShadowColor,
            },
            Child = row,
        }.Radius("Theme.RadiusLarge");

        _hideTimer.Tick += (_, _) => { _hideTimer.Stop(); Fade(); };
        MouseEnter += (_, _) => { if (!_fading) _hideTimer.Stop(); };
        MouseLeave += (_, _) =>
        {
            if (_fading || !IsVisible) return;
            _hideTimer.Interval = TimeSpan.FromSeconds(6);
            _hideTimer.Start();
        };
        MouseLeftButtonUp += (_, _) => { if (!_fading) Fade(); };
        SourceInitialized += (_, _) => Native.MakeToolWindow(new WindowInteropHelper(this).Handle, clickThrough: false);
        SizeChanged += (_, _) => Position();
    }

    /// <summary>A loose copy of the card for the snapshot command and documentation.</summary>
    internal static FrameworkElement Preview()
    {
        var toast = new AlertToast();
        toast._title.Text = "CPU temperature";
        toast._detail.Text = "CPU is at 91 °C (limit 85 °C).";
        toast._icon.Text = "\uE7BA";
        toast._icon.Foreground = Theme.Danger;
        var card = (Border)toast.Content;
        toast.Content = null;
        var frame = new Border { Padding = new Thickness(24), Child = card };
        frame.SetResourceReference(Border.BackgroundProperty, "Theme.Bg");
        return frame;
    }

    public void Present(string title, string detail)
    {
        if (WindowLifecycle.IsClosingOrClosed(this)) return;
        _fading = false;
        _hideTimer.Stop();
        _title.Text = title;
        _detail.Text = detail;
        _icon.Text = "\uE7BA";
        _icon.Foreground = Theme.Danger;
        BeginAnimation(OpacityProperty, null);
        Opacity = 1;
        if (!IsVisible) Show();
        Position();
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)));
        _hideTimer.Interval = TimeSpan.FromSeconds(6);
        if (!IsMouseOver) _hideTimer.Start();
    }

    private void Fade()
    {
        if (WindowLifecycle.IsClosingOrClosed(this) || _fading) return;
        _fading = true;
        _hideTimer.Stop();
        var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(200));
        fade.Completed += (_, _) =>
        {
            if (!_fading) return;
            _fading = false;
            WindowLifecycle.HideOnce(this);
            BeginAnimation(OpacityProperty, null);
            Opacity = 0;
            Dismissed?.Invoke();
        };
        BeginAnimation(OpacityProperty, fade);
    }

    /// <summary>Top centre of the screen with the pointer.</summary>
    private void Position()
    {
        Native.GetCursorPos(out var point);
        var work = Native.WorkArea(point.X, point.Y);
        var scale = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice.M11 ?? 1;
        Left = (work.Left + (work.Right - work.Left) / 2.0) / scale - ActualWidth / 2;
        Top = work.Top / scale + 6;
    }
}
