using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Adawat.Core;
using Adawat.Core.Firewall;

namespace Adawat.App;

/// <summary>
/// A NetLimiter-style firewall view of programs that own TCP/UDP endpoints. Listing needs no
/// elevation; an elevated helper started from the Grant access button applies per-program and
/// global Windows Firewall block rules, resets existing IPv4 TCP connections, and keeps the UI
/// responsive. Adawat itself stays unelevated so drag and drop from Explorer keeps working.
/// </summary>
public static class NetworkProgramsWindow
{
    private static ToolWindow? _open;
    private const double FirewallColumnWidth = 136;

    public static void Present()
    {
        if (_open != null) { WindowLifecycle.ActivateIfOpen(_open); return; }
        _open = Make();
        _open.Closed += (_, _) => _open = null;
        _open.Present();
    }

    public static ToolWindow Make()
    {
        var window = new ToolWindow("Network Programs", 900);
        // The list is live: programs appear and disappear every two seconds. A fixed height with
        // a scrolling list keeps the window where it opened instead of growing past the screen.
        var workArea = SystemParameters.WorkArea;
        window.Width = Math.Min(900, Math.Max(640, workArea.Width - 80));
        window.Height = Math.Min(820, Math.Max(320, workArea.Height - 80));
        window.MinHeight = Math.Min(420, window.Height);
        window.MaxHeight = window.Height;
        window.SizeToContent = SizeToContent.Manual;
        var all = new List<NetworkProgramInfo>();
        var blocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var modes = new Dictionary<string, BlockMode>(StringComparer.OrdinalIgnoreCase);
        var busy = false;
        var scanning = false;
        var granting = false;
        var advancedBusy = false;
        var advancedWanted = false;
        var lastAdvancedOn = false;
        var closed = false;
        var readable = true;
        var blockingEnabled = false;
        var allBlocked = false;
        var lastUpdated = DateTime.MinValue;
        var lastSignature = "";
        var stateVersion = 0;
        var rates = new Dictionary<string, NetworkProcessRate>(StringComparer.OrdinalIgnoreCase);
        var rows = new Dictionary<string, Border>(StringComparer.OrdinalIgnoreCase);
        var rateRows = new List<(NetworkProgramInfo Program, TextBlock Down, TextBlock Up)>();
        var order = new List<string>();

        var summary = UI.Text("Scanning network connections...", 14, FontWeights.SemiBold, Theme.Ink);
        var updated = UI.Caption("Starting...");
        updated.HorizontalAlignment = HorizontalAlignment.Right;
        updated.VerticalAlignment = VerticalAlignment.Center;

        var summaryRow = new Grid();
        summaryRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        summaryRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        summaryRow.Children.Add(summary);
        Grid.SetColumn(updated, 1);
        summaryRow.Children.Add(updated);

        var intro = UI.Caption("Live view of programs using TCP/UDP endpoints outside loopback, ordered by live traffic. Choose Allowed, Block outbound, Block inbound or Block both per program. Blocking creates Windows Firewall block rules for the executable in the chosen direction(s), applies to every running instance, and outbound modes reset existing IPv4 TCP connections so the block takes effect immediately. Live download and upload rates come from TCP connections; UDP traffic is not attributed per program.").Pad(0, 4);

        // ---- Administrator helper strip ------------------------------------
        var adminDot = new Border
        {
            Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = Theme.Muted,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0),
        };
        var adminText = UI.Text("Administrator access is needed to change firewall rules.", 12, FontWeights.Medium, Theme.Ink);
        adminText.TextTrimming = TextTrimming.CharacterEllipsis;
        adminText.ToolTip = "Press Grant access to approve administrator rights once for this session and keep a helper ready for firewall changes and optional Advanced traffic mode.";
        Action<bool>? onAdvancedToggle = null;
        var advancedToggle = UI.Switch("Advanced mode", false, active => onAdvancedToggle?.Invoke(active));
        advancedToggle.Margin = new Thickness(10, 0, 0, 0);
        advancedToggle.VerticalAlignment = VerticalAlignment.Center;
        var grantButton = UI.Button("Grant access", () => { }, icon: "\uE72E");
        grantButton.ToolTip = "Approve administrator rights once for this session so firewall blocking and Advanced mode (TCP + UDP measurement) work without more prompts";
        grantButton.Margin = new Thickness(8, 0, 0, 0);
        var adminGrid = new Grid();
        adminGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        adminGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        adminGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        adminGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        adminGrid.Children.Add(adminDot);
        adminGrid.Children.Add(adminText);
        Grid.SetColumn(adminText, 1);
        Grid.SetColumn(advancedToggle, 2);
        adminGrid.Children.Add(advancedToggle);
        Grid.SetColumn(grantButton, 3);
        adminGrid.Children.Add(grantButton);

        var modeChipText = UI.Text("TCP only", 10.5, FontWeights.SemiBold, Theme.Muted);
        var modeChip = new Border
        {
            Background = Theme.ButtonFill, Padding = new Thickness(8, 2, 8, 2),
            VerticalAlignment = VerticalAlignment.Center, Child = modeChipText,
        }.Radius("Theme.RadiusSmall");
        var modeDetail = UI.Caption("Traffic measurement: TCP connections only.");
        modeDetail.TextTrimming = TextTrimming.CharacterEllipsis;
        modeDetail.Margin = new Thickness(8, 0, 0, 0);
        var modeRow = new Grid { Margin = new Thickness(16, 7, 0, 0) };
        modeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        modeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        modeRow.Children.Add(modeChip);
        Grid.SetColumn(modeDetail, 1);
        modeRow.Children.Add(modeDetail);
        var adminStack = new StackPanel();
        adminStack.Children.Add(adminGrid);
        adminStack.Children.Add(modeRow);
        var adminPanel = new Border
        {
            Background = Theme.Surface2, Padding = new Thickness(12, 8, 12, 8), Margin = new Thickness(0, 8, 0, 0),
            Child = adminStack,
        }.Radius("Theme.RadiusCard");

        // ---- Global blocking toolbar ---------------------------------------
        var blockingChipText = UI.Text("No blocked apps", 11.5, FontWeights.SemiBold, Theme.Muted);
        var blockingChip = new Border
        {
            Background = Theme.ButtonFill, Padding = new Thickness(9, 4, 9, 4),
            VerticalAlignment = VerticalAlignment.Center,
            Child = blockingChipText,
        }.Radius("Theme.RadiusSmall");

        Action<bool>? onBlockingToggle = null;
        var blockingToggle = UI.Switch("Blocking", false, active => onBlockingToggle?.Invoke(active));
        blockingToggle.Margin = new Thickness(10, 0, 0, 0);
        var blockAllButton = UI.DangerButton("Block all connections", () => { }, icon: "\uE72E");
        blockAllButton.ToolTip = "Block every network connection on this computer without exception";
        blockAllButton.Margin = new Thickness(10, 0, 0, 0);
        var actionButtons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        actionButtons.Children.Add(blockingChip);
        actionButtons.Children.Add(blockingToggle);
        actionButtons.Children.Add(blockAllButton);

        var toolbar = new Grid { Margin = new Thickness(0, 10, 0, 0) };
        toolbar.Children.Add(actionButtons);

        // ---- Block-all warning banner --------------------------------------
        var bannerText = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 12, 0) };
        bannerText.Children.Add(UI.Text("All network connections are blocked", 13, FontWeights.SemiBold, Theme.Danger));
        bannerText.Children.Add(UI.Caption("Every program is blocked by Windows Firewall, including system services. Per-program switches are locked until you press Allow all connections."));
        var allowAllButton = UI.Button("Allow all connections", () => { }, primary: true, icon: "\uE785");
        var bannerGrid = new Grid();
        bannerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bannerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        bannerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bannerGrid.Children.Add(UI.Icon("\uE72E", 18, Theme.Danger));
        Grid.SetColumn(bannerText, 1);
        bannerGrid.Children.Add(bannerText);
        Grid.SetColumn(allowAllButton, 2);
        bannerGrid.Children.Add(allowAllButton);
        var blockAllBanner = new Border
        {
            Background = Theme.DangerSoft, Padding = new Thickness(12, 10, 12, 10), Margin = new Thickness(0, 10, 0, 0),
            Visibility = Visibility.Collapsed, Child = bannerGrid,
        }.Radius("Theme.RadiusCard");

        // ---- Status line ----------------------------------------------------
        var status = new TextBlock
        {
            FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0),
            Visibility = Visibility.Collapsed,
        };
        status.SetResourceReference(TextBlock.FontFamilyProperty, "Theme.Font");

        // ---- List header ----------------------------------------------------
        var listHeader = new Grid { Margin = new Thickness(12, 12, 12, 6) };
        listHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(38) });
        listHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.15, GridUnitType.Star) });
        listHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.35, GridUnitType.Star) });
        listHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(FirewallColumnWidth) });
        var programHeader = UI.Text("PROGRAM", 10.5, FontWeights.SemiBold, Theme.Muted);
        programHeader.Margin = new Thickness(10, 0, 0, 0);
        var connectionHeader = UI.Text("CONNECTIONS & TRAFFIC", 10.5, FontWeights.SemiBold, Theme.Muted);
        connectionHeader.Margin = new Thickness(10, 0, 0, 0);
        var firewallHeader = UI.Text("FIREWALL", 10.5, FontWeights.SemiBold, Theme.Muted);
        firewallHeader.HorizontalAlignment = HorizontalAlignment.Center;
        Grid.SetColumn(programHeader, 1);
        Grid.SetColumn(connectionHeader, 2);
        Grid.SetColumn(firewallHeader, 3);
        listHeader.Children.Add(programHeader);
        listHeader.Children.Add(connectionHeader);
        listHeader.Children.Add(firewallHeader);

        var listPanel = new StackPanel();
        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            CanContentScroll = false,
            VerticalAlignment = VerticalAlignment.Stretch,
            Content = listPanel,
        };

        // A star-sized last row lets the list use the remaining window height and scroll inside it.
        var root = new Grid();
        for (var row = 0; row < 8; row++)
            root.RowDefinitions.Add(row == 7
                ? new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }
                : new RowDefinition { Height = GridLength.Auto });
        var bodyRows = new UIElement[]
        {
            summaryRow, intro, adminPanel, toolbar, blockAllBanner, status, listHeader, scroll,
        };
        for (var row = 0; row < bodyRows.Length; row++)
        {
            Grid.SetRow(bodyRows[row], row);
            root.Children.Add(bodyRows[row]);
        }
        window.Body = root;

        bool AdminReady() => FirewallClient.Connected;

        void SetStatus(string message, Brush? color = null)
        {
            if (closed) return;
            status.Text = message;
            status.Foreground = color ?? Theme.Muted;
            status.Visibility = string.IsNullOrWhiteSpace(message) ? Visibility.Collapsed : Visibility.Visible;
        }

        void UpdateChrome()
        {
            if (closed) return;
            var connections = all.Sum(p => p.Connections.Count);
            var blockedCount = all.Count(p => p.CanBlock && blocked.Contains(p.Path));
            summary.Text = $"{all.Count} program{(all.Count == 1 ? "" : "s")}  ·  {connections} connection{(connections == 1 ? "" : "s")}  ·  {blockedCount} blocked";
            updated.Text = lastUpdated == DateTime.MinValue
                ? "Scanning..."
                : $"Updated {lastUpdated:HH:mm:ss}  ·  live traffic order  ·  every 2 seconds";

            var ready = AdminReady();
            var waiting = granting || FirewallClient.WarmingUp;
            adminDot.Background = ready ? Theme.Ok : waiting ? Theme.Muted : Theme.Danger;
            adminText.Text = ready
                ? "Administrator ready — firewall changes apply immediately without more prompts."
                : waiting
                    ? "Waiting for administrator approval..."
                    : string.IsNullOrWhiteSpace(FirewallClient.LastError)
                        ? "Administrator access is needed to change firewall rules."
                        : FirewallClient.LastError;
            adminText.Foreground = ready ? Theme.Ink : Theme.Muted;
            grantButton.Visibility = ready ? Visibility.Collapsed : Visibility.Visible;
            grantButton.IsEnabled = !waiting && !busy && !advancedBusy;

            blockingChipText.Text = blockedCount == 0
                ? "No blocked apps"
                : blockingEnabled
                    ? $"Blocking active · {blockedCount}"
                    : $"Blocking paused · {blockedCount}";
            blockingChip.Background = blockedCount > 0 && blockingEnabled ? Theme.DangerSoft : Theme.ButtonFill;
            blockingChipText.Foreground = blockedCount > 0 && blockingEnabled ? Theme.Danger : Theme.Muted;
            blockingChip.Visibility = blockedCount > 0 ? Visibility.Visible : Visibility.Collapsed;

            blockingToggle.IsChecked = blockingEnabled;
            blockingToggle.IsEnabled = blockedCount > 0 && !busy && !allBlocked;
            blockingToggle.ToolTip = allBlocked
                ? "Allow all connections first to change per-program blocking"
                : blockedCount == 0
                    ? "Block at least one program to use this switch"
                    : blockingEnabled
                        ? "Turn off to pause every blocked program without deleting its rules"
                        : "Turn on to enforce every blocked program's rules again";

            blockAllButton.Visibility = allBlocked ? Visibility.Collapsed : Visibility.Visible;
            blockAllButton.IsEnabled = !busy && !waiting;
            blockAllBanner.Visibility = allBlocked ? Visibility.Visible : Visibility.Collapsed;
            allowAllButton.IsEnabled = !busy;

            var advancedOn = NetworkEtwClient.Enabled;
            var allTraffic = NetworkProcessMonitor.Mode == NetworkTrafficMode.AllTraffic;
            if (!advancedBusy && !waiting)
            {
                if (lastAdvancedOn && !advancedOn && !string.IsNullOrWhiteSpace(NetworkEtwClient.LastError))
                    SetStatus(NetworkEtwClient.LastError, Theme.Danger);
                lastAdvancedOn = advancedOn;
                advancedWanted = advancedOn;
            }
            var switchOn = advancedBusy || granting ? advancedWanted : advancedOn;
            var stopping = advancedBusy && !advancedWanted;
            var pendingStart = !allTraffic && !stopping &&
                (advancedOn || ((advancedBusy || granting) && advancedWanted));
            var waitingForApproval = granting && advancedWanted;
            advancedToggle.IsChecked = switchOn;
            advancedToggle.IsEnabled = !waiting && !busy && !advancedBusy;
            advancedToggle.ToolTip = advancedBusy
                ? switchOn ? "Turning off advanced traffic measurement..." : "Starting advanced traffic measurement..."
                : advancedOn
                    ? "Turn off to return to TCP-only measurement. Advanced mode uses an elevated ETW session to measure TCP and UDP for every program."
                    : ready
                        ? "Turn on to measure TCP and UDP traffic for every program using an elevated ETW session."
                        : "Turn on to approve administrator access once and measure TCP and UDP traffic for every program.";

            var modeText = stopping
                ? "Stopping..."
                : pendingStart
                    ? "Starting..."
                    : allTraffic
                        ? "All traffic (TCP + UDP)"
                        : "TCP only";
            modeChipText.Text = modeText;
            modeChipText.Foreground = allTraffic ? Theme.Accent : Theme.Muted;
            modeChip.Background = allTraffic ? Theme.AccentSoft : Theme.ButtonFill;
            modeChip.ToolTip = allTraffic
                ? "Advanced mode is active: live per-program rates include TCP and UDP traffic measured by an elevated ETW session."
                : pendingStart && waitingForApproval
                    ? "Waiting for administrator approval to start advanced TCP + UDP traffic measurement."
                    : pendingStart
                        ? "Starting advanced TCP + UDP traffic measurement..."
                        : "Live per-program rates come from TCP connections only. Turn on Advanced mode to include UDP traffic.";
            modeDetail.Text = allTraffic
                ? "Advanced mode: live rates include TCP and UDP traffic for every program (elevated ETW)."
                : pendingStart && waitingForApproval
                    ? "Waiting for administrator approval to start advanced TCP + UDP traffic measurement..."
                    : pendingStart
                        ? "Starting advanced TCP + UDP traffic measurement..."
                        : "Traffic measurement: TCP connections only. Turn on Advanced mode to include UDP.";
            intro.Text = allTraffic
                ? "Live view of programs using TCP/UDP endpoints outside loopback, ordered by live traffic. Choose Allowed, Block outbound, Block inbound or Block both per program. Blocking creates Windows Firewall block rules for the executable in the chosen direction(s), applies to every running instance, and outbound modes reset existing IPv4 TCP connections so the block takes effect immediately. Live download and upload rates include both TCP and UDP traffic (Advanced mode, elevated ETW)."
                : "Live view of programs using TCP/UDP endpoints outside loopback, ordered by live traffic. Choose Allowed, Block outbound, Block inbound or Block both per program. Blocking creates Windows Firewall block rules for the executable in the chosen direction(s), applies to every running instance, and outbound modes reset existing IPv4 TCP connections so the block takes effect immediately. Live download and upload rates come from TCP connections; UDP traffic is not attributed per program. Turn on Advanced mode (administrator approval needed) to measure TCP + UDP for every program.";
        }

        string DescribeCounts(NetworkProgramInfo program)
        {
            if (program.Connections.Count == 0) return "No current connections";
            var parts = new List<string>();
            if (program.TcpCount > 0)
                parts.Add(program.EstablishedCount > 0
                    ? $"{program.TcpCount} TCP ({program.EstablishedCount} active)"
                    : $"{program.TcpCount} TCP");
            if (program.UdpCount > 0) parts.Add($"{program.UdpCount} UDP");
            if (program.ProcessIds.Count > 0)
            {
                var shown = string.Join(", ", program.ProcessIds.Take(3));
                parts.Add(program.ProcessIds.Count <= 3
                    ? $"PID {shown}"
                    : $"PIDs {shown} +{program.ProcessIds.Count - 3}");
            }
            return string.Join("  ·  ", parts);
        }

        string DescribeEndpoints(NetworkProgramInfo program)
        {
            if (program.Connections.Count == 0) return "";
            var items = new List<string>();
            foreach (var connection in program.Connections)
            {
                var item = !connection.IsTcp
                    ? $"UDP {connection.LocalDisplay}"
                    : connection.State == "Listen"
                        ? $"Listen {connection.LocalDisplay}"
                        : connection.RemoteDisplay;
                if (!items.Contains(item, StringComparer.OrdinalIgnoreCase)) items.Add(item);
            }
            const int limit = 3;
            var text = string.Join("  ·  ", items.Take(limit));
            if (items.Count > limit) text += $"  +{items.Count - limit} more";
            return text;
        }

        string EndpointTooltip(NetworkProgramInfo program)
        {
            if (program.Connections.Count == 0) return "";
            return string.Join("\n", program.Connections.Take(30).Select(c =>
                $"{c.Protocol} {c.State}  {c.LocalDisplay} -> {c.RemoteDisplay}  (PID {c.ProcessId})"));
        }

        BlockMode ModeOf(NetworkProgramInfo program)
        {
            if (!program.CanBlock || string.IsNullOrWhiteSpace(program.Path)) return BlockMode.Allowed;
            if (modes.TryGetValue(program.Path, out var mode)) return mode;
            return blocked.Contains(program.Path) ? BlockMode.Both : BlockMode.Allowed;
        }

        static string ModeLabel(BlockMode mode) => mode switch
        {
            BlockMode.Outbound => "Outbound blocked",
            BlockMode.Inbound => "Inbound blocked",
            BlockMode.Both => "Blocked",
            _ => "Allowed",
        };

        void CopyModes(IEnumerable<KeyValuePair<string, BlockMode>> source)
        {
            modes.Clear();
            foreach (var pair in source)
                if (!string.IsNullOrWhiteSpace(pair.Key)) modes[pair.Key] = pair.Value;
        }

        Border EmptyCard(string message)
        {
            var text = UI.Text(message, 12.5, color: Theme.Muted, wrap: true);
            text.HorizontalAlignment = HorizontalAlignment.Center;
            return new Border
            {
                Background = Theme.Surface2,
                Padding = new Thickness(16, 22, 16, 22),
                Child = text,
            }.Radius("Theme.RadiusCard");
        }

        Border BuildRow(NetworkProgramInfo program, out TextBlock downText, out TextBlock upText)
        {
            var mode = ModeOf(program);
            var isBlocked = mode != BlockMode.Allowed;
            var activeBlock = isBlocked && blockingEnabled;
            var iconSource = ProgramIcon.Get(program.Path, 40);
            FrameworkElement tileChild;
            if (iconSource is not null)
            {
                var image = new Image
                {
                    Source = iconSource, Width = 28, Height = 28, Stretch = Stretch.Uniform,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                };
                RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
                tileChild = image;
            }
            else
            {
                var glyph = UI.Icon(isBlocked ? "\uE72E" : "\uE774", 16, activeBlock ? Theme.Danger : Theme.Accent);
                glyph.HorizontalAlignment = HorizontalAlignment.Center;
                glyph.VerticalAlignment = VerticalAlignment.Center;
                tileChild = glyph;
            }
            var tile = new Border
            {
                Width = 38, Height = 38, Background = activeBlock ? Theme.Surface : Theme.Field,
                VerticalAlignment = VerticalAlignment.Center, Child = tileChild,
            }.Radius("Theme.RadiusMedium");

            var nameRow = new Grid();
            nameRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            nameRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var nameText = UI.Text(program.Name, 13.5, FontWeights.SemiBold, Theme.Ink);
            nameText.TextTrimming = TextTrimming.CharacterEllipsis;
            nameRow.Children.Add(nameText);
            if (isBlocked)
            {
                var badge = new Border
                {
                    Background = activeBlock ? Theme.DangerSoft : Theme.ButtonFill,
                    Padding = new Thickness(7, 1, 7, 1),
                    Margin = new Thickness(8, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = UI.Text(activeBlock ? ModeLabel(mode) : "Paused", 10.5, FontWeights.SemiBold, activeBlock ? Theme.Danger : Theme.Muted),
                    ToolTip = activeBlock ? ModeLabel(mode) : $"{ModeLabel(mode)} · rules paused",
                }.Radius("Theme.RadiusSmall");
                Grid.SetColumn(badge, 1);
                nameRow.Children.Add(badge);
            }

            var pathText = UI.Text(
                string.IsNullOrWhiteSpace(program.Path) ? "Executable path unavailable (protected process)" : program.Path,
                10.5, color: Theme.Muted);
            pathText.TextTrimming = TextTrimming.CharacterEllipsis;
            pathText.ToolTip = string.IsNullOrWhiteSpace(program.Path) ? null : program.Path;
            pathText.Margin = new Thickness(0, 2, 0, 0);

            var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 10, 0) };
            info.Children.Add(nameRow);
            info.Children.Add(pathText);

            var activity = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 10, 0) };
            activity.Children.Add(UI.Text(DescribeCounts(program), 11.5, color: Theme.Muted));
            var endpoints = DescribeEndpoints(program);
            if (!string.IsNullOrEmpty(endpoints))
            {
                var endpointText = UI.Text(endpoints, 11.5, FontWeights.Medium, Theme.Ink);
                endpointText.TextTrimming = TextTrimming.CharacterEllipsis;
                endpointText.Margin = new Thickness(0, 3, 0, 0);
                endpointText.ToolTip = EndpointTooltip(program);
                activity.Children.Add(endpointText);
            }
            else if (isBlocked)
            {
                var none = UI.Caption(activeBlock
                    ? "No live endpoints now; the Windows Firewall block stays in place."
                    : "No live endpoints now; block rules are paused.");
                none.Margin = new Thickness(0, 2, 0, 0);
                activity.Children.Add(none);
            }

            // Live per-program rates measured from TCP extended statistics; UDP is only in adapter totals.
            downText = UI.Text("—", 11.5, FontWeights.SemiBold, Theme.Muted);
            upText = UI.Text("—", 11.5, FontWeights.SemiBold, Theme.Muted);
            var rateRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            rateRow.Children.Add(UI.Icon("\uE896", 10.5, Theme.Muted));
            downText.Margin = new Thickness(4, 0, 12, 0);
            rateRow.Children.Add(downText);
            rateRow.Children.Add(UI.Icon("\uE898", 10.5, Theme.Muted));
            upText.Margin = new Thickness(4, 0, 0, 0);
            rateRow.Children.Add(upText);
            rateRow.ToolTip = NetworkProcessMonitor.Mode == NetworkTrafficMode.AllTraffic
                ? "Live download and upload for this program (TCP + UDP, advanced mode)."
                : "Live download and upload for this program (TCP connections only; turn on Advanced mode for UDP).";
            activity.Children.Add(rateRow);

            var action = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            if (program.CanBlock)
            {
                var options = new (BlockMode Value, string Title)[]
                {
                    (BlockMode.Allowed, "Allowed"),
                    (BlockMode.Outbound, "Block outbound"),
                    (BlockMode.Inbound, "Block inbound"),
                    (BlockMode.Both, "Block both"),
                };
                var picker = UI.Picker(options, mode, next =>
                    window.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
                    {
                        _ = SetModeAsync(program, next);
                    })));
                picker.MinWidth = 126;
                picker.Width = 132;
                picker.FontSize = 11.5;
                picker.HorizontalAlignment = HorizontalAlignment.Center;
                picker.IsEnabled = !busy && !allBlocked;
                picker.ToolTip = allBlocked
                    ? "Allow all connections first to change per-program blocking"
                    : "Allowed: no Adawat block rules. Block outbound: stops traffic this program sends and resets its existing IPv4 TCP connections. Block inbound: stops other computers opening new connections to it. Block both: outbound and inbound rules. Applies to every running instance.";
                action.Children.Add(picker);
                var note = UI.Caption(mode == BlockMode.Allowed
                    ? allBlocked
                        ? "Blocked by Block all"
                        : program.HasActiveConnection ? "Active connection" : "Allowed"
                    : activeBlock
                        ? mode switch
                        {
                            BlockMode.Outbound => "Outbound rules active",
                            BlockMode.Inbound => "Inbound rules active",
                            _ => "Rules active",
                        }
                        : "Rules paused");
                note.HorizontalAlignment = HorizontalAlignment.Center;
                note.Margin = new Thickness(0, 3, 0, 0);
                action.Children.Add(note);
            }
            else
            {
                var unavailable = UI.Caption("Unavailable");
                unavailable.HorizontalAlignment = HorizontalAlignment.Center;
                unavailable.ToolTip = "Windows did not provide this process's executable path, so it cannot be blocked by program.";
                action.Children.Add(unavailable);
            }

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(38) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.15, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.35, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(FirewallColumnWidth) });
            grid.Children.Add(tile);
            Grid.SetColumn(info, 1);
            grid.Children.Add(info);
            Grid.SetColumn(activity, 2);
            grid.Children.Add(activity);
            Grid.SetColumn(action, 3);
            grid.Children.Add(action);

            return new Border
            {
                Background = activeBlock ? Theme.DangerSoft : Theme.Surface2,
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 6),
                Child = grid,
            }.Radius("Theme.RadiusCard");
        }

        string Signature() =>
            $"{busy}\n{granting}\n{blockingEnabled}\n{allBlocked}\n{readable}\n{NetworkProcessMonitor.Mode}\n{NetworkEtwClient.Enabled}\n" +
            string.Join("\n", all.Select(p => $"{p.Path}|{p.Name}|{string.Join(",", p.ProcessIds)}|" +
                string.Join(";", p.Connections.Select(c => $"{c.Protocol},{c.LocalAddress},{c.LocalPort},{c.RemoteAddress},{c.RemotePort},{c.State},{c.ProcessId}")))) +
            "\n" + string.Join("\n", modes.OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase).Select(p => $"{p.Key}={p.Value}")) +
            "\n" + string.Join("\n", blocked.OrderBy(p => p, StringComparer.OrdinalIgnoreCase));

        string RowKey(NetworkProgramInfo program) => string.IsNullOrWhiteSpace(program.Path)
            ? "pid:" + (program.ProcessIds.Count > 0 ? program.ProcessIds[0].ToString() : "?")
            : program.Path;

        double RateTotal(NetworkProgramInfo program) =>
            !string.IsNullOrWhiteSpace(program.Path) && rates.TryGetValue(program.Path, out var rate) ? rate.Total : 0;

        IEnumerable<NetworkProgramInfo> SortPrograms() => all
            .OrderByDescending(RateTotal)
            .ThenByDescending(p => !string.IsNullOrWhiteSpace(p.Path) && rates.TryGetValue(p.Path, out var rate) ? rate.Down : 0)
            .ThenByDescending(p => p.HasActiveConnection)
            .ThenByDescending(p => p.CanBlock && blocked.Contains(p.Path))
            .ThenByDescending(p => p.Connections.Count)
            .ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase);

        void SetRateText(NetworkProgramInfo program, TextBlock down, TextBlock up)
        {
            var settings = Settings.Current;
            if (!string.IsNullOrWhiteSpace(program.Path) && rates.TryGetValue(program.Path, out var rate))
            {
                down.Text = NetworkFormat.Rate(rate.Down, settings.TaskbarRateUnit, settings.TaskbarByteBase);
                up.Text = NetworkFormat.Rate(rate.Up, settings.TaskbarRateUnit, settings.TaskbarByteBase);
                down.Foreground = rate.Down > 0 ? Theme.Accent : Theme.Muted;
                up.Foreground = rate.Up > 0 ? Theme.Accent2 : Theme.Muted;
                return;
            }
            var measured = NetworkProcessMonitor.IsReady && !string.IsNullOrWhiteSpace(program.Path);
            var zero = measured ? NetworkFormat.Rate(0, settings.TaskbarRateUnit, settings.TaskbarByteBase) : "—";
            down.Text = zero;
            up.Text = zero;
            down.Foreground = Theme.Muted;
            up.Foreground = Theme.Muted;
        }

        void UpdateRates()
        {
            if (closed) return;
            foreach (var (program, down, up) in rateRows) SetRateText(program, down, up);
            var visible = all.Count(p => p.Connections.Count > 0 || (p.CanBlock && blocked.Contains(p.Path)));
            if (visible == 0) return;
            var desired = SortPrograms().Select(RowKey).ToList();
            if (desired.SequenceEqual(order, StringComparer.OrdinalIgnoreCase)) return;
            var offset = scroll.VerticalOffset;
            listPanel.Children.Clear();
            foreach (var key in desired)
                if (rows.TryGetValue(key, out var row)) listPanel.Children.Add(row);
            order.Clear();
            order.AddRange(desired);
            if (offset > 0)
            {
                window.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
                {
                    if (!closed) scroll.ScrollToVerticalOffset(offset);
                }));
            }
        }

        void Rebuild(bool force = false)
        {
            if (closed) return;
            var signature = Signature();
            if (!force && signature == lastSignature) return;
            lastSignature = signature;
            var offset = scroll.VerticalOffset;
            listPanel.Children.Clear();
            rows.Clear();
            rateRows.Clear();
            order.Clear();

            var visible = SortPrograms().ToList();
            if (visible.Count == 0)
            {
                listPanel.Children.Add(EmptyCard("No programs have network connections right now."));
            }
            else
            {
                foreach (var program in visible)
                {
                    var row = BuildRow(program, out var down, out var up);
                    rows[RowKey(program)] = row;
                    rateRows.Add((program, down, up));
                    order.Add(RowKey(program));
                    SetRateText(program, down, up);
                    listPanel.Children.Add(row);
                }
            }

            if (offset > 0)
            {
                window.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
                {
                    if (!closed) scroll.ScrollToVerticalOffset(offset);
                }));
            }
        }

        void ApplyState(FirewallResponse result)
        {
            stateVersion++;
            blocked = new HashSet<string>(result.BlockedPaths, StringComparer.OrdinalIgnoreCase);
            CopyModes(result.BlockModes);
            blockingEnabled = result.BlockingEnabled;
            allBlocked = result.AllBlocked;
            all = all
                .Where(p => p.Connections.Count > 0 || (p.CanBlock && blocked.Contains(p.Path)))
                .ToList();
            all = NetworkProgramScanner.MergeBlocked(all, blocked).ToList();
        }

        async Task LoadAsync(bool manual)
        {
            if (scanning || closed) return;
            scanning = true;
            var version = stateVersion;
            if (manual && !busy) SetStatus("Refreshing network programs...", null);
            try
            {
                var snapshot = await Task.Run(() =>
                {
                    NetworkProcessMonitor.Sample();
                    var programs = NetworkProgramScanner.Snapshot();
                    var state = FirewallManager.ReadState();
                    var live = NetworkProcessMonitor.AllPrograms();
                    return (programs, state, live);
                });
                if (closed) return;
                var stateApplied = version == stateVersion;
                if (stateApplied)
                {
                    readable = snapshot.state.Readable;
                    if (readable)
                    {
                        blocked = new HashSet<string>(snapshot.state.BlockedPaths, StringComparer.OrdinalIgnoreCase);
                        CopyModes(snapshot.state.BlockModes);
                        blockingEnabled = snapshot.state.BlockingEnabled;
                        allBlocked = snapshot.state.AllBlocked;
                    }
                }
                all = NetworkProgramScanner.MergeBlocked(snapshot.programs, blocked).ToList();
                rates.Clear();
                foreach (var rate in snapshot.live)
                    if (!string.IsNullOrWhiteSpace(rate.Path)) rates[rate.Path] = rate;
                lastUpdated = DateTime.Now;
                if (stateApplied && !snapshot.state.Readable && !busy)
                    SetStatus("Could not read current Windows Firewall rules; block state may be incomplete.", Theme.Danger);
                else if (stateApplied && manual && readable && !busy)
                    SetStatus("", null);

                UpdateChrome();
                Rebuild();
                UpdateRates();
            }
            catch (Exception e)
            {
                if (!closed) SetStatus($"Could not read network connections: {e.Message}", Theme.Danger);
            }
            finally { scanning = false; }
        }

        async Task<bool> GrantAsync(bool advanced = false)
        {
            if (closed) return false;
            if (FirewallClient.Connected)
            {
                UpdateChrome();
                return true;
            }
            if (granting) return false;
            granting = true;
            SetStatus(advanced
                ? "Waiting for administrator approval to start Advanced mode..."
                : "Waiting for administrator approval...", null);
            UpdateChrome();
            var ok = false;
            var failure = "";
            try
            {
                ok = await FirewallClient.WarmUpAsync(interactive: true);
            }
            catch (Exception e)
            {
                failure = e.Message;
            }
            if (closed)
            {
                granting = false;
                return false;
            }
            granting = false;
            if (ok)
            {
                if (!advanced)
                    SetStatus("Administrator helper connected. Firewall changes are ready.", Theme.Ok);
            }
            else
            {
                SetStatus(
                    !string.IsNullOrWhiteSpace(failure)
                        ? failure
                        : string.IsNullOrWhiteSpace(FirewallClient.LastError)
                            ? "Administrator access was not granted."
                            : FirewallClient.LastError,
                    Theme.Danger);
            }
            UpdateChrome();
            Rebuild(force: true);
            return ok;
        }

        async Task SetAdvancedAsync(bool active)
        {
            if (closed) return;
            if (advancedBusy || granting || FirewallClient.WarmingUp)
            {
                UpdateChrome();
                return;
            }
            advancedWanted = active;
            if (!active)
            {
                advancedBusy = true;
                SetStatus("Turning off Advanced mode: returning to TCP-only measurement...", null);
                UpdateChrome();
                Rebuild(force: true);
                try
                {
                    await NetworkEtwClient.DisableAsync();
                }
                catch (Exception e)
                {
                    Log.Write($"advanced mode: disable failed: {e.Message}");
                }
                if (closed)
                {
                    advancedBusy = false;
                    return;
                }
                advancedBusy = false;
                advancedWanted = false;
                lastAdvancedOn = NetworkEtwClient.Enabled;
                SetStatus("Advanced mode off: measuring TCP connections only.", Theme.Muted);
                UpdateChrome();
                Rebuild(force: true);
                _ = LoadAsync(false);
                return;
            }

            if (!AdminReady())
            {
                var granted = await GrantAsync(advanced: true);
                if (closed) return;
                if (!granted)
                {
                    advancedWanted = false;
                    UpdateChrome();
                    Rebuild(force: true);
                    return;
                }
            }

            advancedBusy = true;
            advancedWanted = true;
            SetStatus("Starting Advanced mode: measuring TCP and UDP traffic for every program...", null);
            UpdateChrome();
            Rebuild(force: true);
            var started = false;
            string failure = "";
            try
            {
                started = await NetworkEtwClient.EnableAsync();
            }
            catch (Exception e)
            {
                failure = e.Message;
            }
            if (closed)
            {
                advancedBusy = false;
                return;
            }
            advancedBusy = false;
            if (started)
            {
                advancedWanted = true;
                lastAdvancedOn = true;
                SetStatus("Advanced mode on: measuring TCP and UDP traffic for every program.", Theme.Ok);
            }
            else
            {
                advancedWanted = false;
                var error = !string.IsNullOrWhiteSpace(failure) ? failure : NetworkEtwClient.LastError;
                SetStatus(string.IsNullOrWhiteSpace(error) ? "Could not start Advanced mode." : error, Theme.Danger);
            }
            UpdateChrome();
            Rebuild(force: true);
            if (started) _ = LoadAsync(false);
        }

        async Task ApplyGlobalAsync(string action)
        {
            if (busy || closed) return;
            if (!AdminReady())
            {
                var waiting = granting || FirewallClient.WarmingUp;
                SetStatus(waiting
                    ? "Waiting for administrator approval..."
                    : "Administrator access is needed. Press Grant access above.",
                    waiting ? Theme.Muted : Theme.Danger);
                UpdateChrome();
                return;
            }
            busy = true;
            var pending = action switch
            {
                "pause" => "Pausing blocking for blocked programs...",
                "resume" => "Resuming blocking for blocked programs...",
                "block-all" => "Blocking all network connections...",
                "unblock-all" => "Allowing all network connections again...",
                _ => "Updating Windows Firewall rules...",
            };
            SetStatus(pending, null);
            UpdateChrome();
            Rebuild(force: true);

            FirewallResponse result;
            try
            {
                result = await FirewallClient.ApplyAsync(new FirewallRequest { Action = action });
            }
            catch (Exception e)
            {
                result = new FirewallResponse { Success = false, Message = e.Message };
            }
            if (closed) return;

            busy = false;
            if (result.Success) ApplyState(result);
            SetStatus(result.Message, result.Success ? Theme.Ok : Theme.Danger);
            UpdateChrome();
            Rebuild(force: true);
            if (result.Success) _ = LoadAsync(false);
        }

        async Task ConfirmBlockAllAsync()
        {
            if (busy || closed) return;
            if (!AdminReady())
            {
                var waiting = granting || FirewallClient.WarmingUp;
                SetStatus(waiting
                    ? "Waiting for administrator approval..."
                    : "Administrator access is needed. Press Grant access above.",
                    waiting ? Theme.Muted : Theme.Danger);
                return;
            }
            var confirmed = ConfirmDialog.Ask(
                window,
                "Block all network connections?",
                "Block every network connection on this computer without exception?\n\nAdawat adds global Windows Firewall block rules in both directions. Every program, browser, game, update and background service loses network access, and existing IPv4 TCP connections are reset.\n\nYou can undo this at any time with Allow all connections.",
                "Block all");
            if (confirmed && !closed) await ApplyGlobalAsync("block-all");
        }

        async Task SetModeAsync(NetworkProgramInfo program, BlockMode next)
        {
            if (closed) return;
            if (busy || allBlocked || !program.CanBlock || string.IsNullOrWhiteSpace(program.Path))
            {
                if (!busy && allBlocked) SetStatus("Allow all connections first to change per-program blocking.", Theme.Danger);
                Rebuild(force: true);
                return;
            }
            var current = ModeOf(program);
            if (next == current) return;
            if (next != BlockMode.Allowed)
            {
                var warning = IsSharedSystemHost(program.Name)
                    ? "\n\nWarning: this executable is shared by core Windows components. Blocking it can disrupt other system or network functions."
                    : "";
                var detail = next switch
                {
                    BlockMode.Outbound =>
                        $"Block outbound traffic for {program.Name}?\n\n{program.Path}\n\nAdawat adds a Windows Firewall outbound block rule for this executable across all network profiles and resets its existing IPv4 TCP connections. This program cannot send traffic to the internet or other computers; incoming connection attempts are not blocked by this direction.{warning}",
                    BlockMode.Inbound =>
                        $"Block inbound traffic for {program.Name}?\n\n{program.Path}\n\nAdawat adds a Windows Firewall inbound block rule for this executable across all network profiles. Other computers cannot open new connections to this program; outbound connections it starts are not blocked by this direction.{warning}",
                    _ =>
                        $"Block internet access for {program.Name}?\n\n{program.Path}\n\nAdawat adds Windows Firewall outbound and inbound block rules for this executable across all network profiles and resets its existing IPv4 TCP connections. Every running instance of this program loses network access.{warning}",
                };
                var title = next switch
                {
                    BlockMode.Outbound => "Block outbound traffic?",
                    BlockMode.Inbound => "Block inbound traffic?",
                    _ => "Block internet access?",
                };
                var confirm = next switch
                {
                    BlockMode.Outbound => "Block outbound",
                    BlockMode.Inbound => "Block inbound",
                    _ => "Block",
                };
                if (!ConfirmDialog.Ask(window, title, detail, confirm) || closed)
                {
                    Rebuild(force: true);
                    return;
                }
            }
            if (!AdminReady())
            {
                var waiting = granting || FirewallClient.WarmingUp;
                SetStatus(waiting
                    ? "Waiting for administrator approval..."
                    : "Administrator access is needed. Press Grant access above.",
                    waiting ? Theme.Muted : Theme.Danger);
                Rebuild(force: true);
                return;
            }

            var action = next switch
            {
                BlockMode.Outbound => "block-out",
                BlockMode.Inbound => "block-in",
                BlockMode.Both => "block",
                _ => "unblock",
            };
            busy = true;
            SetStatus(next == BlockMode.Allowed
                ? $"Unblocking {program.Name}..."
                : $"Updating firewall rules for {program.Name}...", null);
            UpdateChrome();
            Rebuild(force: true);

            FirewallResponse result;
            try
            {
                result = await FirewallClient.ApplyAsync(new FirewallRequest
                {
                    Action = action,
                    Path = program.Path,
                });
            }
            catch (Exception e)
            {
                result = new FirewallResponse { Success = false, Message = e.Message };
            }
            if (closed) return;

            busy = false;
            if (result.Success)
                ApplyState(result);
            SetStatus(result.Message, result.Success ? Theme.Ok : Theme.Danger);
            UpdateChrome();
            Rebuild(force: true);
            if (result.Success) _ = LoadAsync(false);
        }

        window.Leading(UI.Button("Refresh", () => { _ = LoadAsync(true); }, icon: "\uE72C"));
        window.Trailing(UI.Button("Close", window.CloseOnce, primary: true));

        // Wire handlers only after every captured control exists, then start the live refresh.
        onAdvancedToggle = active =>
        {
            if (!closed) _ = SetAdvancedAsync(active);
        };
        onBlockingToggle = active =>
        {
            if (!busy && !closed) _ = ApplyGlobalAsync(active ? "resume" : "pause");
        };
        grantButton.Click += (_, _) => { _ = GrantAsync(); };
        blockAllButton.Click += (_, _) => { _ = ConfirmBlockAllAsync(); };
        allowAllButton.Click += (_, _) => { _ = ApplyGlobalAsync("unblock-all"); };

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        timer.Tick += (_, _) => { _ = LoadAsync(false); };
        timer.Start();
        window.Closed += (_, _) =>
        {
            closed = true;
            timer.Stop();
        };

        UpdateChrome();
        _ = LoadAsync(false);
        return window;
    }

    private static bool IsSharedSystemHost(string name) => name.ToLowerInvariant() switch
    {
        "svchost.exe" or "lsass.exe" or "services.exe" or "wininit.exe" or "csrss.exe" or
        "smss.exe" or "winlogon.exe" or "dwm.exe" or "explorer.exe" or "system" or "registry" => true,
        _ => false,
    };
}
