using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Adawat.Core;
using Adawat.Core.Firewall;

namespace Adawat.App;

/// <summary>
/// Lists the programs that currently own TCP/UDP endpoints and lets the user block or unblock
/// each executable through an Adawat-owned Windows Firewall outbound rule. Listing needs no
/// elevation; changing a rule launches a short-lived elevated helper and asks for approval.
/// </summary>
public static class NetworkProgramsWindow
{
    private static ToolWindow? _open;

    public static void Present()
    {
        if (_open != null) { WindowLifecycle.ActivateIfOpen(_open); return; }
        _open = Make();
        _open.Closed += (_, _) => _open = null;
        _open.Present();
    }

    public static ToolWindow Make()
    {
        var window = new ToolWindow("Network Programs", 820);
        var all = new List<NetworkProgramInfo>();
        var blocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var filter = "";
        var busy = false;
        var scanning = false;
        var closed = false;
        var lastUpdated = DateTime.MinValue;
        var lastSignature = "";

        var summary = UI.Text("Scanning network connections...", 13.5, FontWeights.SemiBold, Theme.Ink);
        var updated = UI.Caption("Starting...");
        updated.HorizontalAlignment = HorizontalAlignment.Right;
        updated.VerticalAlignment = VerticalAlignment.Center;

        var summaryRow = new Grid();
        summaryRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        summaryRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        summaryRow.Children.Add(summary);
        Grid.SetColumn(updated, 1);
        summaryRow.Children.Add(updated);

        var intro = UI.Caption("TCP and UDP endpoints, excluding loopback. Block Internet adds an outbound block rule in Windows Firewall for the executable (all profiles, every running instance). Administrator approval is required for changes; listing needs none.").Pad(0, 6);

        var filterIcon = UI.Icon("\uE721", 12, Theme.Muted);
        filterIcon.Margin = new Thickness(0, 0, 6, 0);
        var filterBox = new TextBox
        {
            Width = 280,
            Height = 30,
            FontSize = 12.5,
            FontFamily = Theme.Font,
            Padding = new Thickness(8, 2, 8, 2),
            VerticalContentAlignment = VerticalAlignment.Center,
        };
        filterBox.SetResourceReference(TextBox.BackgroundProperty, "Theme.Field");
        filterBox.SetResourceReference(TextBox.ForegroundProperty, "Theme.Ink");
        filterBox.SetResourceReference(TextBox.BorderBrushProperty, "Theme.LineStrong");
        var filterHint = UI.Caption("Filter by program, PID, address, or port").Pad(0, 0);
        filterHint.Margin = new Thickness(8, 0, 0, 0);
        var filterRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        filterRow.Children.Add(filterIcon);
        filterRow.Children.Add(filterBox);
        filterRow.Children.Add(filterHint);

        var status = new TextBlock
        {
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 8, 0, 0),
            Visibility = Visibility.Collapsed,
        };
        status.SetResourceReference(TextBlock.FontFamilyProperty, "Theme.Font");

        var listPanel = new StackPanel();
        var scroll = new ScrollViewer
        {
            MaxHeight = 420,
            Margin = new Thickness(0, 10, 0, 0),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            CanContentScroll = false,
            Content = listPanel,
        };

        var root = new StackPanel();
        root.Children.Add(summaryRow);
        root.Children.Add(intro);
        root.Children.Add(filterRow);
        root.Children.Add(status);
        root.Children.Add(scroll);
        window.Body = root;

        void SetStatus(string message, Brush? color = null)
        {
            if (closed) return;
            status.Text = message;
            status.Foreground = color ?? Theme.Muted;
            status.Visibility = string.IsNullOrWhiteSpace(message) ? Visibility.Collapsed : Visibility.Visible;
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
            const int limit = 4;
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

        Border BuildRow(NetworkProgramInfo program)
        {
            var isBlocked = program.CanBlock && blocked.Contains(program.Path);
            var tile = new Border
            {
                Width = 34,
                Height = 34,
                Background = isBlocked ? Theme.DangerSoft : Theme.AccentSoft,
                VerticalAlignment = VerticalAlignment.Center,
                Child = UI.Icon(isBlocked ? "\uE72E" : "\uE774", 15, isBlocked ? Theme.Danger : Theme.Accent),
            }.Radius("Theme.RadiusMedium");
            ((FrameworkElement)tile.Child).HorizontalAlignment = HorizontalAlignment.Center;
            ((FrameworkElement)tile.Child).VerticalAlignment = VerticalAlignment.Center;

            var nameRow = new StackPanel { Orientation = Orientation.Horizontal };
            nameRow.Children.Add(UI.Text(program.Name, 13.5, FontWeights.SemiBold, Theme.Ink));
            if (isBlocked)
            {
                var badge = new Border
                {
                    Background = Theme.DangerSoft,
                    Padding = new Thickness(7, 1, 7, 1),
                    Margin = new Thickness(8, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = UI.Text("Blocked", 10.5, FontWeights.SemiBold, Theme.Danger),
                }.Radius("Theme.RadiusSmall");
                nameRow.Children.Add(badge);
            }

            var pathText = UI.Text(
                string.IsNullOrWhiteSpace(program.Path) ? "Executable path unavailable (protected process)" : program.Path,
                10.5, color: Theme.Muted);
            pathText.TextTrimming = TextTrimming.CharacterEllipsis;
            pathText.ToolTip = string.IsNullOrWhiteSpace(program.Path) ? null : program.Path;
            pathText.Margin = new Thickness(0, 2, 0, 0);

            var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 12, 0) };
            info.Children.Add(nameRow);
            info.Children.Add(pathText);

            var counts = UI.Text(DescribeCounts(program), 11.5, color: Theme.Muted);
            counts.Margin = new Thickness(0, 5, 0, 0);
            counts.TextTrimming = TextTrimming.CharacterEllipsis;
            info.Children.Add(counts);

            var endpoints = DescribeEndpoints(program);
            if (!string.IsNullOrEmpty(endpoints))
            {
                var endpointText = UI.Text(endpoints, 11.5, FontWeights.Medium, Theme.Ink);
                endpointText.TextTrimming = TextTrimming.CharacterEllipsis;
                endpointText.Margin = new Thickness(0, 2, 0, 0);
                endpointText.ToolTip = EndpointTooltip(program);
                info.Children.Add(endpointText);
            }
            else if (isBlocked)
            {
                var none = UI.Caption("No live endpoints now; the Windows Firewall block stays in place.");
                none.Margin = new Thickness(0, 2, 0, 0);
                info.Children.Add(none);
            }

            var action = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            if (program.CanBlock)
            {
                var button = isBlocked
                    ? UI.Button("Unblock", () => { _ = ToggleAsync(program); })
                    : UI.Button("Block Internet", () => { _ = ToggleAsync(program); }, icon: "\uE72E");
                button.MinWidth = 118;
                button.HorizontalAlignment = HorizontalAlignment.Right;
                button.IsEnabled = !busy;
                button.ToolTip = isBlocked
                    ? "Remove Adawat's outbound block rule for this executable"
                    : "Add a Windows Firewall outbound block rule for this executable (asks for administrator approval)";
                action.Children.Add(button);
                if (isBlocked)
                {
                    var note = UI.Caption("Firewall rule active");
                    note.HorizontalAlignment = HorizontalAlignment.Center;
                    note.Margin = new Thickness(0, 4, 0, 0);
                    action.Children.Add(note);
                }
            }
            else
            {
                var unavailable = UI.Caption("Unavailable");
                unavailable.HorizontalAlignment = HorizontalAlignment.Center;
                unavailable.ToolTip = "Windows did not provide this process's executable path, so it cannot be blocked by program.";
                action.Children.Add(unavailable);
            }

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.Children.Add(tile);
            Grid.SetColumn(info, 1);
            grid.Children.Add(info);
            Grid.SetColumn(action, 2);
            grid.Children.Add(action);

            return new Border
            {
                Background = Theme.Surface2,
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 8),
                Child = grid,
            }.Radius("Theme.RadiusCard");
        }

        void UpdateSummary()
        {
            var connections = all.Sum(p => p.Connections.Count);
            var blockedCount = all.Count(p => p.CanBlock && blocked.Contains(p.Path));
            summary.Text = $"{all.Count} program{(all.Count == 1 ? "" : "s")}  ·  {connections} connection{(connections == 1 ? "" : "s")}  ·  {blockedCount} blocked";
            updated.Text = lastUpdated == DateTime.MinValue
                ? "Scanning..."
                : $"Updated {lastUpdated:HH:mm:ss}  ·  refreshes every 2 seconds";
        }

        string Signature() =>
            $"{filter}\n{busy}\n" +
            string.Join("\n", all.Select(p => $"{p.Path}|{p.Name}|{string.Join(",", p.ProcessIds)}|" +
                string.Join(";", p.Connections.Select(c => $"{c.Protocol},{c.LocalAddress},{c.LocalPort},{c.RemoteAddress},{c.RemotePort},{c.State},{c.ProcessId}")))) +
            "\n" + string.Join("\n", blocked.OrderBy(p => p, StringComparer.OrdinalIgnoreCase));

        void Rebuild(bool force = false)
        {
            if (closed) return;
            var signature = Signature();
            if (!force && signature == lastSignature) return;
            lastSignature = signature;
            var offset = scroll.VerticalOffset;
            listPanel.Children.Clear();

            var query = filter.Trim();
            var visible = all
                .Where(p => query.Length == 0 || Matches(p, query))
                .OrderByDescending(p => p.EstablishedCount > 0)
                .ThenByDescending(p => p.Connections.Count)
                .ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            if (visible.Count == 0)
                listPanel.Children.Add(EmptyCard(query.Length == 0 ? "No programs have network connections right now." : $"No programs match \"{query}\"."));
            else
                foreach (var program in visible) listPanel.Children.Add(BuildRow(program));

            if (offset > 0)
            {
                window.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
                {
                    if (!closed) scroll.ScrollToVerticalOffset(offset);
                }));
            }
        }

        async Task LoadAsync(bool manual)
        {
            if (scanning || closed) return;
            scanning = true;
            if (manual && !busy) SetStatus("Refreshing network programs...", null);
            try
            {
                var snapshot = await Task.Run(() =>
                {
                    var programs = NetworkProgramScanner.Snapshot();
                    var readable = FirewallManager.TryGetBlockedPaths(out var paths);
                    return (programs, readable, paths);
                });
                if (closed) return;
                if (snapshot.readable) blocked = new HashSet<string>(snapshot.paths, StringComparer.OrdinalIgnoreCase);
                all = NetworkProgramScanner.MergeBlocked(snapshot.programs, blocked).ToList();
                lastUpdated = DateTime.Now;
                if (manual && !busy) SetStatus("", null);
                if (!snapshot.readable && !busy)
                    SetStatus("Could not read current Windows Firewall rules; block state may be incomplete.", Theme.Danger);

                UpdateSummary();
                Rebuild();
            }
            catch (Exception e)
            {
                if (!closed) SetStatus($"Could not read network connections: {e.Message}", Theme.Danger);
            }
            finally { scanning = false; }
        }

        async Task ToggleAsync(NetworkProgramInfo program)
        {
            if (busy || closed || !program.CanBlock) return;
            var isBlocked = blocked.Contains(program.Path);
            if (!isBlocked)
            {
                var warning = IsSharedSystemHost(program.Name)
                    ? "\n\nWarning: this executable is shared by core Windows components. Blocking it can disrupt other system or network functions."
                    : "";
                var confirmed = ConfirmDialog.Ask(
                    window,
                    "Block internet access?",
                    $"Block outbound internet connections for {program.Name}?\n\n{program.Path}\n\nAdawat adds a Windows Firewall outbound block rule for this executable across all network profiles. Every running instance of this program loses internet access.{warning}\n\nAdministrator approval is required.",
                    "Block");
                if (!confirmed || closed) return;
            }

            busy = true;
            SetStatus(
                isBlocked
                    ? $"Removing the firewall rule for {program.Name}..."
                    : $"Waiting for administrator approval to block {program.Name}...",
                null);
            Rebuild();

            FirewallResponse result;
            try
            {
                result = await FirewallClient.ApplyAsync(new FirewallRequest
                {
                    Action = isBlocked ? "unblock" : "block",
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
            {
                blocked = new HashSet<string>(result.BlockedPaths, StringComparer.OrdinalIgnoreCase);
                if (result.Blocked) blocked.Add(program.Path); else blocked.Remove(program.Path);
                // Keep a newly blocked program visible even if it has no live socket anymore.
                if (!all.Any(p => p.CanBlock && string.Equals(p.Path, program.Path, StringComparison.OrdinalIgnoreCase)))
                    all = NetworkProgramScanner.MergeBlocked(all, [program.Path]).ToList();
            }
            SetStatus(result.Message, result.Success ? Theme.Ok : Theme.Danger);
            UpdateSummary();
            Rebuild(force: true);
            if (result.Success) _ = LoadAsync(false);
        }

        filterBox.TextChanged += (_, _) =>
        {
            filter = filterBox.Text ?? "";
            if (scroll.VerticalOffset > 0) scroll.ScrollToTop();
            Rebuild();
        };

        window.Leading(UI.Button("Refresh", () => { _ = LoadAsync(true); }));
        window.Trailing(UI.Button("Close", window.CloseOnce, primary: true));

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        timer.Tick += (_, _) => { _ = LoadAsync(false); };
        timer.Start();
        window.Closed += (_, _) =>
        {
            closed = true;
            timer.Stop();
        };

        UpdateSummary();
        _ = LoadAsync(false);
        return window;
    }

    private static bool Matches(NetworkProgramInfo program, string query)
    {
        if (program.Name.Contains(query, StringComparison.OrdinalIgnoreCase)) return true;
        if (program.Path.Contains(query, StringComparison.OrdinalIgnoreCase)) return true;
        if (program.ProcessIds.Any(pid => pid.ToString().Contains(query, StringComparison.OrdinalIgnoreCase))) return true;
        foreach (var connection in program.Connections)
        {
            if (connection.LocalDisplay.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                connection.RemoteDisplay.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                connection.Protocol.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                connection.State.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                connection.RemoteAddress.Contains(query, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private static bool IsSharedSystemHost(string name) => name.ToLowerInvariant() switch
    {
        "svchost.exe" or "lsass.exe" or "services.exe" or "wininit.exe" or "csrss.exe" or
        "smss.exe" or "winlogon.exe" or "dwm.exe" or "explorer.exe" or "system" or "registry" => true,
        _ => false,
    };
}
