using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Adawat.Core;
using Adawat.Core.SpellCheck;

namespace Adawat.App;

/// <summary>
/// The offline spell checker. Text is checked against the installed Hunspell dictionaries the user
/// enabled; suspicious words are listed with ranked suggestions (Replace, Replace All, Ignore,
/// Add to User Dictionary) and the edited text is kept in the result box for copying.
/// </summary>
public static class SpellCheckWindow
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
        var engine = SpellCheckRuntime.Engine;
        var window = new ToolWindow("Spell Check", 660);
        window.BodyPadding = new Thickness(14, 10, 14, 10);

        // Controls first, then state, then local functions: every handler can capture any of them.
        var body = new StackPanel();
        var languageRow = new WrapPanel { Margin = new Thickness(0, 2, 0, 2) };
        var input = Input();
        input.MinHeight = 96;
        input.MaxHeight = 150;
        input.FontSize = 14;

        var resultBox = Input();
        resultBox.IsReadOnly = true;
        resultBox.IsReadOnlyCaretVisible = false;
        resultBox.MinHeight = 76;
        resultBox.MaxHeight = 130;
        resultBox.FontSize = 14;

        var resultLabel = UI.Caption("Result");
        resultLabel.Margin = new Thickness(0, 0, 0, 4);
        var resultPanel = new StackPanel { Visibility = Visibility.Collapsed };
        resultPanel.Children.Add(resultLabel);
        resultPanel.Children.Add(resultBox);

        var issueHeader = UI.Caption("");
        issueHeader.Margin = new Thickness(0, 8, 0, 4);
        issueHeader.Visibility = Visibility.Collapsed;

        var issuePanel = new StackPanel();
        var issueScroll = new ScrollViewer
        {
            Content = issuePanel,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            MaxHeight = 200,
            Padding = new Thickness(0, 0, 6, 0),
            Visibility = Visibility.Collapsed,
        };

        var status = UI.Text("", 11.5, FontWeights.Normal, Theme.Muted, wrap: true);
        status.Margin = new Thickness(0, 4, 0, 0);
        status.VerticalAlignment = VerticalAlignment.Center;

        var progress = new ProgressBar
        {
            Height = 4, Minimum = 0, Maximum = 100, Value = 0,
            Foreground = Theme.Accent, Background = Theme.ButtonFill,
            IsIndeterminate = true, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 4, 0, 0),
        };

        var dictionariesButton = UI.Button("Dictionaries…", () => SpellCheckDictionariesWindow.Present(), icon: "\uE8F1");
        var copyButton = UI.Button("Copy Result", () => { }, icon: "\uE8C8");
        var clearButton = UI.Button("Clear", () => { }, icon: "\uE74D");
        var checkButton = UI.Button("Check", () => { }, primary: true, icon: "\uE73E");

        var working = "";
        var states = new List<IssueState>();
        var ignored = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var lastChecked = 0;
        var hasResult = false;
        var busy = false;
        CancellationTokenSource? cts = null;

        void SetStatus(string text, Brush? color = null)
        {
            status.Text = L10n.T(text);
            status.Foreground = color ?? Theme.Muted;
        }

        void SetBusy(bool value, bool showProgress)
        {
            busy = value;
            checkButton.IsEnabled = !value;
            clearButton.IsEnabled = !value;
            dictionariesButton.IsEnabled = !value;
            input.IsEnabled = !value;
            issuePanel.IsEnabled = !value;
            progress.Visibility = value && showProgress ? Visibility.Visible : Visibility.Collapsed;
            progress.IsIndeterminate = value && showProgress;
        }

        void UpdateCounts(string? prefix = null)
        {
            var pending = states.Count(state => !state.Done);
            var color = Theme.Ink;
            string message;
            if (prefix != null) message = prefix;
            else if (lastChecked == 0) { message = "No words to check for the enabled languages."; color = Theme.Muted; }
            else if (pending == 0) { message = $"No typos found in {lastChecked} words."; color = Theme.Accent; }
            else message = $"{pending} possible {(pending == 1 ? "typo" : "typos")} in {lastChecked} words — click a suggestion to replace it.";
            SetStatus(message, color);
            issueHeader.Text = L10n.T(pending == 0 ? "Nothing left to review." : $"{pending} to review");
        }

        void FillLanguages()
        {
            languageRow.Children.Clear();
            var installed = store.Installed();
            if (installed.Count == 0)
            {
                languageRow.Children.Add(UI.Caption("No dictionaries are installed. Open Dictionaries to add one."));
                return;
            }
            foreach (var dictionary in installed)
            {
                var id = dictionary.Id;
                var check = UI.Check(dictionary.DisplayName, settings.IsSpellCheckLanguageEnabled(id), enabled =>
                {
                    settings.SetSpellCheckLanguage(id, enabled);
                    settings.Save();
                });
                check.Margin = new Thickness(0, 0, 14, 0);
                languageRow.Children.Add(check);
            }
        }

        void RebuildIssues()
        {
            issuePanel.Children.Clear();
            issueHeader.Visibility = hasResult ? Visibility.Visible : Visibility.Collapsed;
            issueScroll.Visibility = hasResult ? Visibility.Visible : Visibility.Collapsed;
            if (!hasResult) return;
            var pending = states.Where(state => !state.Done).ToList();
            if (pending.Count == 0) return;
            const int cap = 200;
            foreach (var state in pending.Take(cap)) issuePanel.Children.Add(BuildCard(state));
            if (pending.Count > cap)
                issuePanel.Children.Add(UI.Caption($"Showing the first {cap} of {pending.Count} words. Fix these, then press Check again for the rest.").Pad(0, 6));
        }

        async Task CheckAsync(bool silent)
        {
            if (busy) return;
            var text = silent ? working : (input.Text ?? "");
            if (string.IsNullOrWhiteSpace(text))
            {
                if (silent) return;
                SetStatus("Type or paste text to check.", Theme.Muted);
                input.Focus();
                return;
            }
            var installed = store.Installed();
            if (!installed.Any(d => settings.IsSpellCheckLanguageEnabled(d.Id)))
            {
                if (silent) return;
                SetStatus("Enable at least one installed language above.", Theme.Danger);
                return;
            }
            var languages = (settings.SpellCheckLanguages ?? []).ToList();
            var ignoredSnapshot = new HashSet<string>(ignored, StringComparer.OrdinalIgnoreCase);
            cts?.Dispose();
            cts = new CancellationTokenSource();
            var token = cts.Token;
            SetBusy(true, showProgress: !silent);
            if (!silent) SetStatus("Checking…", Theme.Muted);
            try
            {
                var result = await Task.Run(() => engine.Check(text, languages, ignoredSnapshot, 5, token), token);
                if (token.IsCancellationRequested) return;
                working = result.Text;
                hasResult = true;
                lastChecked = result.WordsChecked;
                states = result.Issues.Select(issue => new IssueState(issue)).ToList();
                resultBox.Text = working;
                resultPanel.Visibility = Visibility.Visible;
                RebuildIssues();
                UpdateCounts();
            }
            catch (OperationCanceledException)
            {
                if (!silent) SetStatus("Check cancelled.", Theme.Muted);
            }
            catch (Exception ex)
            {
                Log.Write($"spell check failed: {ex}");
                SetStatus("Spell check failed. " + ex.Message, Theme.Danger);
            }
            finally
            {
                SetBusy(false, showProgress: false);
            }
        }

        void ReplaceOne(IssueState state, string suggestion)
        {
            if (busy || state.Done) return;
            if (state.Index < 0 || state.Index + state.Length > working.Length ||
                !string.Equals(working.Substring(state.Index, state.Length), state.Word, StringComparison.Ordinal))
            {
                // Indices are stale (should not happen); rebuild them from the current text.
                _ = CheckAsync(silent: true);
                return;
            }
            var replacement = SpellText.ApplyCase(state.Word, suggestion);
            var delta = replacement.Length - state.Length;
            working = SpellText.ReplaceAt(working, state.Index, state.Length, state.Word, suggestion);
            foreach (var other in states)
                if (!ReferenceEquals(other, state) && !other.Done && other.Index > state.Index) other.Index += delta;
            state.Done = true;
            resultBox.Text = working;
            RebuildIssues();
            UpdateCounts($"Replaced '{state.Word}' with '{replacement}'. {states.Count(item => !item.Done)} remaining.");
            Sounds.Tick();
        }

        async Task ReplaceAllAsync(IssueState state, string suggestion)
        {
            if (busy || state.Done) return;
            var word = state.Word;
            working = SpellText.ReplaceAll(working, word, suggestion);
            foreach (var other in states)
                if (!other.Done && string.Equals(other.Word, word, StringComparison.OrdinalIgnoreCase)) other.Done = true;
            resultBox.Text = working;
            RebuildIssues();
            UpdateCounts($"Replaced every '{word}' with '{SpellText.ApplyCase(word, suggestion)}'.");
            Sounds.Tick();
            // Re-checking the edited text keeps offsets exact when replacements change its length.
            await CheckAsync(silent: true);
        }

        void IgnoreWord(IssueState state)
        {
            if (busy || state.Done) return;
            ignored.Add(state.Word);
            foreach (var other in states)
                if (!other.Done && string.Equals(other.Word, state.Word, StringComparison.OrdinalIgnoreCase)) other.Done = true;
            RebuildIssues();
            UpdateCounts($"Ignored '{state.Word}' for this session. {states.Count(item => !item.Done)} remaining.");
        }

        void AddToUserDictionary(IssueState state)
        {
            if (busy || state.Done) return;
            var added = store.AddUserWord(state.LanguageId, state.Word);
            var dictionary = store.FindInstalled(state.LanguageId);
            var name = dictionary?.DisplayName ?? state.LanguageId;
            foreach (var other in states)
                if (!other.Done && string.Equals(other.Word, state.Word, StringComparison.OrdinalIgnoreCase)) other.Done = true;
            RebuildIssues();
            UpdateCounts(added
                ? $"Added '{state.Word}' to your {name} dictionary. {states.Count(item => !item.Done)} remaining."
                : $"'{state.Word}' is already in your {name} dictionary. {states.Count(item => !item.Done)} remaining.");
            if (added) Sounds.Tick();
        }

        Border BuildCard(IssueState state)
        {
            var card = new Border
            {
                Background = Theme.Field,
                BorderBrush = Theme.Line,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 8, 12, 9),
                Margin = new Thickness(0, 0, 0, 7),
            }.Radius("Theme.RadiusMedium");
            var content = new StackPanel();

            var header = new StackPanel { Orientation = Orientation.Horizontal };
            header.Children.Add(UI.Text(state.Word, 14, FontWeights.SemiBold, Theme.Ink));
            var dictionary = store.FindInstalled(state.LanguageId);
            var tag = UI.Text(dictionary?.DisplayName ?? state.LanguageId, 11.5, color: Theme.Muted);
            tag.Margin = new Thickness(8, 0, 0, 0);
            header.Children.Add(tag);
            content.Children.Add(header);

            var suggestionRow = new WrapPanel { Margin = new Thickness(0, 7, 0, 4) };
            if (state.Suggestions.Count == 0)
            {
                suggestionRow.Children.Add(UI.Caption("No suggestions. Ignore this word or add it to your dictionary."));
            }
            else
            {
                foreach (var suggestion in state.Suggestions)
                {
                    var value = suggestion;
                    var chip = UI.Button(value, () => ReplaceOne(state, value));
                    chip.Margin = new Thickness(0, 0, 6, 5);
                    chip.ToolTip = L10n.T($"Replace with {value}");
                    suggestionRow.Children.Add(chip);
                }
            }
            content.Children.Add(suggestionRow);

            var actionRow = new WrapPanel();
            if (state.Suggestions.Count > 0)
            {
                var best = state.Suggestions[0];
                var replaceAll = UI.Button("Replace All", () => _ = ReplaceAllAsync(state, best));
                replaceAll.Margin = new Thickness(0, 0, 6, 4);
                replaceAll.ToolTip = L10n.T($"Replace every occurrence with {best}");
                actionRow.Children.Add(replaceAll);
            }
            var ignoreButton = UI.Button("Ignore", () => IgnoreWord(state), icon: "\uE711");
            ignoreButton.Margin = new Thickness(0, 0, 6, 4);
            ignoreButton.ToolTip = L10n.T("Skip this word for the rest of this window session");
            actionRow.Children.Add(ignoreButton);
            var addButton = UI.Button("Add to User Dictionary", () => AddToUserDictionary(state), icon: "\uE710");
            addButton.Margin = new Thickness(0, 0, 6, 4);
            addButton.ToolTip = L10n.T("Always accept this spelling for this language");
            actionRow.Children.Add(addButton);
            content.Children.Add(actionRow);

            card.Child = content;
            return card;
        }

        void OnDictionariesChanged()
        {
            if (window.Dispatcher.HasShutdownStarted || window.Dispatcher.HasShutdownFinished) return;
            _ = window.Dispatcher.BeginInvoke(new Action(() =>
            {
                FillLanguages();
                if (!busy) SetStatus("Dictionaries updated. Press Check to refresh the results.", Theme.Muted);
            }));
        }

        // Layout
        body.Children.Add(UI.Caption("Check with"));
        body.Children.Add(languageRow);

        var inputLabel = UI.Caption("Text to check");
        inputLabel.Margin = new Thickness(0, 8, 0, 4);
        body.Children.Add(inputLabel);
        body.Children.Add(input);

        var hint = UI.Caption("URLs, code, file paths, numbers and e-mail addresses are skipped. Replacements keep the original spacing, punctuation, line breaks and capitalisation; nothing is replaced automatically.");
        hint.Margin = new Thickness(0, 5, 0, 0);
        body.Children.Add(hint);

        body.Children.Add(issueHeader);
        body.Children.Add(issueScroll);

        resultPanel.Margin = new Thickness(0, 8, 0, 0);
        body.Children.Add(resultPanel);

        body.Children.Add(progress);
        body.Children.Add(status);

        checkButton.Click += (_, _) => _ = CheckAsync(silent: false);
        copyButton.Click += (_, _) =>
        {
            if (string.IsNullOrEmpty(resultBox.Text))
            {
                SetStatus("Check the text first.", Theme.Muted);
                return;
            }
            Adawat.Core.Clipboard.CopyText(resultBox.Text);
            Sounds.Tick();
            Hud.Shared.ShowMessage(L10n.T("Result copied"), Hud.Style.Success);
        };
        clearButton.Click += (_, _) =>
        {
            if (busy) return;
            hasResult = false;
            working = "";
            states = [];
            resultBox.Text = "";
            resultPanel.Visibility = Visibility.Collapsed;
            RebuildIssues();
            input.Text = "";
            SetStatus("");
            issueHeader.Text = "";
            input.Focus();
        };
        input.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
            {
                e.Handled = true;
                _ = CheckAsync(silent: false);
            }
        };
        input.TextChanged += (_, _) =>
        {
            if (!busy && hasResult) SetStatus("Text changed. Press Check to check it again.", Theme.Muted);
        };

        FillLanguages();
        window.Leading(dictionariesButton);
        window.Trailing(copyButton, clearButton, checkButton);
        window.Body = body;
        window.Loaded += (_, _) => input.Focus();
        window.Closed += (_, _) =>
        {
            SpellCheckRuntime.Changed -= OnDictionariesChanged;
            try { cts?.Cancel(); } catch (ObjectDisposedException) { }
            cts?.Dispose();
            cts = null;
        };
        SpellCheckRuntime.Changed += OnDictionariesChanged;
        return window;
    }

    private sealed class IssueState(SpellIssue issue)
    {
        public int Index { get; set; } = issue.Index;
        public int Length { get; set; } = issue.Length;
        public string Word { get; } = issue.Word;
        public string LanguageId { get; } = issue.LanguageId;
        public IReadOnlyList<string> Suggestions { get; } = issue.Suggestions;
        public bool Done { get; set; }
    }

    private static TextBox Input() => new()
    {
        AcceptsReturn = true,
        TextWrapping = TextWrapping.Wrap,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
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
