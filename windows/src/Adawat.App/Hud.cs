using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Adawat.Core;

namespace Adawat.App;

/// <summary>A small toast at the top of the screen that says what Adawat is doing: working (with progress), done, or failed.</summary>
public sealed class Hud : Window
{
    public enum Style { Working, Success, Failure, Cancelled }

    public static Hud Shared { get; } = new();

    private readonly TextBlock _icon = new() { FontFamily = Theme.Icons, FontSize = 15, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _text = new TextBlock { FontSize = 12.5, FontWeight = FontWeights.Medium, Foreground = Theme.OnHud, TextWrapping = TextWrapping.Wrap, MaxWidth = 340, VerticalAlignment = VerticalAlignment.Center }.Font("Theme.Font");
    private readonly TextBlock _percent = new TextBlock { FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Theme.HudMuted, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }.Font("Theme.Font");
    private readonly Button _cancelButton;
    private readonly ProgressBar _bar = new() { Height = 4, Minimum = 0, Maximum = 1, Foreground = Theme.Accent, Background = Theme.ButtonFill, BorderThickness = new Thickness(0), Margin = new Thickness(0, 6, 0, 0), Visibility = Visibility.Collapsed };
    private readonly DispatcherTimer _hideTimer = new() { Interval = TimeSpan.FromSeconds(2.6) };
    private Style _style;
    private Action? _cancelAction;
    private bool _cancelRequested;
    private IntPtr _handle;

    private Hud()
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
        _cancelButton = UI.SmallButton(L10n.T("Cancel"), RequestCancel);
        _cancelButton.Margin = new Thickness(10, 0, 0, 0);
        _cancelButton.VerticalAlignment = VerticalAlignment.Center;
        _cancelButton.Visibility = Visibility.Collapsed;
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(_icon);
        row.Children.Add(new Border { Width = 9 });
        row.Children.Add(_text);
        row.Children.Add(_percent);
        row.Children.Add(_cancelButton);
        var column = new StackPanel();
        column.Children.Add(row);
        column.Children.Add(_bar);
        Content = new Border
        {
            Margin = new Thickness(18), Padding = new Thickness(14, 9, 14, 9),
            Background = Theme.HudBg, BorderBrush = Theme.LineStrong, BorderThickness = new Thickness(1),
            Effect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 4, Direction = 270, Opacity = 0.24, Color = Theme.ShadowColor }, Child = column,
        }.Radius("Theme.RadiusLarge");
        _hideTimer.Tick += (_, _) => { _hideTimer.Stop(); Fade(); };
        SourceInitialized += (_, _) =>
        {
            _handle = new WindowInteropHelper(this).Handle;
            ApplyClickThrough();
        };
        SizeChanged += (_, _) => Position();
    }

    public void ShowMessage(string text, Style style)
    {
        if (WindowLifecycle.IsClosingOrClosed(this)) return;
        ClearCancel();
        _style = style;
        _text.Text = L10n.T(text);
        _icon.Text = style switch { Style.Working => "", Style.Success => "", _ => "" };
        if (style == Style.Cancelled) _icon.Text = "\uE711";
        _icon.Foreground = style switch { Style.Failure => Theme.Danger, Style.Cancelled => Theme.Muted, _ => Theme.Accent2 };
        _bar.Visibility = Visibility.Collapsed;
        _percent.Text = "";
        if (style == Style.Working) _hideTimer.Stop(); else { _hideTimer.Interval = TimeSpan.FromSeconds(style == Style.Failure ? 4 : 2.6); _hideTimer.Start(); }
        BeginAnimation(OpacityProperty, null);
        Opacity = 1;
        if (!IsVisible) Show();
        Position();
    }

    /// <summary>Shows working progress with a Cancel button that invokes <paramref name="cancel"/> once.</summary>
    public void ShowCancelable(string text, Action cancel)
    {
        ShowMessage(text, Style.Working);
        if (WindowLifecycle.IsClosingOrClosed(this)) return;
        _cancelAction = cancel;
        _cancelButton.IsEnabled = true;
        _cancelButton.Visibility = Visibility.Visible;
        ApplyClickThrough();
        Position();
    }

    /// <summary>Removes the Cancel button and forgets the active cancellation callback.</summary>
    public void ClearCancel()
    {
        _cancelAction = null;
        _cancelRequested = false;
        if (_cancelButton is not null)
        {
            _cancelButton.IsEnabled = true;
            _cancelButton.Visibility = Visibility.Collapsed;
        }
        ApplyClickThrough();
    }

    private void RequestCancel()
    {
        var action = _cancelAction;
        if (action is null) return;
        _cancelAction = null;
        _cancelRequested = true;
        _cancelButton.IsEnabled = false;
        _cancelButton.Visibility = Visibility.Collapsed;
        _text.Text = L10n.T("Cancelling...");
        ApplyClickThrough();
        try { action(); }
        catch (ObjectDisposedException) { }
    }

    private void ApplyClickThrough()
    {
        if (_handle == IntPtr.Zero) return;
        Native.MakeToolWindow(_handle, clickThrough: _cancelButton.Visibility != Visibility.Visible);
    }

    public void Update(string text)
    {
        if (_style != Style.Working || _cancelRequested) return;
        _text.Text = L10n.T(text);
    }

    public void SetProgress(double fraction)
    {
        if (_style != Style.Working || _cancelRequested) return;
        _bar.Visibility = Visibility.Visible;
        _bar.Value = fraction;
        _percent.Text = $"{(int)Math.Round(fraction * 100)}%";
    }

    private void Fade()
    {
        if (WindowLifecycle.IsClosingOrClosed(this)) return;
        var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(220));
        fade.Completed += (_, _) => { if (Opacity == 0) WindowLifecycle.HideOnce(this); };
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
