using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Adawat.Core;
using Adawat.Core.Translation;

namespace Adawat.App;

/// <summary>
/// The offline translator window. It only talks to <see cref="TranslationService"/>: pick a pair,
/// type or paste text, and the installed language pack translates on this machine. A pair that has
/// not been downloaded yet can be fetched from here or from the Translation page in Settings.
/// </summary>
public static class TranslationWindow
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
        var window = new ToolWindow("Translate", 480);
        window.BodyPadding = new Thickness(14, 10, 14, 10);
        var body = new StackPanel();

        var pair = TranslationCatalog.NormalizePair(settings.TranslationSource, settings.TranslationTarget);
        var source = pair.Source;
        var target = pair.Target;
        if (!string.Equals(settings.TranslationSource, source, StringComparison.Ordinal) ||
            !string.Equals(settings.TranslationTarget, target, StringComparison.Ordinal))
        {
            settings.TranslationSource = source;
            settings.TranslationTarget = target;
            settings.Save();
        }

        bool? outputRtlOverride = null;
        CancellationTokenSource? cts = null;
        var busy = false;
        var updatingPickers = false;

        var sourceBox = Input(multiline: true, readOnly: false);
        sourceBox.MinHeight = 100;
        sourceBox.MaxHeight = 160;
        sourceBox.FontSize = 14.5;

        var outputBox = Input(multiline: true, readOnly: true);
        outputBox.MinHeight = 100;
        outputBox.MaxHeight = 160;
        outputBox.FontSize = 14.5;
        outputBox.Background = Theme.Field;
        outputBox.IsReadOnlyCaretVisible = false;

        // The direction toggle mirrors the whole output block (layout, wrapping, padding and
        // scrollbar side), not just the text alignment inside this frame.
        var outputFrame = new Border
        {
            Child = outputBox,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
        };

        var status = UI.Text("", 11.5, FontWeights.Normal, Theme.Muted, wrap: true);
        status.VerticalAlignment = VerticalAlignment.Center;

        var progress = new ProgressBar
        {
            Height = 4, Minimum = 0, Maximum = 100, Value = 0,
            Foreground = Theme.Accent, Background = Theme.ButtonFill,
            Visibility = Visibility.Collapsed, Margin = new Thickness(0, 4, 0, 0),
        };

        var cancel = UI.Button("Cancel", () => { }, icon: "\uE711");
        cancel.Visibility = Visibility.Collapsed;
        cancel.Margin = new Thickness(6, 0, 0, 0);

        var download = UI.Button("Download", () => { }, primary: true, icon: "\uE896");
        download.Visibility = Visibility.Collapsed;
        download.Margin = new Thickness(6, 0, 0, 0);

        var statusRow = new Grid { Margin = new Thickness(0, 4, 0, 0) };
        statusRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        statusRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        statusRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        statusRow.Children.Add(status);
        Grid.SetColumn(cancel, 1);
        Grid.SetColumn(download, 2);
        statusRow.Children.Add(cancel);
        statusRow.Children.Add(download);

        var translateButton = UI.Button("Translate", () => { }, primary: true, icon: "\uE8C1");
        var copyButton = UI.Button("Copy", () => { }, icon: "\uE8C8");
        var clearButton = UI.Button("Clear", () => { }, icon: "\uE74D");
        var directionButton = UI.Button("RTL", () => { });
        directionButton.ToolTip = L10n.T("Flip the output box direction");

        var sourcePicker = LanguageCombo();
        var targetPicker = LanguageCombo();
        var swap = UI.IconButton("\uE8AB", () => { }, "Swap languages", 32);

        bool OutputRtl() => outputRtlOverride ?? TranslationCatalog.IsRtl(target);

        void SetButtonText(Button button, string text)
        {
            if (button.Content is StackPanel panel && panel.Children.OfType<TextBlock>().LastOrDefault() is { } label)
                label.Text = L10n.T(text);
        }

        static List<(string Value, string Title)> Options(IEnumerable<TranslationLanguage> languages) =>
            languages.Select(language => (language.Code, $"{language.Name} ({language.Code})")).ToList();

        List<(string Value, string Title)> SourceOptions() => Options(TranslationCatalog.SourceLanguages);
        List<(string Value, string Title)> TargetOptions() => Options(TranslationCatalog.TargetLanguages(source));

        void FillPicker(ComboBox box, List<(string Value, string Title)> options, string selected)
        {
            updatingPickers = true;
            box.Items.Clear();
            foreach (var option in options) box.Items.Add(L10n.T(option.Title));
            var index = options.FindIndex(option => option.Value == selected);
            box.SelectedIndex = index >= 0 ? index : options.Count > 0 ? 0 : -1;
            updatingPickers = false;
        }

        void ApplyDirection()
        {
            var sourceRtl = TranslationCatalog.IsRtl(source);
            sourceBox.FlowDirection = sourceRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            sourceBox.TextAlignment = TextAlignment.Left;
            var outputRtl = OutputRtl();
            var direction = outputRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            outputFrame.FlowDirection = direction;
            outputBox.FlowDirection = direction;
            // WPF mirrors TextAlignment along with FlowDirection: Left is the leading edge, so it
            // lands on the right physically in an RTL block and on the left in an LTR block.
            outputBox.TextAlignment = TextAlignment.Left;
            outputBox.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            SetButtonText(directionButton, outputRtl ? "RTL" : "LTR");
        }

        void SetStatus(string text, Brush? color = null)
        {
            status.Text = L10n.T(text);
            status.Foreground = color ?? Theme.Muted;
        }

        void RefreshSwap()
        {
            swap.IsEnabled = !busy && TranslationCatalog.CanSwap(source, target);
        }

        void SetBusy(bool value)
        {
            busy = value;
            translateButton.IsEnabled = !value;
            clearButton.IsEnabled = !value;
            copyButton.IsEnabled = !value;
            sourcePicker.IsEnabled = !value;
            targetPicker.IsEnabled = !value;
            cancel.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            progress.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            RefreshSwap();
        }

        void ShowDownload(TranslationPack? pack, string? message = null, bool error = false)
        {
            download.Visibility = pack != null ? Visibility.Visible : Visibility.Collapsed;
            if (pack != null)
            {
                download.Tag = pack;
                download.ToolTip = L10n.T(pack.Title);
                var partial = TranslationRuntime.Packs.PartialBytes(pack);
                SetButtonText(download, partial > 0 ? "Resume" : "Download");
            }
            SetStatus(message ?? (pack != null
                ? $"The {pack.Title} pack is not installed."
                : "No offline language pack exists for this pair yet."), pack != null && !error ? Theme.Ink : Theme.Danger);
        }

        async Task TranslateNow()
        {
            if (busy) return;
            var text = sourceBox.Text;
            var pack = TranslationCatalog.Find(source, target);
            if (string.IsNullOrWhiteSpace(text))
            {
                SetStatus("Type or paste text to translate.");
                return;
            }
            if (pack == null)
            {
                ShowDownload(null);
                return;
            }
            if (!TranslationRuntime.Packs.IsInstalled(pack.Id))
            {
                ShowDownload(pack);
                return;
            }

            download.Visibility = Visibility.Collapsed;
            SetStatus("Translating…", Theme.Muted);
            progress.IsIndeterminate = true;
            progress.Value = 0;
            SetBusy(true);
            cts = new CancellationTokenSource();
            try
            {
                var result = await TranslationRuntime.Shared.TranslateAsync(text, source, target, cts.Token);
                outputBox.Text = result;
                SetStatus("Translated.", Theme.Accent);
            }
            catch (OperationCanceledException)
            {
                SetStatus("Translation cancelled.");
            }
            catch (TranslationPackMissingException)
            {
                SetStatus("The language pack was removed. Download it again.", Theme.Danger);
                ShowDownload(pack);
            }
            catch (Exception ex)
            {
                Log.Write($"translation failed: {ex}");
                SetStatus(ex.Message, Theme.Danger);
            }
            finally
            {
                cts?.Dispose();
                cts = null;
                SetBusy(false);
                progress.IsIndeterminate = false;
            }
        }

        async Task DownloadNow(TranslationPack pack)
        {
            if (busy) return;
            download.Visibility = Visibility.Collapsed;
            SetStatus($"Downloading {pack.ShortTitle}…", Theme.Ink);
            progress.IsIndeterminate = false;
            progress.Value = 0;
            SetBusy(true);
            cts = new CancellationTokenSource();
            var installed = false;
            var statusProgress = new Progress<PackStatus>(state =>
            {
                progress.Value = state.Progress * 100;
                if (state.State == PackState.Verifying)
                    SetStatus("Checking the downloaded files…", Theme.Muted);
                else
                    SetStatus($"Downloading {pack.ShortTitle}… {state.Progress:P0}  ·  {Bytes(state.BytesDownloaded)} of {Bytes(state.TotalBytes)}", Theme.Muted);
            });
            try
            {
                await TranslationRuntime.Packs.DownloadAsync(pack.Id, statusProgress, cts.Token);
                progress.Value = 100;
                SetStatus($"{pack.Title} is installed and ready.", Theme.Accent);
                installed = true;
            }
            catch (OperationCanceledException)
            {
                ShowDownload(pack, "Download paused. Press Resume to continue where it stopped.");
            }
            catch (Exception ex)
            {
                Log.Write($"translation pack download failed: {ex}");
                ShowDownload(pack, ex.Message, error: true);
            }
            finally
            {
                cts?.Dispose();
                cts = null;
                SetBusy(false);
            }
            if (installed) await TranslateNow();
        }

        void CheckPair()
        {
            if (source == target)
            {
                download.Visibility = Visibility.Collapsed;
                SetStatus("Choose two different languages.", Theme.Danger);
                return;
            }
            var pack = TranslationCatalog.Find(source, target);
            if (pack == null) ShowDownload(null);
            else if (!TranslationRuntime.Packs.IsInstalled(pack.Id)) ShowDownload(pack);
            else
            {
                download.Visibility = Visibility.Collapsed;
                SetStatus("");
            }
        }

        void WarmupCurrent()
        {
            if (TranslationCatalog.Find(source, target) is { } pack && TranslationRuntime.Packs.IsInstalled(pack.Id))
                _ = TranslationRuntime.Shared.WarmupAsync(source, target);
        }

        void OnSourceChanged(string value)
        {
            if (source == value) return;
            source = value;
            settings.TranslationSource = source;
            var normalized = TranslationCatalog.NormalizePair(source, target);
            if (normalized.Target != target)
            {
                target = normalized.Target;
                settings.TranslationTarget = target;
                FillPicker(targetPicker, TargetOptions(), target);
            }
            outputRtlOverride = null;
            ApplyDirection();
            RefreshSwap();
            settings.Save();
            if (!busy) CheckPair();
            WarmupCurrent();
        }

        void OnTargetChanged(string value)
        {
            if (target == value) return;
            target = value;
            settings.TranslationTarget = target;
            outputRtlOverride = null;
            ApplyDirection();
            RefreshSwap();
            settings.Save();
            if (!busy) CheckPair();
            WarmupCurrent();
        }

        sourcePicker.SelectionChanged += (_, _) =>
        {
            if (updatingPickers || sourcePicker.SelectedIndex < 0) return;
            var options = SourceOptions();
            if (sourcePicker.SelectedIndex < options.Count) OnSourceChanged(options[sourcePicker.SelectedIndex].Value);
        };
        targetPicker.SelectionChanged += (_, _) =>
        {
            if (updatingPickers || targetPicker.SelectedIndex < 0) return;
            var options = TargetOptions();
            if (targetPicker.SelectedIndex < options.Count) OnTargetChanged(options[targetPicker.SelectedIndex].Value);
        };

        swap.Click += (_, _) =>
        {
            if (busy || !TranslationCatalog.CanSwap(source, target)) return;
            (source, target) = (target, source);
            settings.TranslationSource = source;
            settings.TranslationTarget = target;
            outputRtlOverride = null;
            FillPicker(sourcePicker, SourceOptions(), source);
            FillPicker(targetPicker, TargetOptions(), target);
            if (!string.IsNullOrWhiteSpace(outputBox.Text))
            {
                sourceBox.Text = outputBox.Text;
                outputBox.Text = "";
            }
            ApplyDirection();
            RefreshSwap();
            settings.Save();
            CheckPair();
            WarmupCurrent();
        };

        directionButton.Click += (_, _) =>
        {
            outputRtlOverride = !OutputRtl();
            ApplyDirection();
        };

        var fromField = LabelOverPicker(sourcePicker, "From");
        var toField = LabelOverPicker(targetPicker, "To");
        swap.Margin = new Thickness(6, 0, 6, 0);

        var languageRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        languageRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        languageRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        languageRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        languageRow.Children.Add(fromField);
        Grid.SetColumn(swap, 1);
        languageRow.Children.Add(swap);
        Grid.SetColumn(toField, 2);
        languageRow.Children.Add(toField);

        body.Children.Add(languageRow);
        body.Children.Add(sourceBox);
        body.Children.Add(new Border { Height = 6 });
        body.Children.Add(outputFrame);
        body.Children.Add(progress);
        body.Children.Add(statusRow);

        translateButton.Click += (_, _) => _ = TranslateNow();
        copyButton.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(outputBox.Text)) return;
            Adawat.Core.Clipboard.CopyText(outputBox.Text);
            Sounds.Tick();
            Hud.Shared.ShowMessage(L10n.T("Translation copied"), Hud.Style.Success);
        };
        clearButton.Click += (_, _) =>
        {
            if (busy) return;
            sourceBox.Text = "";
            outputBox.Text = "";
            SetStatus("");
            download.Visibility = Visibility.Collapsed;
            sourceBox.Focus();
        };
        cancel.Click += (_, _) =>
        {
            try { cts?.Cancel(); } catch (ObjectDisposedException) { }
        };
        download.Click += (_, _) =>
        {
            if (download.Tag is TranslationPack pack) _ = DownloadNow(pack);
        };

        sourceBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
            {
                e.Handled = true;
                _ = TranslateNow();
            }
        };

        sourceBox.TextChanged += (_, _) =>
        {
            if (!busy && !string.IsNullOrEmpty(outputBox.Text)) outputBox.Text = "";
        };

        window.Leading(directionButton);
        window.Trailing(copyButton, clearButton, translateButton);

        FillPicker(sourcePicker, SourceOptions(), source);
        FillPicker(targetPicker, TargetOptions(), target);
        RefreshSwap();
        ApplyDirection();
        CheckPair();

        window.Body = body;
        window.Loaded += (_, _) =>
        {
            sourceBox.Focus();
            WarmupCurrent();
        };
        return window;
    }

    private static Grid LabelOverPicker(ComboBox picker, string label)
    {
        var field = new Grid();
        field.Children.Add(picker);
        var caption = new TextBlock
        {
            Text = L10n.T(label),
            FontSize = 9,
            Foreground = Theme.Muted,
            Background = Theme.Surface,
            Padding = new Thickness(2, 0, 2, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(8, -6, 0, 0),
            IsHitTestVisible = false,
        };
        Panel.SetZIndex(caption, 1);
        field.Children.Add(caption);
        return field;
    }

    private static ComboBox LanguageCombo() => new()
    {
        FontSize = 12.5, MinWidth = 0, VerticalAlignment = VerticalAlignment.Center,
        Background = Theme.Field, Foreground = Theme.Ink, BorderBrush = Theme.Line,
        HorizontalAlignment = HorizontalAlignment.Stretch,
    };

    private static TextBox Input(bool multiline, bool readOnly)
    {
        return new TextBox
        {
            AcceptsReturn = multiline,
            TextWrapping = multiline ? TextWrapping.Wrap : TextWrapping.NoWrap,
            VerticalScrollBarVisibility = multiline ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled,
            HorizontalScrollBarVisibility = multiline ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto,
            IsReadOnly = readOnly,
            Padding = new Thickness(8, 6, 8, 6),
            Background = Theme.Field,
            Foreground = Theme.Ink,
            BorderBrush = Theme.Line,
            BorderThickness = new Thickness(1),
            CaretBrush = Theme.Accent,
            SelectionBrush = Theme.Accent,
            FontFamily = Theme.Font,
            VerticalContentAlignment = VerticalAlignment.Top,
        };
    }

    private static string Bytes(long value)
    {
        string[] units = ["B", "KB", "MB", "GB"];
        double size = value;
        var unit = 0;
        while (size >= 1024 && unit < units.Length - 1) { size /= 1024; unit++; }
        return $"{size:0.#} {units[unit]}";
    }
}
