using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Adawat.Core;
using Adawat.Core.SpellCheck;

namespace Adawat.App;

/// <summary>
/// The spell-check dictionary manager: lists the bundled Arabic and English dictionaries, lets the
/// user download SHA-256-verified extra languages from the pinned manifest, import Hunspell
/// .aff/.dic pairs, and remove downloaded or imported dictionaries.
/// </summary>
public static class SpellCheckDictionariesWindow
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
        var settings = Settings.Current;
        var store = SpellCheckRuntime.Store;
        var window = new ToolWindow("Spell-Check Dictionaries", 700);
        window.BodyPadding = new Thickness(14, 10, 14, 10);

        var body = new StackPanel();
        var summary = UI.Caption("");
        var list = new StackPanel();
        var scroll = new ScrollViewer
        {
            Content = list,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            MaxHeight = 400,
            Padding = new Thickness(0, 0, 6, 0),
        };
        var status = UI.Text("", 11.5, FontWeights.Normal, Theme.Muted, wrap: true);
        status.Margin = new Thickness(0, 6, 0, 0);
        var importButton = UI.Button("Import .aff / .dic…", () => { }, icon: "\uE8B5");
        var refreshButton = UI.Button("Refresh", () => { }, icon: "\uE72C");

        var active = new Dictionary<string, ActiveDownload>(StringComparer.OrdinalIgnoreCase);
        var rows = new Dictionary<string, RowUi>(StringComparer.OrdinalIgnoreCase);
        var importing = false;

        void SetStatus(string text, Brush? color = null)
        {
            status.Text = L10n.T(text);
            status.Foreground = color ?? Theme.Muted;
        }

        void RefreshDownloadUi(string id)
        {
            if (!rows.TryGetValue(id, out var ui)) return;
            if (!active.TryGetValue(id, out var run))
            {
                if (ui.Bar != null) ui.Bar.Visibility = Visibility.Collapsed;
                if (ui.Cancel != null) ui.Cancel.Visibility = Visibility.Collapsed;
                if (ui.Download != null) ui.Download.Visibility = Visibility.Visible;
                return;
            }
            if (ui.Download != null) ui.Download.Visibility = Visibility.Collapsed;
            if (ui.Cancel != null) ui.Cancel.Visibility = Visibility.Visible;
            if (ui.Bar != null)
            {
                ui.Bar.Visibility = Visibility.Visible;
                ui.Bar.Value = Math.Clamp(run.Progress * 100, 0, 100);
            }
            if (ui.RowStatus != null)
            {
                ui.RowStatus.Visibility = Visibility.Visible;
                ui.RowStatus.Foreground = Theme.Muted;
                ui.RowStatus.Text = run.Stage == "verify"
                    ? L10n.T("Checking the downloaded files…")
                    : $"{L10n.T("Downloading…")} {run.Progress:P0} · {Format.Bytes(run.Bytes)} {L10n.T("of")} {Format.Bytes(run.Total)}";
            }
        }

        void Fill()
        {
            rows.Clear();
            list.Children.Clear();
            var catalog = store.Catalog();
            foreach (var item in catalog) list.Children.Add(BuildRow(item));
            var installed = catalog.Where(item => item.Installed).ToList();
            long stored = 0;
            foreach (var item in installed) stored += item.SizeBytes;
            summary.Text = $"{installed.Count} {L10n.T("installed")} · {installed.Count(item => item.Bundled)} {L10n.T("bundled")} · {Format.Bytes(stored)} {L10n.T("stored locally")}";
        }

        async Task DownloadPackAsync(SpellPack pack)
        {
            if (active.ContainsKey(pack.Id)) return;
            var run = new ActiveDownload();
            active[pack.Id] = run;
            rows.TryGetValue(pack.Id, out var initialUi);
            if (initialUi?.RowStatus != null) initialUi.RowStatus.Visibility = Visibility.Collapsed;
            RefreshDownloadUi(pack.Id);
            var progress = new Progress<SpellDownloadProgress>(report =>
            {
                if (!active.TryGetValue(pack.Id, out var current) || !ReferenceEquals(current, run)) return;
                current.Progress = report.Progress;
                current.Stage = report.Stage;
                current.Bytes = report.BytesReceived;
                current.Total = report.TotalBytes;
                RefreshDownloadUi(pack.Id);
            });
            try
            {
                await store.DownloadAsync(pack.Id, progress, run.Cts.Token);
                active.Remove(pack.Id);
                settings.SetSpellCheckLanguage(pack.Id, true);
                settings.Save();
                SpellCheckRuntime.NotifyChanged();
                Fill();
                SetStatus($"{pack.DisplayName} {L10n.T("is installed and enabled.")}", Theme.Accent);
            }
            catch (OperationCanceledException)
            {
                active.Remove(pack.Id);
                RefreshDownloadUi(pack.Id);
                SetStatus(L10n.T("Download cancelled."), Theme.Muted);
            }
            catch (Exception ex)
            {
                active.Remove(pack.Id);
                RefreshDownloadUi(pack.Id);
                Log.Write($"spell-check dictionary download failed: {ex}");
                if (rows.TryGetValue(pack.Id, out var ui) && ui.RowStatus != null)
                {
                    ui.RowStatus.Visibility = Visibility.Visible;
                    ui.RowStatus.Foreground = Theme.Danger;
                    ui.RowStatus.Text = ex.Message;
                }
                SetStatus($"{pack.DisplayName}: {ex.Message}", Theme.Danger);
            }
            finally
            {
                run.Cts.Dispose();
            }
        }

        void RemoveItem(SpellDictionaryInfo item)
        {
            if (active.ContainsKey(item.Id)) return;
            if (!ConfirmDialog.Ask(window, L10n.T("Remove Dictionary"),
                string.Format(L10n.T("Remove the {0} dictionary? Its files are deleted from your local Adawat folder. Downloaded dictionaries can be downloaded again later; bundled dictionaries cannot be removed."), item.DisplayName)))
                return;
            if (!store.Remove(item.Id))
            {
                SetStatus(string.Format(L10n.T("Couldn't remove {0}. It may be in use by another window."), item.DisplayName), Theme.Danger);
                return;
            }
            settings.SetSpellCheckLanguage(item.Id, false);
            settings.Save();
            SpellCheckRuntime.NotifyChanged();
            Fill();
            SetStatus($"{item.DisplayName} {L10n.T("was removed.")}", Theme.Muted);
        }

        async Task ImportAsync(string affPath, string dicPath)
        {
            if (importing) return;
            importing = true;
            importButton.IsEnabled = false;
            SetStatus(L10n.T("Validating the dictionary files…"), Theme.Ink);
            try
            {
                var result = await Task.Run(() => store.Import(affPath, dicPath));
                settings.SetSpellCheckLanguage(result.Info.Id, true);
                settings.Save();
                SpellCheckRuntime.NotifyChanged();
                Fill();
                SetStatus($"{L10n.T("Imported")} {result.Info.DisplayName} ({result.WordCount:N0} {L10n.T("words")}) {L10n.T("and enabled it.")}", Theme.Accent);
            }
            catch (Exception ex)
            {
                Log.Write($"spell-check dictionary import failed: {ex}");
                SetStatus($"{L10n.T("Import failed:")} {ex.Message}", Theme.Danger);
            }
            finally
            {
                importing = false;
                importButton.IsEnabled = true;
            }
        }

        void PickAndImport()
        {
            if (importing) return;
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = L10n.T("Import Hunspell Dictionary"),
                Filter = L10n.T("Hunspell dictionary (*.aff;*.dic)|*.aff;*.dic|Affix files (*.aff)|*.aff|Dictionary files (*.dic)|*.dic"),
                Multiselect = true,
                CheckFileExists = true,
            };
            if (dialog.ShowDialog(window) != true) return;
            var names = dialog.FileNames;
            var aff = names.FirstOrDefault(path => string.Equals(Path.GetExtension(path), ".aff", StringComparison.OrdinalIgnoreCase));
            var dic = names.FirstOrDefault(path => string.Equals(Path.GetExtension(path), ".dic", StringComparison.OrdinalIgnoreCase));
            if (names.Length > 0)
            {
                aff ??= Path.ChangeExtension(names[0], ".aff");
                dic ??= Path.ChangeExtension(names[0], ".dic");
            }
            if (aff == null || dic == null || !File.Exists(aff) || !File.Exists(dic))
            {
                SetStatus(L10n.T("Choose a matching .aff and .dic pair, or select one file with its partner beside it."), Theme.Danger);
                return;
            }
            _ = ImportAsync(aff, dic);
        }

        Border BuildRow(SpellDictionaryInfo item)
        {
            var pack = item.Bundled ? null : SpellCheckCatalog.FindPack(item.Id);
            var row = new Border
            {
                Background = Theme.Field,
                BorderBrush = Theme.Line,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 6),
            }.Radius("Theme.RadiusMedium");
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.Child = grid;

            var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            info.Children.Add(UI.Text(item.DisplayName, 12.5, FontWeights.SemiBold, Theme.Ink));

            var kind = item.Bundled ? L10n.T("Bundled") : item.Downloaded ? L10n.T("Downloaded") : L10n.T("Imported");
            var meta = item.Installed
                ? $"{kind} · {Format.Bytes(item.SizeBytes)} · {L10n.T("License:")} {item.License}"
                : pack != null
                    ? $"{L10n.T("Not installed")} · {Format.Bytes(pack.TotalSize)} {L10n.T("download")} · {L10n.T("License:")} {item.License}"
                    : $"{kind} · {L10n.T("files missing")}";
            var metaText = UI.Caption(meta);
            metaText.Margin = new Thickness(0, 1, 0, 0);
            if (!string.IsNullOrWhiteSpace(item.LicenseUrl)) metaText.ToolTip = item.LicenseUrl;
            info.Children.Add(metaText);

            var rowStatus = UI.Text("", 11.5, FontWeights.Normal, Theme.Muted, wrap: true);
            rowStatus.Margin = new Thickness(0, 3, 0, 0);
            rowStatus.Visibility = Visibility.Collapsed;
            info.Children.Add(rowStatus);

            var bar = new ProgressBar
            {
                Height = 3, Minimum = 0, Maximum = 100, Value = 0,
                Foreground = Theme.Accent, Background = Theme.ButtonFill,
                Margin = new Thickness(0, 5, 0, 0), Visibility = Visibility.Collapsed,
            };
            info.Children.Add(bar);
            grid.Children.Add(info);

            var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            Grid.SetColumn(actions, 1);
            grid.Children.Add(actions);
            var ui = new RowUi { Bar = bar, RowStatus = rowStatus };

            if (item.Bundled)
            {
                if (!item.Installed)
                {
                    rowStatus.Visibility = Visibility.Visible;
                    rowStatus.Foreground = Theme.Danger;
                    rowStatus.Text = L10n.T("Not found in the app's Dictionaries folder.");
                }
            }
            else if (pack != null)
            {
                if (item.Installed)
                {
                    var remove = UI.IconButton("\uE74D", () => RemoveItem(item), "Remove dictionary");
                    actions.Children.Add(remove);
                }
                else
                {
                    var download = UI.Button("Download", () => _ = DownloadPackAsync(pack), primary: true, icon: "\uE896");
                    ui.Download = download;
                    actions.Children.Add(download);
                    var cancel = UI.IconButton("\uE711", () => { if (active.TryGetValue(pack.Id, out var run)) { try { run.Cts.Cancel(); } catch (ObjectDisposedException) { } } }, "Cancel download");
                    cancel.Margin = new Thickness(6, 0, 0, 0);
                    cancel.Visibility = Visibility.Collapsed;
                    ui.Cancel = cancel;
                    actions.Children.Add(cancel);
                }
            }
            else if (item.Installed)
            {
                var remove = UI.IconButton("\uE74D", () => RemoveItem(item), "Remove dictionary");
                actions.Children.Add(remove);
            }

            rows[item.Id] = ui;
            if (active.ContainsKey(item.Id)) RefreshDownloadUi(item.Id);
            return row;
        }

        // Layout
        var intro = UI.Caption("Arabic and English work offline out of the box. Extra languages are downloaded from the pinned wooorm/dictionaries collection (Hunspell files), verified by SHA-256, and stored in your local Adawat folder. You can also import any Hunspell .aff and .dic pair you already have; check each dictionary's license before redistributing it.");
        intro.Margin = new Thickness(0, 0, 0, 6);
        summary.Margin = new Thickness(0, 0, 0, 6);
        body.Children.Add(intro);
        body.Children.Add(summary);
        body.Children.Add(scroll);
        body.Children.Add(status);

        importButton.Click += (_, _) => PickAndImport();
        refreshButton.Click += (_, _) =>
        {
            Fill();
            SetStatus(L10n.T("Dictionary list refreshed."), Theme.Muted);
        };

        Fill();
        window.Leading(importButton);
        window.Trailing(refreshButton);
        window.Body = body;
        window.Closed += (_, _) =>
        {
            foreach (var run in active.Values)
            {
                try { run.Cts.Cancel(); } catch (ObjectDisposedException) { }
            }
        };
        return window;
    }

    private sealed class ActiveDownload
    {
        public CancellationTokenSource Cts { get; } = new();
        public double Progress { get; set; }
        public string Stage { get; set; } = "download";
        public long Bytes { get; set; }
        public long Total { get; set; }
    }

    private sealed class RowUi
    {
        public Button? Download { get; set; }
        public Button? Cancel { get; set; }
        public ProgressBar? Bar { get; set; }
        public TextBlock? RowStatus { get; set; }
    }
}
