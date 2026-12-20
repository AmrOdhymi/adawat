using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Adawat.Core;

namespace Adawat.App;

/// <summary>
/// In-app picker for Bluetooth Object Push targets. It never launches fsquirt: the chosen
/// device is returned to <see cref="BluetoothSender"/>, which opens the RFCOMM/OBEX session.
/// </summary>
internal sealed class BluetoothPickerWindow : ToolWindow
{
    private enum BannerKind { Info, Warning }

    private sealed class DeviceRowView
    {
        public DeviceRowView(BluetoothDeviceInfo device, Border border, TextBlock check)
        {
            Device = device;
            Border = border;
            Check = check;
        }

        public BluetoothDeviceInfo Device { get; }
        public Border Border { get; }
        public TextBlock Check { get; }
    }

    private readonly StackPanel _devicePanel = new();
    private readonly Border _deviceArea;
    private readonly Border _statusBanner;
    private readonly TextBlock _statusIcon;
    private readonly TextBlock _statusText;
    private readonly Button _refreshButton;
    private readonly Button _sendButton;
    private readonly DispatcherTimer _pollTimer = new() { Interval = TimeSpan.FromSeconds(1.5) };
    private readonly List<DeviceRowView> _rows = [];
    private BluetoothDiscoveryResult? _result;
    private BluetoothDeviceInfo? _selected;
    private bool _refreshing;
    private bool _closed;

    public BluetoothDeviceInfo? SelectedDevice => _selected;

    public BluetoothPickerWindow(IReadOnlyList<string> files) : base("Send to Bluetooth device", 520)
    {
        long totalBytes = 0;
        foreach (var file in files)
        {
            try { totalBytes += new FileInfo(file).Length; }
            catch { }
        }

        var body = new StackPanel();
        var summary = files.Count == 1
            ? $"Send \"{Path.GetFileName(files[0])}\" ({FormatSize(totalBytes)}) to a paired Bluetooth device."
            : $"Send {files.Count} files ({FormatSize(totalBytes)}) to a paired Bluetooth device.";
        body.Children.Add(UI.Text(summary, 13.5, FontWeights.SemiBold, Theme.Ink, wrap: true));
        var hint = UI.Caption("Choose a device. Keep it nearby and ready to accept the files.");
        hint.Margin = new Thickness(0, 5, 0, 12);
        body.Children.Add(hint);

        _statusIcon = UI.Icon("\uE946", 13, Theme.Muted);
        _statusText = UI.Text("", 12.5, FontWeights.Medium, Theme.Ink, wrap: true);
        _statusText.Margin = new Thickness(8, 0, 0, 0);
        var statusRow = new Grid();
        statusRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        statusRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        statusRow.Children.Add(_statusIcon);
        Grid.SetColumn(_statusText, 1);
        statusRow.Children.Add(_statusText);
        _statusBanner = new Border
        {
            Background = Theme.Field,
            Padding = new Thickness(12, 10, 12, 10),
            Margin = new Thickness(0, 0, 0, 10),
            Child = statusRow,
            Visibility = Visibility.Collapsed,
        }.Radius("Theme.RadiusMedium");
        body.Children.Add(_statusBanner);

        var scroll = new ScrollViewer
        {
            Content = _devicePanel,
            MaxHeight = 330,
            Padding = new Thickness(6),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Background = Theme.Field,
        };
        _deviceArea = new Border
        {
            BorderBrush = Theme.Hairline,
            BorderThickness = new Thickness(1),
            Child = scroll,
            Margin = new Thickness(0, 0, 0, 4),
            Visibility = Visibility.Collapsed,
        }.Radius("Theme.RadiusMedium");
        body.Children.Add(_deviceArea);
        Body = body;

        var settings = UI.Button("Bluetooth settings", OpenBluetoothSettings);
        var cancel = UI.Button("Cancel", CloseOnce);
        Leading(settings, cancel);

        _refreshButton = UI.Button("Refresh", () => _ = RefreshAsync());
        _sendButton = UI.Button("Send", Accept, primary: true);
        _sendButton.IsEnabled = false;
        Trailing(_refreshButton, _sendButton);

        ShowActivated = true;
        _pollTimer.Tick += (_, _) =>
        {
            if (!_closed) _ = RefreshAsync();
        };
        Loaded += (_, _) => _ = RefreshAsync();
        Loaded += (_, _) => Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(PresentDialog));
        PreviewKeyDown += (_, e) =>
        {
            // Let a focused button handle Enter itself; otherwise Enter confirms the chosen device.
            if (e.Key == Key.Enter && _selected is not null && Keyboard.FocusedElement is not Button)
            {
                e.Handled = true;
                Accept();
            }
        };
    }

    protected override void OnClosed(EventArgs e)
    {
        _closed = true;
        _pollTimer.Stop();
        base.OnClosed(e);
    }

    /// <summary>Centres the picker on the monitor that currently holds the pointer.</summary>
    public void CenterOnCursorScreen()
    {
        WindowStartupLocation = WindowStartupLocation.Manual;
        // Place it before the first paint so it never flashes on another monitor, then correct
        // the vertical position once the content has been measured.
        PlaceOnCursorScreen(estimateHeight: true);
        Loaded += (_, _) => PlaceOnCursorScreen(estimateHeight: false);
        DpiChanged += (_, _) => Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => PlaceOnCursorScreen(estimateHeight: false)));
    }

    private void PlaceOnCursorScreen(bool estimateHeight)
    {
        if (WindowLifecycle.IsClosingOrClosed(this)) return;
        if (!Native.GetCursorPos(out var point)) return;
        var work = Native.WorkArea(point.X, point.Y);
        var scale = Native.ScaleForPoint(point.X, point.Y);
        if (scale <= 0) scale = 1;
        var width = ActualWidth > 0 ? ActualWidth : Width;
        var height = estimateHeight || ActualHeight <= 0 ? 420 : ActualHeight;
        var left = (work.Left + (work.Right - work.Left) / 2.0) / scale - width / 2;
        var top = (work.Top + (work.Bottom - work.Top) / 2.0) / scale - height / 2;
        Left = Math.Max(work.Left / scale, Math.Min(left, work.Right / scale - width));
        Top = Math.Max(work.Top / scale, Math.Min(top, work.Bottom / scale - height));
    }

    /// <summary>Raises this modal dialog above the foreground app without leaving it permanently topmost.</summary>
    private void PresentDialog()
    {
        if (WindowLifecycle.IsClosingOrClosed(this)) return;
        try
        {
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Topmost = true;
            Topmost = false;
            Activate();
            Focus();
            var handle = new WindowInteropHelper(this).Handle;
            if (handle != IntPtr.Zero) Native.SetForegroundWindow(handle);
        }
        catch (InvalidOperationException) { }
    }

    private async Task RefreshAsync()
    {
        if (_refreshing || _closed || WindowLifecycle.IsClosingOrClosed(this)) return;
        _refreshing = true;
        _refreshButton.IsEnabled = false;
        var firstLoad = _result is null;
        if (firstLoad)
        {
            ShowBanner(BannerKind.Info, "Looking for paired Bluetooth devices...");
            _deviceArea.Visibility = Visibility.Collapsed;
        }

        try
        {
            var result = await BluetoothDiscovery.EnumerateAsync();
            if (_closed || WindowLifecycle.IsClosingOrClosed(this)) return;
            if (_result is not null && SameResult(_result, result)) return;
            ApplyResult(result);
        }
        catch (Exception ex)
        {
            Log.Write($"Bluetooth picker refresh error: {ex}");
            if (_closed || WindowLifecycle.IsClosingOrClosed(this)) return;
            ApplyResult(new BluetoothDiscoveryResult(BluetoothRadioState.Error, [], ex.Message));
        }
        finally
        {
            _refreshing = false;
            if (!_closed && !WindowLifecycle.IsClosingOrClosed(this)) _refreshButton.IsEnabled = true;
        }
    }

    private static bool SameResult(BluetoothDiscoveryResult a, BluetoothDiscoveryResult b)
    {
        if (a.RadioState != b.RadioState || a.Detail != b.Detail || a.Devices.Count != b.Devices.Count) return false;
        for (int i = 0; i < a.Devices.Count; i++)
        {
            var x = a.Devices[i];
            var y = b.Devices[i];
            if (x.Address != y.Address || x.Name != y.Name || x.SupportsObjectPush != y.SupportsObjectPush || x.Connected != y.Connected)
                return false;
        }
        return true;
    }

    private void ApplyResult(BluetoothDiscoveryResult result)
    {
        _result = result;
        if (_selected is not null)
            _selected = result.Devices.FirstOrDefault(d => d.Address == _selected.Address);

        _rows.Clear();
        _devicePanel.Children.Clear();

        switch (result.RadioState)
        {
            case BluetoothRadioState.Ready when result.Devices.Count == 0:
                ShowBanner(BannerKind.Info,
                    "No paired devices with file transfer were found. Pair your device in Windows Settings, then wait or tap Refresh.");
                _deviceArea.Visibility = Visibility.Collapsed;
                break;
            case BluetoothRadioState.Ready:
                _statusBanner.Visibility = Visibility.Collapsed;
                foreach (var device in result.Devices) AddDeviceRow(device);
                _deviceArea.Visibility = Visibility.Visible;
                break;
            case BluetoothRadioState.Off:
                ShowBanner(BannerKind.Warning,
                    "Bluetooth is turned off. Turn it on in Windows Settings, then choose your device here.");
                _deviceArea.Visibility = Visibility.Collapsed;
                break;
            case BluetoothRadioState.Disabled:
                ShowBanner(BannerKind.Warning,
                    "Bluetooth is disabled. Enable it in Windows Settings, then choose your device here.");
                _deviceArea.Visibility = Visibility.Collapsed;
                break;
            case BluetoothRadioState.NoAdapter:
                ShowBanner(BannerKind.Warning, "No Bluetooth adapter was found on this PC.");
                _deviceArea.Visibility = Visibility.Collapsed;
                break;
            default:
                ShowBanner(BannerKind.Warning,
                    "Bluetooth isn't ready. Check Windows Bluetooth settings and tap Refresh.");
                _deviceArea.Visibility = Visibility.Collapsed;
                break;
        }

        UpdateSelection();

        bool shouldPoll = result.RadioState is BluetoothRadioState.Off or BluetoothRadioState.Disabled
                or BluetoothRadioState.Unavailable or BluetoothRadioState.Error
            || (result.RadioState == BluetoothRadioState.Ready && result.Devices.Count == 0);
        if (shouldPoll)
        {
            if (!_pollTimer.IsEnabled) _pollTimer.Start();
        }
        else
        {
            _pollTimer.Stop();
        }
    }

    private void ShowBanner(BannerKind kind, string text)
    {
        _statusBanner.Visibility = Visibility.Visible;
        _statusBanner.Background = kind == BannerKind.Warning ? Theme.DangerSoft : Theme.Field;
        _statusIcon.Text = kind == BannerKind.Warning ? "\uE7BA" : "\uE946";
        _statusIcon.Foreground = kind == BannerKind.Warning ? Theme.Danger : Theme.Muted;
        _statusText.Text = L10n.T(text);
    }

    private void AddDeviceRow(BluetoothDeviceInfo device)
    {
        var row = new Border
        {
            Padding = new Thickness(10, 8, 10, 8),
            Margin = new Thickness(0, 0, 0, 4),
            BorderThickness = new Thickness(1),
            Background = Brushes.Transparent,
            BorderBrush = Brushes.Transparent,
            Cursor = Cursors.Hand,
        }.Radius("Theme.RadiusMedium");

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var icon = UI.Icon("\uE702", 15, Theme.Accent);
        icon.HorizontalAlignment = HorizontalAlignment.Center;
        var iconBox = new Border
        {
            Width = 34,
            Height = 34,
            Background = Theme.ButtonFill,
            Margin = new Thickness(0, 0, 10, 0),
            Child = icon,
        }.Radius("Theme.RadiusSmall");
        grid.Children.Add(iconBox);

        var textPanel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var nameBlock = UI.Text(device.Name, 13, FontWeights.SemiBold, Theme.Ink);
        nameBlock.TextTrimming = TextTrimming.CharacterEllipsis;
        textPanel.Children.Add(nameBlock);
        var status = UI.Text($"{device.AddressText}  -  {DeviceStatus(device)}", 11.5, null, Theme.Muted);
        status.TextTrimming = TextTrimming.CharacterEllipsis;
        status.Margin = new Thickness(0, 2, 0, 0);
        textPanel.Children.Add(status);
        Grid.SetColumn(textPanel, 1);
        grid.Children.Add(textPanel);

        var check = UI.Icon("\uE73E", 13, Theme.Accent);
        check.Visibility = Visibility.Collapsed;
        check.Margin = new Thickness(8, 0, 2, 0);
        Grid.SetColumn(check, 2);
        grid.Children.Add(check);

        row.Child = grid;

        bool IsSelected() => _selected is not null && _selected.Address == device.Address;
        row.MouseEnter += (_, _) => { if (!IsSelected()) row.Background = Theme.Surface2; };
        row.MouseLeave += (_, _) => { if (!IsSelected()) row.Background = Brushes.Transparent; };
        row.MouseLeftButtonUp += (_, e) =>
        {
            Select(device);
            if (e.ClickCount >= 2) Accept();
        };

        var view = new DeviceRowView(device, row, check);
        _rows.Add(view);
        _devicePanel.Children.Add(row);
    }

    private void Select(BluetoothDeviceInfo device)
    {
        _selected = device;
        UpdateSelection();
    }

    private void UpdateSelection()
    {
        foreach (var row in _rows)
        {
            bool selected = _selected is not null && row.Device.Address == _selected.Address;
            row.Border.Background = selected ? Theme.Hub : Brushes.Transparent;
            row.Border.BorderBrush = selected ? Theme.Accent : Brushes.Transparent;
            row.Check.Visibility = selected ? Visibility.Visible : Visibility.Collapsed;
        }
        _sendButton.IsEnabled = _selected is not null;
    }

    private void Accept()
    {
        if (_selected is null) return;
        try { DialogResult = true; }
        catch (InvalidOperationException) { CloseOnce(); }
    }

    private void OpenBluetoothSettings()
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:bluetooth") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Log.Write($"Open Bluetooth settings error: {ex}");
        }
    }

    private static string DeviceStatus(BluetoothDeviceInfo device)
    {
        if (device.SupportsObjectPush)
            return device.Connected ? "Connected - ready for file transfer" : "Paired - ready for file transfer";
        return device.Connected ? "Connected - file transfer not detected" : "Paired - file transfer not detected";
    }

    private static string FormatSize(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        int unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        return unit == 0 ? $"{bytes} B" : $"{value:0.#} {units[unit]}";
    }
}
