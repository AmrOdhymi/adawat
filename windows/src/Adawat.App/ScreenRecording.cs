using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Adawat.Core;
using Adawat.Core.Media;

namespace Adawat.App;

/// <summary>
/// The screen recorder: a small settings window, a topmost stop bar, and the one active recording.
/// Video comes from the bundled ffmpeg; system sound and the microphone come from WASAPI and are
/// merged into the MP4 when recording stops.
/// </summary>
public static class ScreenRecording
{
    private static ScreenRecorderWindow? _window;
    private static ScreenRecorder? _recorder;
    private static RecordingControlBar? _bar;
    private static bool _stopping;

    public static bool IsRecording => _recorder != null;

    /// <summary>Opens the recorder settings, or brings the open one back.</summary>
    public static void Launch()
    {
        var app = Application.Current;
        if (app == null) return;
        app.Dispatcher.Invoke(() =>
        {
            Wheel.QuickWheel.Close();
            if (_window is { } open)
            {
                WindowLifecycle.ActivateIfOpen(open);
                return;
            }
            if (_recorder != null)
            {
                Hud.Shared.ShowMessage(L10n.T("A recording is already running. Stop it first."), Hud.Style.Failure);
                return;
            }

            _window = new ScreenRecorderWindow();
            _window.Closed += (_, _) => _window = null;
            _window.Show();
            _window.Activate();
        });
    }

    /// <summary>Starts ffmpeg and audio capture on a worker thread, then shows the stop bar.</summary>
    public static async Task StartAsync(RecordingOptions options)
    {
        if (_recorder != null)
        {
            Hud.Shared.ShowMessage(L10n.T("A recording is already running. Stop it first."), Hud.Style.Failure);
            return;
        }
        if (!ScreenRecorder.IsAvailable)
        {
            Hud.Shared.ShowMessage(L10n.T("FFmpeg was not found. Install the packaged build or add ffmpeg.exe to tools."), Hud.Style.Failure);
            return;
        }

        var recorder = new ScreenRecorder(options);
        _recorder = recorder;
        try
        {
            await Task.Run(recorder.Start);
        }
        catch (Exception e)
        {
            _recorder = null;
            recorder.Dispose();
            Log.Write($"Screen recording could not start: {e}");
            var message = e is AdawatException ? e.Message : L10n.T("Could not start screen recording.");
            Hud.Shared.ShowMessage(message, Hud.Style.Failure);
            return;
        }

        if (_recorder != recorder)
        {
            // The app is exiting or the user discarded it while ffmpeg was starting.
            recorder.Dispose();
            return;
        }

        var centerX = options.X + options.Width / 2;
        var centerY = options.Y + options.Height / 2;
        _bar = new RecordingControlBar(recorder, centerX, centerY, () => _ = StopAsync());
        _bar.Show();
        Sounds.Tick();
    }

    /// <summary>Stops the recording and saves the MP4 to Downloads.</summary>
    public static async Task StopAsync()
    {
        if (_stopping) return;
        var recorder = _recorder;
        if (recorder == null) return;
        _stopping = true;
        CloseBar();
        try
        {
            RecordingResult result;
            try
            {
                result = await Task.Run(() => recorder.StopAsync());
            }
            finally
            {
                _recorder = null;
                recorder.Dispose();
            }

            if (result.Warning != null) Log.Write($"Screen recording warning: {result.Warning}");
            Sounds.Done();
            Hud.Shared.ShowMessage(
                result.Warning == null
                    ? L10n.T("Recording saved to Downloads")
                    : L10n.T($"Recording saved to Downloads. {result.Warning}"),
                result.Warning == null ? Hud.Style.Success : Hud.Style.Failure);
        }
        catch (Exception e)
        {
            _recorder = null;
            Log.Write($"Screen recording failed: {e}");
            Sounds.Failed();
            var message = e is AdawatException ? e.Message : L10n.T("Could not save the recording.");
            Hud.Shared.ShowMessage(message, Hud.Style.Failure);
        }
        finally
        {
            _stopping = false;
        }
    }

    /// <summary>Finalizes an active recording when Adawat exits, so the MP4 is not lost.</summary>
    public static void Shutdown()
    {
        var recorder = _recorder;
        if (recorder == null) return;
        _recorder = null;
        CloseBar();
        try
        {
            var stop = Task.Run(() => recorder.StopAsync());
            if (!stop.Wait(TimeSpan.FromSeconds(15)))
                Log.Write("Screen recording did not stop before exit; the temporary video is discarded.");
            else
                _ = stop.Exception;
        }
        catch (Exception e)
        {
            Log.Write($"Screen recording shutdown error: {e}");
        }
        finally
        {
            recorder.Dispose();
        }
    }

    private static void CloseBar()
    {
        var bar = _bar;
        _bar = null;
        bar?.CloseBar();
    }
}

/// <summary>Source, quality, audio and cursor choices for one recording.</summary>
public sealed class ScreenRecorderWindow : ToolWindow
{
    private readonly StackPanel _sourceHost = new();
    private readonly TextBlock _areaSummary;
    private readonly TextBlock _qualityHint;
    private readonly TextBlock _status;
    private readonly Button _selectRegion;
    private readonly Button _start;
    private bool _useRegion;
    private bool _picking;
    private bool _starting;
    private bool _closed;
    private Int32Rect? _region;
    private RecordingQuality _quality = RecordingQuality.Balanced;
    private RecordingAudio _audio = RecordingAudio.None;
    private string? _microphoneId;
    private bool _showCursor = true;

    public ScreenRecorderWindow() : base("Screen Recorder", 470)
    {
        BodyPadding = new Thickness(16, 14, 16, 14);

        var stack = new StackPanel();

        var intro = UI.Caption(
            "Record the screen with video and optional sound. The MP4 is saved to Downloads when you press Stop.");
        intro.Margin = new Thickness(0, 0, 0, 10);
        stack.Children.Add(intro);

        stack.Children.Add(SectionTitle("Source"));
        _sourceHost.Margin = new Thickness(0, 0, 0, 6);
        stack.Children.Add(_sourceHost);

        _selectRegion = UI.Button("Select Region", PickRegion, icon: Catalog.Icons.Crop);
        _selectRegion.Margin = new Thickness(0, 0, 10, 0);
        _areaSummary = UI.Text("", 11.5, FontWeights.Normal, Theme.Muted);
        _areaSummary.VerticalAlignment = VerticalAlignment.Center;
        var areaRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
        areaRow.Children.Add(_selectRegion);
        areaRow.Children.Add(_areaSummary);
        stack.Children.Add(areaRow);

        stack.Children.Add(SectionTitle("Quality"));
        stack.Children.Add(UI.Segmented<RecordingQuality>([
            (RecordingQuality.Light, "Light"),
            (RecordingQuality.Balanced, "Balanced"),
            (RecordingQuality.High, "High"),
            (RecordingQuality.Original, "Original"),
        ], _quality, value =>
        {
            _quality = value;
            UpdateQualityHint();
        }));
        _qualityHint = UI.Caption(QualityText(_quality));
        _qualityHint.Margin = new Thickness(0, 6, 0, 10);
        stack.Children.Add(_qualityHint);

        stack.Children.Add(SectionTitle("Audio"));
        stack.Children.Add(UI.Segmented<RecordingAudio>([
            (RecordingAudio.None, "None"),
            (RecordingAudio.System, "System"),
            (RecordingAudio.Microphone, "Microphone"),
            (RecordingAudio.SystemAndMicrophone, "Both"),
        ], _audio, value => _audio = value));
        var audioHint = UI.Caption("System sound is the computer's output. Microphone uses the selected recording device.");
        audioHint.Margin = new Thickness(0, 6, 0, 8);
        stack.Children.Add(audioHint);

        var microphones = AudioDevices.Microphones();
        if (microphones.Count > 0)
        {
            var micOptions = new List<(string? Value, string Title)> { (null, "System default") };
            foreach (var microphone in microphones) micOptions.Add((microphone.Id, microphone.Name));
            var micPicker = UI.Picker<string?>(micOptions, _microphoneId, value => _microphoneId = value);
            micPicker.MinWidth = 200;
            micPicker.HorizontalAlignment = HorizontalAlignment.Stretch;
            stack.Children.Add(UI.FieldRow("Microphone", micPicker, 86));
        }
        else
        {
            var none = UI.Caption("No microphone was detected. Plug one in and reopen this window.");
            none.Margin = new Thickness(0, 0, 0, 4);
            stack.Children.Add(none);
        }

        stack.Children.Add(UI.Row("Show the cursor", UI.Switch("", _showCursor, value => _showCursor = value)));

        _status = UI.Caption("");
        _status.Margin = new Thickness(0, 8, 0, 0);
        _status.Foreground = Theme.Muted;
        stack.Children.Add(_status);

        if (!ScreenRecorder.IsAvailable)
        {
            var missing = UI.Caption("FFmpeg was not found. Install the packaged build or add ffmpeg.exe to the tools folder.");
            missing.Foreground = Theme.Danger;
            missing.Margin = new Thickness(0, 6, 0, 0);
            stack.Children.Add(missing);
        }

        Body = stack;

        _start = UI.Button("Start Recording", StartRecording, primary: true, icon: Catalog.Icons.Record);
        Trailing(_start);
        Leading(UI.Button("Cancel", CloseOnce));
        Closed += (_, _) => _closed = true;

        BuildSource();
        UpdateArea();
        UpdateQualityHint();
        UpdateStart();
    }

    private static TextBlock SectionTitle(string text)
    {
        var title = UI.Text(text, 12.5, FontWeights.SemiBold, Theme.Ink);
        title.Margin = new Thickness(0, 2, 0, 5);
        return title;
    }

    private void BuildSource()
    {
        _sourceHost.Children.Clear();
        _sourceHost.Children.Add(UI.Segmented<bool>([
            (false, "Full Screen"),
            (true, "Region"),
        ], _useRegion, value =>
        {
            if (value == _useRegion) return;
            _useRegion = value;
            BuildSource();
            UpdateArea();
        }));
    }

    private void PickRegion()
    {
        if (_picking) return;
        _picking = true;
        Hide();
        ScreenCapture.PickRegion(
            rect => Dispatcher.BeginInvoke(() =>
            {
                _picking = false;
                if (_closed) return;
                _region = rect;
                _useRegion = true;
                BuildSource();
                UpdateArea();
                Show();
                Activate();
            }),
            () => Dispatcher.BeginInvoke(() =>
            {
                _picking = false;
                if (_closed) return;
                Show();
                Activate();
            }));
    }

    private void UpdateArea()
    {
        if (_useRegion && _region is { } region)
            _areaSummary.Text = L10n.T($"Region • {region.Width} × {region.Height} px at {region.X}, {region.Y}");
        else if (_useRegion)
            _areaSummary.Text = L10n.T("No region selected yet.");
        else
        {
            var bounds = ScreenCapture.VirtualScreenBounds();
            _areaSummary.Text = L10n.T($"Full screen • {bounds.Width} × {bounds.Height} px");
        }
        UpdateStart();
    }

    private static string QualityText(RecordingQuality quality) => quality switch
    {
        RecordingQuality.Light => "Up to 720p at 30 fps; the smallest file.",
        RecordingQuality.High => "Up to 1080p at 60 fps; smoother motion.",
        RecordingQuality.Original => "The full region size at 30 fps; the largest file.",
        _ => "Up to 1080p at 30 fps; a good balance.",
    };

    private void UpdateQualityHint() => _qualityHint.Text = L10n.T(QualityText(_quality));

    private void UpdateStart()
    {
        _start.IsEnabled = ScreenRecorder.IsAvailable && (!_useRegion || _region != null);
    }

    private async void StartRecording()
    {
        if (_picking || _starting) return;
        if (_useRegion && _region is not { } region)
        {
            _status.Text = L10n.T("Select a region before recording.");
            _status.Foreground = Theme.Danger;
            return;
        }

        _starting = true;
        _start.IsEnabled = false;
        var bounds = _useRegion && _region is { } picked ? picked : ScreenCapture.VirtualScreenBounds();
        var options = new RecordingOptions
        {
            X = bounds.X,
            Y = bounds.Y,
            Width = bounds.Width,
            Height = bounds.Height,
            Quality = _quality,
            Audio = _audio,
            MicrophoneId = _microphoneId,
            ShowCursor = _showCursor,
            OutputFolder = Output.Downloads,
        };

        // Hide synchronously first, then let the desktop repaint without the window before ffmpeg
        // takes its first frame; otherwise the recorder window can appear at the start of the video.
        Hide();
        Close();
        await Task.Delay(160);
        try { await ScreenRecording.StartAsync(options); }
        catch (Exception e) { Log.Write($"Screen recording start error: {e}"); }
    }

    /// <summary>Renders the settings window for the documentation snapshot.</summary>
    internal static ScreenRecorderWindow MakePreview() => new();
}

/// <summary>
/// A small topmost bar shown while recording. It is non-layered so Windows can keep it out of the
/// capture, and it sits at the bottom of the monitor being recorded.
/// </summary>
public sealed class RecordingControlBar : Window
{
    private readonly ScreenRecorder _recorder;
    private readonly int _centerX;
    private readonly int _centerY;
    private readonly Action _stop;
    private readonly TextBlock _elapsed;
    private readonly TextBlock _status;
    private readonly Button _stopButton;
    private readonly System.Windows.Threading.DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private IntPtr _hwnd;
    private bool _allowClose;
    private bool _stopRequested;

    public RecordingControlBar(ScreenRecorder recorder, int centerX, int centerY, Action stop)
    {
        _recorder = recorder;
        _centerX = centerX;
        _centerY = centerY;
        _stop = stop;

        Title = "Recording";
        WindowStyle = WindowStyle.None;
        // Deliberately non-layered: WDA_EXCLUDEFROMCAPTURE only works on non-layered windows.
        AllowsTransparency = false;
        Background = Theme.Surface;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.Manual;
        this.Font("Theme.Font");
        FlowDirection = Theme.Direction;

        var dot = new System.Windows.Shapes.Ellipse
        {
            Width = 7,
            Height = 7,
            Fill = Theme.Danger,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 6, 0),
        };
        _elapsed = UI.Text("00:00", 11, FontWeights.SemiBold, Theme.Ink);
        _elapsed.FontFamily = Theme.Mono;
        _elapsed.MinWidth = 38;
        _status = UI.Text("Recording", 10.5, FontWeights.Medium, Theme.Muted);
        _status.Margin = new Thickness(7, 0, 0, 0);

        var label = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        label.Children.Add(dot);
        label.Children.Add(_elapsed);
        label.Children.Add(_status);

        _stopButton = UI.DangerButton("Stop", RequestStop, icon: "\uE71A", compact: true);
        _stopButton.Margin = new Thickness(10, 0, 0, 0);

        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(label);
        row.Children.Add(_stopButton);

        var shell = new Border
        {
            Background = Theme.Surface,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(9, 5, 7, 5),
            Cursor = Cursors.SizeAll,
            Child = row,
        }.Radius("Theme.RadiusLarge");
        shell.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ChangedButton != MouseButton.Left || IsInsideButton(e.OriginalSource as DependencyObject)) return;
            try
            {
                Activate();
                DragMove();
            }
            catch (InvalidOperationException) { }
        };
        Content = shell;

        _timer.Tick += (_, _) => Tick();
        SourceInitialized += (_, _) =>
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            Native.MakeActivatable(_hwnd);
            Native.RoundCorners(_hwnd, !Theme.IsGraphite);
            Native.RemoveWindowBorder(_hwnd);
            Native.SetWindowDisplayAffinity(_hwnd, Native.WDA_EXCLUDEFROMCAPTURE);
        };
        Loaded += (_, _) =>
        {
            UpdateLayout();
            PlaceBar();
            if (_hwnd != IntPtr.Zero)
                Native.SetWindowDisplayAffinity(_hwnd, Native.WDA_EXCLUDEFROMCAPTURE);
            _timer.Start();
        };
        Closing += (_, e) =>
        {
            if (_allowClose) return;
            e.Cancel = true;
        };
        Closed += (_, _) => _timer.Stop();
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                RequestStop();
            }
        };
    }

    private void PlaceBar()
    {
        if (_hwnd == IntPtr.Zero) return;
        var dpi = Native.GetDpiForWindow(_hwnd);
        var scale = dpi > 0 ? dpi / 96.0 : 1.0;
        var width = (int)Math.Ceiling(ActualWidth * scale);
        var height = (int)Math.Ceiling(ActualHeight * scale);
        var work = Native.WorkArea(_centerX, _centerY);
        var x = work.Left + (work.Right - work.Left - width) / 2;
        var y = work.Bottom - height - 28;
        x = Math.Clamp(x, work.Left + 4, Math.Max(work.Left + 4, work.Right - width - 4));
        y = Math.Clamp(y, work.Top + 4, Math.Max(work.Top + 4, work.Bottom - height - 4));
        Native.SetWindowPos(_hwnd, Native.HWND_TOPMOST, x, y, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
    }

    private void Tick()
    {
        _elapsed.Text = Format(_recorder.Elapsed);
        if (_stopRequested || _recorder.IsAlive) return;
        _stopRequested = true;
        _status.Text = L10n.T("Recorder stopped");
        _status.Foreground = Theme.Danger;
        _stopButton.IsEnabled = false;
        _stop();
    }

    private void RequestStop()
    {
        if (_stopRequested) return;
        _stopRequested = true;
        _stopButton.IsEnabled = false;
        _status.Text = L10n.T("Saving…");
        _status.Foreground = Theme.Muted;
        _timer.Stop();
        _stop();
    }

    private static bool IsInsideButton(DependencyObject? source)
    {
        while (source != null)
        {
            if (source is System.Windows.Controls.Primitives.ButtonBase) return true;
            source = source is Visual or System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(source)
                : LogicalTreeHelper.GetParent(source);
        }
        return false;
    }

    /// <summary>Closes the bar when the recording ends; ignores the guard that blocks a user close.</summary>
    public void CloseBar()
    {
        _allowClose = true;
        _timer.Stop();
        WindowLifecycle.CloseOnce(this);
    }

    private static string Format(TimeSpan elapsed) =>
        $"{(int)elapsed.TotalHours:00}:{elapsed.Minutes:00}:{elapsed.Seconds:00}";
}
