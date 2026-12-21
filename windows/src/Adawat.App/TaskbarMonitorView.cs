using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Adawat.App.Wheel;
using Adawat.Core;
using Path = System.Windows.Shapes.Path;

namespace Adawat.App;

/// <summary>
/// The taskbar strip. Three arrangements share the same dot and gestures:
/// Unified Dock (default) merges CPU/RAM/GPU/FPS into one capsule and keeps network and music compact;
/// Glyph Pills replaces sensor labels with small vector icons; Smart Focus shows one sensor anchored
/// on a chosen primary, optionally rotating with a pager and a floating detail panel. Unified Dock
/// and Glyph Pills put only the sensors inside a horizontal scroll viewport when space is tight.
/// </summary>
internal sealed class TaskbarMonitorView : Grid
{
    private const double DragUp = 18;
    private const double MoreWidth = 38;          // 34 pill + 2/2 margins
    private const double CompactNetMin = 80;      // pill width; total with margins is 84
    private const double CompactMusicWidth = 80;  // pill width
    private const double SoloMusicWidth = 54;     // glyph-mode play/pause pill
    private const double GlyphIconSize = 12;
    private const double GlyphGap = 2.5;
    private const double GlyphPadding = 1;        // per side
    private const double DockBaseSegment = 37;
    private const double FocusBaseWidth = 64;
    private const double SensorMinWidth = 56;     // narrowest useful scroll viewport for sensors
    private const double NetworkCompactChrome = 27; // border 2 + padding 12 + child margin 2 + arrow 7 + gap 4
    private const double NetworkPanelWidth = 304;
    private const int NetworkTopCount = 3;

    private static readonly string[] SensorLabels = ["CPU", "RAM", "GPU", "FPS", "DISK"];
    private static readonly string[] SensorIcons = ["cpu", "ram", "gpu", "fps", "disk"];
    private const int SensorCount = 5;

    /// <summary>The storage caption follows the selection: its drive letter, or NVMe/SSD for a whole physical disk.</summary>
    private static string SensorLabel(int index)
    {
        if (index != 4) return SensorLabels[index];
        var storage = StorageMonitor.Selected();
        return storage is null ? SensorLabels[4] : StorageMonitor.DisplayName(storage);
    }

    private sealed class Widget
    {
        public required FrameworkElement Element { get; init; }
        public double Width { get; set; }
        public bool Enabled { get; set; }
        public bool Folded { get; set; }
        public bool DockSegment { get; init; }
        public int SegmentIndex { get; init; } = -1;
        public Func<string> Summary { get; init; } = () => "";
    }

    private readonly TaskbarLayout? _layoutOverride;
    private TaskbarLayout _layout = TaskbarLayout.UnifiedDock;
    private TaskbarLayout? _builtLayout;
    private double _valueSize = 10.5;
    private double _rateSize = 9.5;
    private double[] _dockSegmentWidths = [.. Enumerable.Repeat(DockBaseSegment, SensorCount)];
    private double _focusPillWidth = FocusBaseWidth;

    private readonly StackPanel _row;
    private readonly Border _morePill;
    private readonly List<Widget> _widgets = [];
    private readonly Widget?[] _sensorWidgets = new Widget?[SensorCount];
    private readonly bool[] _sensorEnabled = new bool[SensorCount];
    private readonly string[] _sensorValues = ["—", "—", "—", "—", "—"];
    private readonly string[] _sensorTips = ["", "", "", "", ""];

    private Widget _networkWidget = null!;
    private Widget _musicWidget = null!;
    private Widget? _focusWidget;
    private Border _dotPill = null!;

    private Border _networkPill = null!;
    private TextBlock _netUp = null!;
    private TextBlock _netDown = null!;
    private Popup? _networkPopup;
    private Border? _networkPanel;
    private Border? _blockerButton;
    private TextBlock? _blockerIcon;
    private bool _blockerHover;
    private TextBlock? _networkAdapter;
    private TextBlock? _networkDown;
    private TextBlock? _networkUp;
    private TextBlock? _networkTodayDown;
    private TextBlock? _networkTodayUp;
    private TextBlock? _networkEmpty;
    private TextBlock? _networkMode;
    private readonly Border?[] _networkProgramRows = new Border?[NetworkTopCount];
    private readonly Image?[] _networkProgramIcons = new Image?[NetworkTopCount];
    private readonly TextBlock?[] _networkProgramFallbacks = new TextBlock?[NetworkTopCount];
    private readonly TextBlock?[] _networkProgramNames = new TextBlock?[NetworkTopCount];
    private readonly TextBlock?[] _networkProgramDown = new TextBlock?[NetworkTopCount];
    private readonly TextBlock?[] _networkProgramUp = new TextBlock?[NetworkTopCount];
    private readonly string?[] _networkProgramPaths = new string?[NetworkTopCount];
    private readonly DispatcherTimer _networkOpenTimer;
    private readonly DispatcherTimer _networkCloseTimer;

    private Border _musicPill = null!;
    private TextBlock _playGlyph = null!;
    private Border? _musicPrev;
    private Border? _musicNext;
    private ColumnDefinition? _musicFillColumn;
    private ColumnDefinition? _musicRestColumn;
    private string _musicText = "0/0";
    private bool _musicHover;

    private Border _dockPill = null!;
    private Border?[]? _dockSegments;
    private Border?[]? _dockDividers;
    private TextBlock _cpuValue = null!;
    private TextBlock _ramValue = null!;
    private TextBlock _gpuValue = null!;
    private TextBlock _fpsValue = null!;
    private TextBlock? _storageCaption;
    private readonly List<TextBlock> _diskReadValues = [];
    private readonly List<TextBlock> _diskWriteValues = [];
    private string _diskRead = "R —";
    private string _diskWrite = "W —";

    private StackPanel? _sensorStrip;
    private StackPanel? _dockStack;
    private List<int> _sensorDisplayOrder = [0, 1, 2, 3, 4];
    private Grid? _sensorHost;
    private Border? _sensorClip;
    private Border? _sensorTrack;
    private Border? _sensorThumb;
    private TranslateTransform? _sensorTransform;
    private double _sensorOffset;
    private double _sensorViewportWidth;
    private double _sensorContentWidth;
    private bool _sensorScrollable;
    private bool _sensorPressing;
    private bool _sensorPanMoved;
    private double _sensorPressX;
    private double _sensorPressY;
    private bool _sensorPanning;
    private double _sensorPanStartX;
    private double _sensorPanStartOffset;
    private bool _sensorThumbDragging;
    private double _sensorThumbStartX;
    private double _sensorThumbStartOffset;

    private Border? _focusPill;
    private TextBlock? _focusLabel;
    private TextBlock? _focusValue;
    private StackPanel? _focusPair;
    private TextBlock? _focusRead;
    private TextBlock? _focusWrite;
    private readonly Border?[] _focusDots = new Border?[SensorCount];
    private readonly TextBlock?[] _detailValues = new TextBlock?[SensorCount];
    private readonly TextBlock?[] _detailCaptions = new TextBlock?[SensorCount];
    private readonly Border?[] _detailCards = new Border?[SensorCount];
    private Popup? _focusPopup;
    private Border? _focusPanel;
    private int _focusIndex;
    private bool _focusPinned;
    private DateTime _focusLastAdvance = DateTime.UtcNow;
    private SmartFocusSensor? _configuredFocusSensor;
    private bool? _configuredFocusRotate;
    private readonly DispatcherTimer _focusCloseTimer;

    private readonly DispatcherTimer _timer;
    private bool _subscribed;
    private Point? _pressed;
    private bool _dragged;

    public TaskbarMonitorView(TaskbarLayout? layoutOverride = null)
    {
        _layoutOverride = layoutOverride;
        FlowDirection = FlowDirection.LeftToRight;
        Background = Brushes.Transparent;
        AllowDrop = true;
        Height = TaskbarMonitor.BarHeight;

        _row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        Children.Add(_row);

        _morePill = Capsule(MoreWidth - 4, "Widgets folded to fit the taskbar");
        _morePill.Child = ValueText(12, "⋯");
        _morePill.Cursor = Cursors.Hand;
        _morePill.MouseLeftButtonUp += (_, e) => { OpenMoreMenu(); e.Handled = true; };
        _morePill.MouseRightButtonUp += (_, e) => { OpenMoreMenu(); e.Handled = true; };
        _morePill.Visibility = Visibility.Collapsed;

        DragOver += OnDragOver;
        Drop += OnDrop;

        _focusCloseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
        _focusCloseTimer.Tick += (_, _) =>
        {
            _focusCloseTimer.Stop();
            if (_focusPill?.IsMouseOver == true || _focusPanel?.IsMouseOver == true) return;
            CloseFocusPanel();
        };

        // The hover panel deliberately answers faster than a native tooltip: a short intent delay
        // avoids flicker while moving across the strip, and a slightly longer close grace lets the
        // pointer travel from the capsule into the popup.
        _networkOpenTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(110) };
        _networkOpenTimer.Tick += (_, _) =>
        {
            _networkOpenTimer.Stop();
            if (_networkPill.IsMouseOver || _networkPanel?.IsMouseOver == true) ShowNetworkPopup();
        };
        _networkCloseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(160) };
        _networkCloseTimer.Tick += (_, _) =>
        {
            _networkCloseTimer.Stop();
            if (_networkPill.IsMouseOver || _networkPanel?.IsMouseOver == true) return;
            CloseNetworkPopup();
        };

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _timer.Tick += (_, _) => Update();

        Configure();
        Update();
    }

    public void Start()
    {
        Update();
        if (!_timer.IsEnabled) _timer.Start();
        FirewallStatusCache.Start();
        if (_subscribed) return;
        _subscribed = true;
        FirewallStatusCache.Changed += OnFirewallStatusChanged;
        MusicLibrary.Changed += UpdateMusic;
        MusicPlayer.Changed += UpdateMusic;
        NetworkMonitor.Sampled += OnNetworkSampled;
    }

    public void Stop()
    {
        _timer.Stop();
        _focusCloseTimer.Stop();
        CloseFocusPanel();
        _networkOpenTimer.Stop();
        _networkCloseTimer.Stop();
        CloseNetworkPopup();
        FirewallStatusCache.Changed -= OnFirewallStatusChanged;
        if (!_subscribed) return;
        _subscribed = false;
        MusicLibrary.Changed -= UpdateMusic;
        MusicPlayer.Changed -= UpdateMusic;
        NetworkMonitor.Sampled -= OnNetworkSampled;
    }

    /// <summary>Refreshes the network capsule and hover panel as soon as the sampler publishes a tick.</summary>
    private void OnNetworkSampled()
    {
        if (!_subscribed || Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            if (_subscribed) UpdateNetwork();
        }));
    }

    /// <summary>Repaints the blocker status icon after an off-thread firewall state refresh.</summary>
    private void OnFirewallStatusChanged()
    {
        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
        try
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                if (_networkPanel is not null) UpdateBlockerBadge();
            }));
        }
        catch (InvalidOperationException)
        {
        }
    }

    /// <summary>Builds the row for a layout, or clears up when the layout is unchanged.</summary>
    private void Rebuild(TaskbarLayout layout)
    {
        CloseFocusPanel();
        _focusCloseTimer.Stop();
        _networkOpenTimer.Stop();
        _networkCloseTimer.Stop();
        CloseNetworkPopup();
        if (_networkPopup is not null)
        {
            _networkPopup.Child = null;
            _networkPopup = null;
        }
        _networkPanel = null;
        _networkAdapter = null;
        _networkDown = null;
        _networkUp = null;
        _networkTodayDown = null;
        _networkTodayUp = null;
        _networkEmpty = null;
        _networkMode = null;
        _blockerButton = null;
        _blockerIcon = null;
        _blockerHover = false;
        for (var i = 0; i < NetworkTopCount; i++)
        {
            _networkProgramRows[i] = null;
            _networkProgramIcons[i] = null;
            _networkProgramFallbacks[i] = null;
            _networkProgramNames[i] = null;
            _networkProgramDown[i] = null;
            _networkProgramUp[i] = null;
            _networkProgramPaths[i] = null;
        }
        if (_focusPopup is not null)
        {
            _focusPopup.IsOpen = false;
            _focusPopup.Child = null;
            _focusPopup = null;
        }
        _focusPanel = null;
        _focusPill = null;
        _focusLabel = null;
        _focusValue = null;
        _focusPair = null;
        _focusRead = null;
        _focusWrite = null;
        _focusWidget = null;
        _diskReadValues.Clear();
        _diskWriteValues.Clear();
        _sensorStrip = null;
        _dockStack = null;
        _sensorHost = null;
        _sensorClip = null;
        _sensorTrack = null;
        _sensorThumb = null;
        _sensorTransform = null;
        _storageCaption = null;
        _sensorOffset = 0;
        _sensorViewportWidth = 0;
        _sensorContentWidth = 0;
        _sensorScrollable = false;
        _sensorPanning = false;
        _sensorPressing = false;
        _sensorPanMoved = false;
        _sensorThumbDragging = false;
        _configuredFocusSensor = null;
        _configuredFocusRotate = null;
        _dockPill = null!;
        _dockSegments = null;
        _dockDividers = null;
        for (var i = 0; i < SensorCount; i++)
        {
            _sensorWidgets[i] = null;
            _focusDots[i] = null;
            _detailValues[i] = null;
            _detailCaptions[i] = null;
            _detailCards[i] = null;
        }
        _widgets.Clear();
        _builtLayout = layout;
        _layout = layout;
        _musicPrev = null;
        _musicNext = null;
        _musicFillColumn = null;
        _musicRestColumn = null;
        _row.Children.Clear();

        BuildDot();
        BuildNetwork();
        BuildMusic();
        switch (layout)
        {
            case TaskbarLayout.GlyphPills:
                BuildGlyphSensors();
                break;
            case TaskbarLayout.SmartFocus:
                BuildFocusSlot();
                break;
            default:
                BuildDockSensors();
                break;
        }
        _row.Children.Add(_morePill);
        _focusIndex = 0;
        _focusPinned = false;
        _focusLastAdvance = DateTime.UtcNow;
    }

    private void BuildDot()
    {
        var dot = new Ellipse { Width = 9, Height = 9, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        dot.SetResourceReference(Shape.FillProperty, "Theme.Accent");
        _dotPill = Capsule(TaskbarMonitor.DotWidth - 4, "Adawat — click for the menu, drag up for the Quick Wheel");
        _dotPill.Child = dot;
        _dotPill.Margin = new Thickness(2, 4, 2, 4);
        _dotPill.Cursor = Cursors.Hand;
        _dotPill.MouseLeftButtonDown += OnDotDown;
        _dotPill.MouseMove += OnDotMove;
        _dotPill.MouseLeftButtonUp += OnDotUp;
        _dotPill.MouseRightButtonUp += (_, e) => { OpenMenu(); e.Handled = true; };
        _dotPill.MouseEnter += (_, _) => Hover(_dotPill, true);
        _dotPill.MouseLeave += (_, _) => Hover(_dotPill, false);
        _dotPill.AllowDrop = true;
        _dotPill.DragOver += OnDragOver;
        _dotPill.Drop += OnDrop;
        _row.Children.Add(_dotPill);
    }

    private void BuildNetwork()
    {
        _netUp = ValueText(9.5);
        _netDown = MutedText(9.5);
        _networkPill = Capsule(CompactNetMin, "");
        var networkRows = new Grid();
        networkRows.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        networkRows.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        AddRateRow(networkRows, 0, Arrow(true), _netUp);
        AddRateRow(networkRows, 1, Arrow(false), _netDown);
        _networkPill.Child = new Grid { Margin = new Thickness(1, 1, 1, 1), Children = { networkRows } };
        _networkPill.Padding = new Thickness(6, 0, 6, 0);
        _networkPill.Cursor = Cursors.Hand;
        _networkPill.MouseLeftButtonUp += (_, e) => { CloseNetworkPopup(); NetworkWindow.Present(); e.Handled = true; };
        _networkPill.MouseEnter += (_, _) =>
        {
            _networkCloseTimer.Stop();
            _networkOpenTimer.Stop();
            _networkOpenTimer.Start();
        };
        _networkPill.MouseLeave += (_, _) =>
        {
            _networkOpenTimer.Stop();
            ScheduleNetworkPopupClose();
        };
        _networkWidget = new Widget
        {
            Element = _networkPill,
            Width = CompactNetMin + 4,
            Summary = () => $"Network  ↓ {_netDown.Text}  ↑ {_netUp.Text}",
        };
        _widgets.Add(_networkWidget);
        _row.Children.Add(_networkPill);
        BuildNetworkPanel();
    }

    /// <summary>A rich hover panel rather than the native text tooltip: live adapter totals plus top programs.</summary>
    private void BuildNetworkPanel()
    {
        var panel = new Border
        {
            Width = NetworkPanelWidth,
            Padding = new Thickness(14, 13, 14, 11),
            BorderThickness = new Thickness(1),
            Effect = new DropShadowEffect { BlurRadius = 30, ShadowDepth = 8, Direction = 270, Opacity = 0.3, Color = Colors.Black },
        };
        panel.SetResourceReference(Border.BackgroundProperty, "Theme.Surface");
        panel.SetResourceReference(Border.BorderBrushProperty, "Theme.LineStrong");
        panel.SetResourceReference(Border.CornerRadiusProperty, "Theme.RadiusMedium");
        panel.MouseEnter += (_, _) =>
        {
            _networkOpenTimer.Stop();
            _networkCloseTimer.Stop();
        };
        panel.MouseLeave += (_, _) => ScheduleNetworkPopupClose();

        var stack = new StackPanel();

        var header = new Grid { Height = 24 };
        var blocker = new Border
        {
            Width = 24, Height = 24, CornerRadius = new CornerRadius(6), Background = Brushes.Transparent,
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center,
            Cursor = Cursors.Hand, ToolTip = "Checking program blocker status...",
        };
        var blockerGlyph = UI.Icon("\uE72E", 14, Theme.Muted);
        blocker.Child = blockerGlyph;
        blocker.MouseEnter += (_, _) =>
        {
            _blockerHover = true;
            ApplyBlockerBackground();
        };
        blocker.MouseLeave += (_, _) =>
        {
            _blockerHover = false;
            ApplyBlockerBackground();
        };
        blocker.MouseLeftButtonUp += (_, e) =>
        {
            CloseNetworkPopup();
            NetworkProgramsWindow.Present();
            e.Handled = true;
        };
        _blockerButton = blocker;
        _blockerIcon = blockerGlyph;
        header.Children.Add(blocker);
        stack.Children.Add(header);

        _networkAdapter = ValueText(14.5);
        _networkAdapter.Text = "No network adapter";
        _networkAdapter.TextTrimming = TextTrimming.CharacterEllipsis;
        _networkAdapter.HorizontalAlignment = HorizontalAlignment.Stretch;
        _networkAdapter.TextAlignment = TextAlignment.Center;
        _networkAdapter.Margin = new Thickness(2, 2, 2, 10);
        stack.Children.Add(_networkAdapter);

        Border RateCard(string label, bool up, out TextBlock value)
        {
            var captionRow = new StackPanel { Orientation = Orientation.Horizontal };
            captionRow.Children.Add(Arrow(up));
            var caption = MutedText(8.5);
            caption.Text = label;
            caption.FontWeight = FontWeights.SemiBold;
            captionRow.Children.Add(caption);
            value = ValueText(15);
            value.Text = "0 B/s";
            value.Margin = new Thickness(0, 4, 0, 0);
            var content = new StackPanel();
            content.Children.Add(captionRow);
            content.Children.Add(value);
            var card = new Border { Padding = new Thickness(10, 8, 10, 8), BorderThickness = new Thickness(1), Child = content };
            card.SetResourceReference(Border.BackgroundProperty, "Theme.Surface2");
            card.SetResourceReference(Border.BorderBrushProperty, "Theme.Line");
            card.SetResourceReference(Border.CornerRadiusProperty, "Theme.RadiusSmall");
            return card;
        }

        var rates = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        rates.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        rates.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var downCard = RateCard("DOWNLOAD", false, out var downValue);
        downCard.Margin = new Thickness(0, 0, 4, 0);
        _networkDown = downValue;
        var upCard = RateCard("UPLOAD", true, out var upValue);
        upCard.Margin = new Thickness(4, 0, 0, 0);
        _networkUp = upValue;
        rates.Children.Add(downCard);
        Grid.SetColumn(upCard, 1);
        rates.Children.Add(upCard);
        stack.Children.Add(rates);

        _networkTodayDown = ValueText(11.5);
        _networkTodayUp = ValueText(11.5);
        var todayLabel = MutedText(8.5);
        todayLabel.Text = "TODAY";
        todayLabel.FontWeight = FontWeights.SemiBold;
        var todayDown = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        todayDown.Children.Add(Arrow(false));
        todayDown.Children.Add(_networkTodayDown);
        var todayUp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        todayUp.Children.Add(Arrow(true));
        todayUp.Children.Add(_networkTodayUp);
        var todayGrid = new Grid();
        todayGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        todayGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        todayGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        todayGrid.Children.Add(todayLabel);
        Grid.SetColumn(todayDown, 1);
        todayGrid.Children.Add(todayDown);
        Grid.SetColumn(todayUp, 2);
        todayGrid.Children.Add(todayUp);
        var todayStrip = new Border { Padding = new Thickness(10, 7, 10, 7), BorderThickness = new Thickness(1), Child = todayGrid };
        todayStrip.SetResourceReference(Border.BackgroundProperty, "Theme.Surface2");
        todayStrip.SetResourceReference(Border.BorderBrushProperty, "Theme.Line");
        todayStrip.SetResourceReference(Border.CornerRadiusProperty, "Theme.RadiusSmall");
        stack.Children.Add(todayStrip);

        var separator = new Border { Height = 1, Margin = new Thickness(0, 10, 0, 10) };
        separator.SetResourceReference(Border.BackgroundProperty, "Theme.Line");
        stack.Children.Add(separator);

        var topHeader = MutedText(9.5);
        topHeader.Text = "TOP PROGRAMS";
        topHeader.FontWeight = FontWeights.SemiBold;
        var programMode = MutedText(8.5);
        programMode.Text = "TCP only";
        programMode.FontWeight = FontWeights.SemiBold;
        programMode.HorizontalAlignment = HorizontalAlignment.Right;
        programMode.ToolTip = "Live per-program rates come from TCP connections only. Turn on Advanced mode in Network Programs to include UDP.";
        _networkMode = programMode;
        var programHeader = new Grid { Margin = new Thickness(2, 0, 2, 6) };
        programHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        programHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        programHeader.Children.Add(topHeader);
        Grid.SetColumn(programMode, 1);
        programHeader.Children.Add(programMode);
        stack.Children.Add(programHeader);

        var programs = new StackPanel();
        for (var i = 0; i < NetworkTopCount; i++)
        {
            var iconImage = new Image { Width = 18, Height = 18, Stretch = Stretch.Uniform, Visibility = Visibility.Collapsed };
            RenderOptions.SetBitmapScalingMode(iconImage, BitmapScalingMode.HighQuality);
            var fallback = new TextBlock
            {
                Text = "\uE774",
                FontFamily = Theme.Icons,
                FontSize = 13,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            fallback.SetResourceReference(TextBlock.ForegroundProperty, "Theme.Accent");
            var iconHost = new Grid();
            iconHost.Children.Add(fallback);
            iconHost.Children.Add(iconImage);
            var tile = new Border
            {
                Width = 28,
                Height = 28,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 9, 0),
                Child = iconHost,
            };
            tile.SetResourceReference(Border.BackgroundProperty, "Theme.Field");
            tile.SetResourceReference(Border.CornerRadiusProperty, "Theme.RadiusSmall");

            var name = ValueText(12);
            name.TextTrimming = TextTrimming.CharacterEllipsis;
            name.VerticalAlignment = VerticalAlignment.Center;
            name.Margin = new Thickness(0, 0, 8, 0);

            var downText = ValueText(9.5);
            downText.HorizontalAlignment = HorizontalAlignment.Right;
            var upText = ValueText(9.5);
            upText.HorizontalAlignment = HorizontalAlignment.Right;
            var downRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            downRow.Children.Add(Arrow(false));
            downRow.Children.Add(downText);
            var upRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            upRow.Children.Add(Arrow(true));
            upRow.Children.Add(upText);
            var rateColumn = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            rateColumn.Children.Add(downRow);
            rateColumn.Children.Add(upRow);

            var rowGrid = new Grid();
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            rowGrid.Children.Add(tile);
            Grid.SetColumn(name, 1);
            rowGrid.Children.Add(name);
            Grid.SetColumn(rateColumn, 2);
            rowGrid.Children.Add(rateColumn);

            var row = new Border
            {
                Padding = new Thickness(8, 6, 9, 6),
                Margin = new Thickness(0, 0, 0, 4),
                BorderThickness = new Thickness(1),
                Visibility = Visibility.Collapsed,
                Child = rowGrid,
            };
            row.SetResourceReference(Border.BackgroundProperty, "Theme.Surface2");
            row.SetResourceReference(Border.BorderBrushProperty, "Theme.Line");
            row.SetResourceReference(Border.CornerRadiusProperty, "Theme.RadiusSmall");
            _networkProgramRows[i] = row;
            _networkProgramIcons[i] = iconImage;
            _networkProgramFallbacks[i] = fallback;
            _networkProgramNames[i] = name;
            _networkProgramDown[i] = downText;
            _networkProgramUp[i] = upText;
            programs.Children.Add(row);
        }
        _networkEmpty = MutedText(11.5);
        _networkEmpty.Text = "Measuring live traffic...";
        _networkEmpty.HorizontalAlignment = HorizontalAlignment.Center;
        _networkEmpty.Margin = new Thickness(0, 16, 0, 16);
        programs.Children.Add(_networkEmpty);
        stack.Children.Add(programs);

        var footerText = MutedText(10);
        footerText.Text = "Open Network details";
        var footer = new Border
        {
            Padding = new Thickness(4, 6, 4, 5),
            Margin = new Thickness(0, 4, 0, 0),
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            Child = footerText,
            ToolTip = "Open the full Network window",
        };
        footer.SetResourceReference(Border.CornerRadiusProperty, "Theme.RadiusSmall");
        footer.MouseEnter += (_, _) => footer.SetResourceReference(Border.BackgroundProperty, "Theme.AccentSoft");
        footer.MouseLeave += (_, _) => footer.Background = Brushes.Transparent;
        footer.MouseLeftButtonUp += (_, e) =>
        {
            CloseNetworkPopup();
            NetworkWindow.Present();
            e.Handled = true;
        };
        stack.Children.Add(footer);

        panel.Child = stack;
        _networkPanel = panel;
        _networkPopup = new Popup
        {
            PlacementTarget = _networkPill,
            Placement = PlacementMode.Top,
            VerticalOffset = -10,
            AllowsTransparency = true,
            StaysOpen = true,
            Focusable = false,
            PopupAnimation = PopupAnimation.None,
            Child = panel,
        };
    }

    private void ShowNetworkPopup()
    {
        if (_networkPill.Visibility != Visibility.Visible || _networkPopup is null || _networkPanel is null) return;
        UpdateNetworkPopup();
        if (_networkPill.ActualWidth > 0)
            _networkPopup.HorizontalOffset = (_networkPill.ActualWidth - _networkPanel.Width) / 2;
        _networkPopup.IsOpen = true;
    }

    private void ScheduleNetworkPopupClose()
    {
        if (_networkPopup?.IsOpen != true) return;
        _networkCloseTimer.Stop();
        _networkCloseTimer.Start();
    }

    private void CloseNetworkPopup()
    {
        _networkOpenTimer.Stop();
        _networkCloseTimer.Stop();
        if (_networkPopup is not null) _networkPopup.IsOpen = false;
    }

    internal Border? DetachNetworkPanel()
    {
        _networkOpenTimer.Stop();
        _networkCloseTimer.Stop();
        CloseNetworkPopup();
        var panel = _networkPanel;
        if (_networkPopup is not null)
        {
            _networkPopup.Child = null;
            _networkPopup = null;
        }
        _networkPanel = null;
        return panel;
    }

    private void BuildMusic()
    {
        var compact = _layout != TaskbarLayout.GlyphPills;
        var buttonWidth = compact ? 17.0 : 15.0;
        var glyphSize = compact ? 9.5 : 9.0;
        var previous = TinyButton("\uE892", "Previous track", () => { MusicPlayer.Previous(); UpdateMusic(); }, buttonWidth, glyphSize);
        var play = TinyButton("\uE768", "Play or pause", () => { MusicPlayer.PlayPause(); UpdateMusic(); }, buttonWidth, glyphSize);
        _playGlyph = play.Glyph;
        _playGlyph.SetResourceReference(TextBlock.ForegroundProperty, "Theme.Accent");
        var next = TinyButton("\uE893", "Next track", () => { MusicPlayer.Next(); UpdateMusic(); }, buttonWidth, glyphSize);
        _musicPrev = previous.Button;
        _musicNext = next.Button;
        var transport = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 2),
        };
        transport.Children.Add(previous.Button);
        transport.Children.Add(play.Button);
        transport.Children.Add(next.Button);

        var inset = compact ? 2.0 : 4.0;
        var trackBack = new Border { Height = 2, CornerRadius = new CornerRadius(1), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(inset, 0, inset, 2) };
        trackBack.SetResourceReference(Border.BackgroundProperty, "Theme.Line");
        _musicFillColumn = new ColumnDefinition { Width = new GridLength(0, GridUnitType.Star) };
        _musicRestColumn = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) };
        var fillHost = new Grid { Height = 2, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(inset, 0, inset, 2), ClipToBounds = true };
        fillHost.ColumnDefinitions.Add(_musicFillColumn);
        fillHost.ColumnDefinitions.Add(_musicRestColumn);
        var fill = new Border { Height = 2, HorizontalAlignment = HorizontalAlignment.Stretch };
        fill.SetResourceReference(Border.BackgroundProperty, "Theme.Accent");
        fillHost.Children.Add(fill);
        var musicProgress = new Grid();
        musicProgress.Children.Add(trackBack);
        musicProgress.Children.Add(fillHost);

        var musicContent = new Grid();
        musicContent.Children.Add(transport);
        musicContent.Children.Add(musicProgress);
        var pillWidth = compact ? CompactMusicWidth : SoloMusicWidth;
        _musicPill = Capsule(pillWidth, "Music - click to open the player, or drop audio or video files here");
        _musicPill.Padding = new Thickness(compact ? 6 : 0, 0, compact ? 6 : 0, 0);
        _musicPill.Child = musicContent;
        _musicPill.Cursor = Cursors.Hand;
        _musicPill.MouseLeftButtonUp += (_, e) => { MusicWindow.Present(); e.Handled = true; };
        _musicPill.MouseEnter += (_, _) => { _musicHover = true; Hover(_musicPill, true); UpdateSoloTransport(); };
        _musicPill.MouseLeave += (_, _) => { _musicHover = false; Hover(_musicPill, false); UpdateSoloTransport(); };
        _musicPill.AllowDrop = true;
        _musicPill.DragOver += OnMusicDragOver;
        _musicPill.Drop += OnMusicDrop;
        _musicWidget = new Widget
        {
            Element = _musicPill,
            Width = pillWidth + 4,
            Summary = () => $"Music  {_musicText}",
        };
        _widgets.Add(_musicWidget);
        _row.Children.Add(_musicPill);
    }

    private void CreateSensorViewport()
    {
        _sensorStrip = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        _sensorTransform = new TranslateTransform();
        _sensorStrip.RenderTransform = _sensorTransform;
        // The strip is wider than the viewport, so it lives inside a Canvas: a Canvas measures
        // children at their full desired width and keeps the clipping rectangle on the fixed
        // viewport Border. Without it the Border squeezes the strip and its layout clip travels
        // with the scroll transform, cutting the last sensor off at the wrong place.
        var canvas = new Canvas();
        canvas.Children.Add(_sensorStrip);
        _sensorClip = new Border { ClipToBounds = true, Child = canvas, Background = Brushes.Transparent };
        _sensorTrack = new Border
        {
            Height = 3,
            CornerRadius = new CornerRadius(1.5),
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(4, 0, 4, 1),
            Visibility = Visibility.Collapsed,
            IsHitTestVisible = false,
        };
        _sensorTrack.SetResourceReference(Border.BackgroundProperty, "Theme.Line");
        _sensorThumb = new Border
        {
            Height = 3,
            CornerRadius = new CornerRadius(1.5),
            VerticalAlignment = VerticalAlignment.Bottom,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(4, 0, 0, 1),
            Visibility = Visibility.Collapsed,
            Cursor = Cursors.Hand,
        };
        _sensorThumb.SetResourceReference(Border.BackgroundProperty, "Theme.LineStrong");
        _sensorThumb.MouseLeftButtonDown += OnSensorThumbDown;
        _sensorThumb.MouseMove += OnSensorThumbMove;
        _sensorThumb.MouseLeftButtonUp += OnSensorThumbUp;
        _sensorThumb.LostMouseCapture += (_, _) => EndSensorThumbDrag();
        _sensorThumb.MouseEnter += (_, _) =>
        {
            if (_sensorThumb is not null && !_sensorThumbDragging)
                _sensorThumb.SetResourceReference(Border.BackgroundProperty, "Theme.Accent");
        };
        _sensorThumb.MouseLeave += (_, _) =>
        {
            if (_sensorThumb is not null && !_sensorThumbDragging)
                _sensorThumb.SetResourceReference(Border.BackgroundProperty, "Theme.LineStrong");
        };

        _sensorHost = new Grid
        {
            Height = TaskbarMonitor.BarHeight,
            VerticalAlignment = VerticalAlignment.Center,
            Background = Brushes.Transparent,
            Visibility = Visibility.Collapsed,
        };
        _sensorHost.Children.Add(_sensorClip);
        _sensorHost.Children.Add(_sensorTrack);
        _sensorHost.Children.Add(_sensorThumb);
        _sensorHost.MouseWheel += OnSensorWheel;
        _sensorHost.MouseLeftButtonDown += OnSensorMouseDown;
        _sensorHost.MouseMove += OnSensorMouseMove;
        _sensorHost.MouseLeftButtonUp += OnSensorMouseUp;
        _sensorHost.LostMouseCapture += (_, _) => EndSensorPan();
        _row.Children.Add(_sensorHost);
    }

    private void BuildDockSensors()
    {
        CreateSensorViewport();
        _dockPill = Capsule(0, "");
        _dockPill.Padding = new Thickness(0);
        var stack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _dockStack = stack;
        _dockPill.Child = stack;
        _dockSegments = new Border?[SensorCount];
        _dockDividers = new Border?[SensorCount];

        for (var i = 0; i < SensorCount; i++)
        {
            var segment = new Border { Width = _dockSegmentWidths[i], Background = Brushes.Transparent };
            var grid = new Grid();
            {
                var divider = new Border { Width = 1, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Stretch, Margin = new Thickness(0, 7, 0, 7), Visibility = Visibility.Collapsed };
                divider.SetResourceReference(Border.BackgroundProperty, "Theme.Line");
                _dockDividers[i] = divider;
                grid.Children.Add(divider);
            }
            var content = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            if (i == 4)
            {
                // Read above write keeps the disk pair inside one narrow column instead of a wide
                // "read/write" line; the caption is dropped so both rows fit the 32px capsule.
                var read = ValueText(_rateSize);
                read.Text = _diskRead;
                read.HorizontalAlignment = HorizontalAlignment.Center;
                var write = ValueText(_rateSize);
                write.Text = _diskWrite;
                write.HorizontalAlignment = HorizontalAlignment.Center;
                content.Children.Add(read);
                content.Children.Add(write);
                _diskReadValues.Add(read);
                _diskWriteValues.Add(write);
            }
            else
            {
                var caption = MutedText(6);
                caption.Text = SensorLabel(i);
                if (i == 4) _storageCaption = caption;
                caption.FontWeight = FontWeights.SemiBold;
                caption.HorizontalAlignment = HorizontalAlignment.Center;
                var value = ValueText(_valueSize);
                value.Text = "—";
                value.HorizontalAlignment = HorizontalAlignment.Center;
                content.Children.Add(caption);
                content.Children.Add(value);
                switch (i)
                {
                    case 0: _cpuValue = value; break;
                    case 1: _ramValue = value; break;
                    case 2: _gpuValue = value; break;
                    default: _fpsValue = value; break;
                }
            }
            grid.Children.Add(content);
            segment.Child = grid;
            stack.Children.Add(segment);
            _dockSegments[i] = segment;
            var widget = new Widget
            {
                Element = segment,
                DockSegment = true,
                SegmentIndex = i,
                Summary = () => $"{SensorLabel(i)}  {_sensorValues[i]}",
            };
            _sensorWidgets[i] = widget;
            _widgets.Add(widget);
        }
        _sensorStrip!.Children.Add(_dockPill);
    }

    private void BuildGlyphSensors()
    {
        CreateSensorViewport();
        for (var i = 0; i < SensorCount; i++)
        {
            var icon = SensorIcon(SensorIcons[i]);
            var content = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            content.Children.Add(icon);
            content.Children.Add(new Border { Width = GlyphGap });
            if (i == 4)
            {
                // Stacked read/write rows keep the widest sensor to about one short number wide.
                var pair = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                var read = ValueText(_rateSize);
                read.Text = _diskRead;
                var write = ValueText(_rateSize);
                write.Text = _diskWrite;
                pair.Children.Add(read);
                pair.Children.Add(write);
                content.Children.Add(pair);
                _diskReadValues.Add(read);
                _diskWriteValues.Add(write);
            }
            else
            {
                var value = ValueText(_valueSize);
                value.Text = "—";
                content.Children.Add(value);
                switch (i)
                {
                    case 0: _cpuValue = value; break;
                    case 1: _ramValue = value; break;
                    case 2: _gpuValue = value; break;
                    default: _fpsValue = value; break;
                }
            }
            var pill = Capsule(0, SensorLabel(i));
            pill.Padding = new Thickness(GlyphPadding, 0, GlyphPadding, 0);
            pill.Child = content;
            var widget = new Widget
            {
                Element = pill,
                Summary = () => $"{SensorLabel(i)}  {_sensorValues[i]}",
            };
            _sensorWidgets[i] = widget;
            _widgets.Add(widget);
            _sensorStrip!.Children.Add(pill);
        }
    }

    private void BuildFocusSlot()
    {
        var label = MutedText(6.5);
        label.Text = "CPU";
        label.FontWeight = FontWeights.SemiBold;
        label.VerticalAlignment = VerticalAlignment.Center;
        var value = ValueText(_valueSize);
        value.Text = "—";
        value.VerticalAlignment = VerticalAlignment.Center;
        value.Margin = new Thickness(3, 0, 0, 0);
        var read = ValueText(8);
        read.Text = "R —";
        var write = ValueText(8);
        write.Text = "W —";
        var pair = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(3, 0, 0, 0), Visibility = Visibility.Collapsed };
        pair.Children.Add(read);
        pair.Children.Add(write);
        var top = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        top.Children.Add(label);
        top.Children.Add(value);
        top.Children.Add(pair);

        var pager = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        for (var i = 0; i < SensorCount; i++)
        {
            var dot = new Border { Width = 3, Height = 3, CornerRadius = new CornerRadius(1.5), Margin = new Thickness(1.25, 0, 1.25, 0) };
            dot.SetResourceReference(Border.BackgroundProperty, "Theme.LineStrong");
            _focusDots[i] = dot;
            pager.Children.Add(dot);
        }
        var body = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        body.Children.Add(top);
        body.Children.Add(new Border { Height = 2 });
        body.Children.Add(pager);

        var pill = Capsule(FocusBaseWidth, "");
        pill.Padding = new Thickness(2, 2, 2, 0);
        pill.Child = body;
        pill.Cursor = Cursors.Hand;
        pill.MouseEnter += (_, _) => ShowFocusPanel();
        pill.MouseLeave += (_, _) => ScheduleFocusPanelClose();
        pill.MouseLeftButtonUp += (_, e) => { SensorPopup.Show(); e.Handled = true; };
        pill.MouseWheel += (_, e) => { CycleFocusAndPin(); e.Handled = true; };
        pill.MouseRightButtonUp += (_, e) => { ResumeFocusAuto(); e.Handled = true; };
        _focusPill = pill;
        _focusLabel = label;
        _focusValue = value;
        _focusPair = pair;
        _focusRead = read;
        _focusWrite = write;
        BuildFocusPanel(pill);

        _focusWidget = new Widget
        {
            Element = pill,
            Width = FocusBaseWidth + 4,
            Summary = FocusSummary,
        };
        _widgets.Add(_focusWidget);
        _row.Children.Add(pill);
    }

    /// <summary>Applies the layout, font size, widths and widget switches; call before <see cref="Fit"/>.</summary>
    public void Configure()
    {
        var settings = Settings.Current;
        var layout = _layoutOverride ?? settings.TaskbarLayout;
        if (_builtLayout != layout) Rebuild(layout);

        _valueSize = Math.Clamp(settings.TaskbarReadoutFontSize, 8, 13);
        _rateSize = Math.Clamp(_valueSize - 1, 8, 11);
        _sensorEnabled[0] = settings.TaskbarCpu;
        _sensorEnabled[1] = settings.TaskbarRam;
        _sensorEnabled[2] = settings.TaskbarGpu;
        _sensorEnabled[3] = settings.TaskbarFps;
        _sensorEnabled[4] = settings.TaskbarStorage;

        _netUp.FontSize = _rateSize;
        _netDown.FontSize = _rateSize;
        _networkPill.Height = 32;
        _networkPill.Margin = new Thickness(2, 4, 2, 4);
        var netPill = Math.Max(CompactNetMin, Math.Ceiling(NetworkTextWidth()) + NetworkCompactChrome);
        _networkPill.Width = netPill;
        _networkWidget.Width = netPill + 4;
        _networkWidget.Enabled = settings.TaskbarNetwork;

        var compactMusic = layout != TaskbarLayout.GlyphPills;
        var musicWidth = compactMusic ? CompactMusicWidth : SoloMusicWidth;
        _musicPill.Width = musicWidth;
        _musicPill.Padding = new Thickness(compactMusic ? 6 : 0, 0, compactMusic ? 6 : 0, 0);
        _musicWidget.Width = musicWidth + 4;
        _musicWidget.Enabled = settings.TaskbarMusic;
        _musicHover = false;
        UpdateSoloTransport();

        _morePill.Width = MoreWidth - 4;

        if (layout == TaskbarLayout.UnifiedDock)
        {
            _dockSegmentWidths = ComputeDockSegmentWidths();
            for (var i = 0; i < SensorCount; i++)
            {
                if (_dockSegments?[i] is { } segment) segment.Width = _dockSegmentWidths[i];
                if (_sensorWidgets[i] is { } widget) widget.Enabled = _sensorEnabled[i];
            }
            _cpuValue.FontSize = _valueSize;
            _ramValue.FontSize = _valueSize;
            _gpuValue.FontSize = _valueSize;
            _fpsValue.FontSize = _valueSize;
            foreach (var text in _diskReadValues) text.FontSize = _rateSize;
            foreach (var text in _diskWriteValues) text.FontSize = _rateSize;
            CloseFocusPanel();
        }
        else if (layout == TaskbarLayout.GlyphPills)
        {
            _cpuValue.FontSize = _valueSize;
            _ramValue.FontSize = _valueSize;
            _gpuValue.FontSize = _valueSize;
            _fpsValue.FontSize = _valueSize;
            foreach (var text in _diskReadValues) text.FontSize = _rateSize;
            foreach (var text in _diskWriteValues) text.FontSize = _rateSize;
            for (var i = 0; i < SensorCount; i++)
            {
                if (_sensorWidgets[i] is not { } widget) continue;
                var outer = ComputeGlyphWidth(i);
                widget.Element.Width = outer;
                widget.Width = outer + 4;
                widget.Enabled = _sensorEnabled[i];
            }
            CloseFocusPanel();
        }
        else
        {
            if (_focusLabel is not null) _focusLabel.FontSize = 6.5;
            if (_focusValue is not null) _focusValue.FontSize = _valueSize;
            _focusPillWidth = ComputeFocusPillWidth();
            if (_focusPill is not null) _focusPill.Width = _focusPillWidth;
            if (_focusWidget is not null)
            {
                _focusWidget.Width = _focusPillWidth + 4;
                _focusWidget.Enabled = _sensorEnabled.Any(v => v);
            }
            var rotation = settings.TaskbarFocusRotate;
            var sensor = settings.TaskbarFocusSensor;
            if (_configuredFocusRotate != rotation || _configuredFocusSensor != sensor)
            {
                _configuredFocusRotate = rotation;
                _configuredFocusSensor = sensor;
                _focusPinned = false;
                _focusLastAdvance = DateTime.UtcNow;
                var primary = PrimaryFocusIndex();
                if (primary >= 0) _focusIndex = primary;
            }
            else
            {
                EnsureFocusIndex();
            }
            if (!rotation)
            {
                _focusPinned = false;
                var primary = PrimaryFocusIndex();
                if (primary >= 0) _focusIndex = primary;
            }
            EnsureFocusIndex();
            RefreshFocusDisplay();
            if (!_sensorEnabled.Any(v => v)) CloseFocusPanel();
        }

        ApplyRowOrder();
        ApplySensorOrder();
    }

    /// <summary>
    /// Applies the saved top-level order of network, music and the sensor block. Disabled widgets
    /// stay in the tree but are collapsed, and the dot and ⋯ capsule remain at the two ends.
    /// </summary>
    private void ApplyRowOrder()
    {
        var elements = new Dictionary<string, UIElement?>(StringComparer.Ordinal)
        {
            ["network"] = _networkPill,
            ["music"] = _musicPill,
            ["sensors"] = _layout == TaskbarLayout.SmartFocus ? _focusPill : _sensorHost,
        };
        var desired = new List<UIElement> { _dotPill };
        var added = new HashSet<UIElement>();
        foreach (var id in Settings.Current.OrderedTaskbarWidgets())
        {
            if (elements.TryGetValue(id, out var element) && element is not null && added.Add(element))
                desired.Add(element);
        }
        foreach (var id in Settings.TaskbarWidgetIds)
        {
            if (elements.TryGetValue(id, out var element) && element is not null && added.Add(element))
                desired.Add(element);
        }
        if (_morePill is not null) desired.Add(_morePill);
        if (_row.Children.Count == desired.Count && desired.Select((element, index) => ReferenceEquals(_row.Children[index], element)).All(same => same))
            return;
        _row.Children.Clear();
        foreach (var element in desired) _row.Children.Add(element);
    }

    /// <summary>Applies the saved order of the individual sensors inside the dock or glyph strip.</summary>
    private void ApplySensorOrder()
    {
        var settings = Settings.Current;
        var order = new List<int>(SensorCount);
        var seen = new HashSet<int>();
        foreach (var id in settings.OrderedTaskbarSensors())
        {
            var index = SensorIndexById(id);
            if (index >= 0 && seen.Add(index)) order.Add(index);
        }
        foreach (var id in settings.TaskbarSensorOrder ?? [])
        {
            var index = SensorIndexById(id);
            if (index >= 0 && seen.Add(index)) order.Add(index);
        }
        for (var i = 0; i < SensorCount; i++)
            if (seen.Add(i)) order.Add(i);
        _sensorDisplayOrder = order;

        if (_layout == TaskbarLayout.UnifiedDock && _dockStack is not null)
        {
            _dockStack.Children.Clear();
            foreach (var index in order)
                if (_sensorWidgets[index]?.Element is { } element) _dockStack.Children.Add(element);
        }
        else if (_layout == TaskbarLayout.GlyphPills && _sensorStrip is not null)
        {
            foreach (var index in order)
            {
                if (_sensorWidgets[index]?.Element is not { } element) continue;
                _sensorStrip.Children.Remove(element);
                _sensorStrip.Children.Add(element);
            }
        }
    }

    private static int SensorIndexById(string id) => id switch
    {
        "cpu" => 0,
        "ram" => 1,
        "gpu" => 2,
        "fps" => 3,
        "storage" => 4,
        _ => -1,
    };

    /// <summary>
    /// Places every widget inside the strip's share of the taskbar. Network and music always stay
    /// visible at full width; only the sensor block shrinks, scrolls horizontally, or folds into
    /// the ⋯ capsule when its viewport would become too narrow to read.
    /// </summary>
    public double Fit(double maxDip)
    {
        if (_layout == TaskbarLayout.SmartFocus) return FitFocus(maxDip);
        return FitSensors(maxDip);
    }

    private double FitFocus(double maxDip)
    {
        var enabled = _widgets.Where(w => w.Enabled).ToList();
        foreach (var widget in _widgets) widget.Folded = false;

        double Total() => TotalFor(enabled.Where(w => !w.Folded).ToList()) + (enabled.Any(w => w.Folded) ? MoreWidth : 0);

        // The focus slot is the only foldable widget: network and music stay at full width.
        if (Total() > maxDip && _focusWidget is { Enabled: true, Folded: false })
            _focusWidget.Folded = true;

        var folded = enabled.Count(w => w.Folded);
        var total = Total();
        ApplyVisibility(folded, 0, 0);
        return total;
    }

    private double FitSensors(double maxDip)
    {
        foreach (var widget in _widgets) widget.Folded = false;
        var hasSensors = _sensorEnabled.Any(v => v);
        var sensorNatural = hasSensors ? SensorContentWidth() : 0;

        var nonSensorWidth = 0.0;
        if (_musicWidget.Enabled) nonSensorWidth += _musicWidget.Width;
        if (_networkWidget.Enabled) nonSensorWidth += _networkWidget.Width;
        var baseWidth = TaskbarMonitor.DotWidth + nonSensorWidth;

        if (!hasSensors)
        {
            ApplyVisibility(0, 0, 0);
            return baseWidth;
        }

        // Network and music never fold, so only the space left after them is available to the
        // sensor viewport. Shrink and scroll it while it stays wide enough to read.
        var available = maxDip - baseWidth;
        if (available >= SensorMinWidth)
        {
            var viewport = Math.Min(sensorNatural, available);
            ApplyVisibility(0, viewport, sensorNatural);
            return baseWidth + viewport;
        }

        // Too narrow for even the minimum viewport: fold the sensor block into the ⋯ capsule.
        for (var i = 0; i < SensorCount; i++)
        {
            if (_sensorWidgets[i] is { Enabled: true } widget) widget.Folded = true;
        }
        ApplyVisibility(1, 0, sensorNatural);
        return baseWidth + MoreWidth;
    }

    private double TotalFor(IReadOnlyList<Widget> visible)
    {
        var total = TaskbarMonitor.DotWidth;
        if (_layout == TaskbarLayout.UnifiedDock)
        {
            var dockWidth = 0.0;
            foreach (var widget in visible)
            {
                if (!widget.DockSegment)
                {
                    total += widget.Width;
                    continue;
                }
                if (widget.SegmentIndex >= 0 && widget.SegmentIndex < SensorCount)
                    dockWidth += _dockSegmentWidths[widget.SegmentIndex];
            }
            if (dockWidth > 0) total += dockWidth + 2 + 4;
            return total;
        }
        foreach (var widget in visible) total += widget.Width;
        return total;
    }

    private void ApplyVisibility(int folded, double viewportWidth, double sensorNatural)
    {
        if (_layout == TaskbarLayout.SmartFocus)
        {
            foreach (var widget in _widgets)
                widget.Element.Visibility = widget.Enabled && !widget.Folded ? Visibility.Visible : Visibility.Collapsed;
            if (_focusWidget is null || !_focusWidget.Enabled || _focusWidget.Folded) CloseFocusPanel();
            _morePill.Visibility = folded > 0 ? Visibility.Visible : Visibility.Collapsed;
            return;
        }

        var sensorsVisible = false;
        if (_layout == TaskbarLayout.UnifiedDock)
        {
            // Network and music are ordinary row children in this layout too; leaving them visible
            // after their switches are turned off made the row wider than the fitted window and
            // the dock capsule look clipped by the leftover space.
            foreach (var widget in _widgets)
            {
                if (!IsSensorWidget(widget))
                    widget.Element.Visibility = widget.Enabled && !widget.Folded ? Visibility.Visible : Visibility.Collapsed;
            }
            var visibleSegments = 0;
            var dockWidth = 0.0;
            foreach (var i in _sensorDisplayOrder)
            {
                var widget = _sensorWidgets[i];
                var show = widget is not null && widget.Enabled && !widget.Folded;
                if (widget?.Element is Border segment) segment.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                if (_dockDividers?[i] is { } divider)
                    divider.Visibility = show && visibleSegments > 0 ? Visibility.Visible : Visibility.Collapsed;
                if (show)
                {
                    visibleSegments++;
                    dockWidth += _dockSegmentWidths[i];
                }
            }
            sensorsVisible = visibleSegments > 0;
            if (_dockPill is not null)
            {
                _dockPill.Visibility = visibleSegments > 0 ? Visibility.Visible : Visibility.Collapsed;
                if (visibleSegments > 0) _dockPill.Width = dockWidth + 2;
            }
        }
        else
        {
            foreach (var widget in _widgets)
            {
                if (IsSensorWidget(widget))
                {
                    var show = widget.Enabled && !widget.Folded;
                    widget.Element.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                    if (show) sensorsVisible = true;
                }
                else
                {
                    widget.Element.Visibility = widget.Enabled && !widget.Folded ? Visibility.Visible : Visibility.Collapsed;
                }
            }
        }

        if (_sensorHost is not null)
            _sensorHost.Visibility = sensorsVisible ? Visibility.Visible : Visibility.Collapsed;
        UpdateSensorViewport(viewportWidth, sensorNatural);
        _morePill.Visibility = folded > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private bool IsSensorWidget(Widget widget)
    {
        for (var i = 0; i < SensorCount; i++)
            if (ReferenceEquals(_sensorWidgets[i], widget)) return true;
        return false;
    }

    private double SensorContentWidth()
    {
        if (_layout == TaskbarLayout.UnifiedDock)
        {
            var width = 0.0;
            for (var i = 0; i < SensorCount; i++)
                if (_sensorEnabled[i]) width += _dockSegmentWidths[i];
            return width > 0 ? width + 2 + 4 : 0;
        }
        if (_layout == TaskbarLayout.GlyphPills)
        {
            var width = 0.0;
            for (var i = 0; i < SensorCount; i++)
                if (_sensorEnabled[i] && _sensorWidgets[i] is { } widget) width += widget.Width;
            return width;
        }
        return 0;
    }

    private void UpdateSensorViewport(double viewportWidth, double naturalWidth)
    {
        _sensorViewportWidth = Math.Max(0, viewportWidth);
        _sensorContentWidth = Math.Max(0, naturalWidth);
        if (_sensorHost is not null) _sensorHost.Width = _sensorViewportWidth;
        if (_sensorStrip is not null) _sensorStrip.Width = _sensorContentWidth;
        var maxOffset = Math.Max(0, _sensorContentWidth - _sensorViewportWidth);
        _sensorScrollable = maxOffset > 0.5 && _sensorViewportWidth > 0;
        _sensorOffset = _sensorScrollable ? Math.Clamp(_sensorOffset, 0, maxOffset) : 0;
        ApplySensorOffset();
    }

    private void ApplySensorOffset()
    {
        if (_sensorTransform is not null) _sensorTransform.X = -_sensorOffset;
        UpdateSensorMask();
        if (_sensorTrack is null || _sensorThumb is null) return;
        var visibility = _sensorScrollable ? Visibility.Visible : Visibility.Collapsed;
        _sensorTrack.Visibility = visibility;
        _sensorThumb.Visibility = visibility;
        if (!_sensorScrollable) return;
        var usable = Math.Max(1, _sensorViewportWidth - 8);
        var thumbWidth = Math.Clamp(usable * _sensorViewportWidth / _sensorContentWidth, Math.Min(18, usable), usable);
        var travel = Math.Max(0, usable - thumbWidth);
        var maxOffset = Math.Max(0.001, _sensorContentWidth - _sensorViewportWidth);
        var left = 4 + travel * Math.Clamp(_sensorOffset / maxOffset, 0, 1);
        _sensorThumb.Width = thumbWidth;
        _sensorThumb.Margin = new Thickness(left, 0, 0, 1);
    }

    private void UpdateSensorMask()
    {
        if (_sensorClip is null || _sensorStrip is null) return;
        if (!_sensorScrollable || _sensorViewportWidth <= 0 || _sensorContentWidth <= 0)
        {
            _sensorClip.OpacityMask = null;
            _sensorStrip.OpacityMask = null;
            return;
        }
        // Soft fades at the two viewport edges keep a partially scrolled capsule from looking
        // abruptly chopped off. The mask lives on the strip in its own local coordinates, so the
        // stops shift with the scroll offset and stay glued to the fixed viewport edges.
        var maxOffset = Math.Max(0, _sensorContentWidth - _sensorViewportWidth);
        var edge = Math.Min(10, _sensorViewportWidth * 0.22);
        var left = _sensorOffset > 0.5;
        var right = _sensorOffset < maxOffset - 0.5;
        var width = _sensorContentWidth;
        double F(double local) => Math.Clamp(local / width, 0, 1);
        var stops = new GradientStopCollection();
        if (left)
        {
            stops.Add(new GradientStop(Colors.Transparent, 0));
            stops.Add(new GradientStop(Colors.Transparent, F(_sensorOffset)));
            stops.Add(new GradientStop(Colors.White, F(_sensorOffset + edge)));
        }
        else
        {
            stops.Add(new GradientStop(Colors.White, 0));
        }
        if (right)
        {
            stops.Add(new GradientStop(Colors.White, F(_sensorOffset + _sensorViewportWidth - edge)));
            stops.Add(new GradientStop(Colors.Transparent, F(_sensorOffset + _sensorViewportWidth)));
        }
        else if (stops[^1].Offset < 1)
        {
            stops.Add(new GradientStop(Colors.White, 1));
        }
        var mask = new LinearGradientBrush(stops, new Point(0, 0), new Point(1, 0));
        _sensorClip.OpacityMask = null;
        _sensorStrip.OpacityMask = mask;
    }

    /// <summary>Snapshot helper: shows the sensor viewport part-way through its scroll range.</summary>
    internal void PreviewScroll(double fraction)
    {
        var maxOffset = Math.Max(0, _sensorContentWidth - _sensorViewportWidth);
        _sensorOffset = maxOffset * Math.Clamp(fraction, 0, 1);
        ApplySensorOffset();
    }

    private void ScrollSensorsBy(double delta)
    {
        if (!_sensorScrollable) return;
        var maxOffset = Math.Max(0, _sensorContentWidth - _sensorViewportWidth);
        var next = Math.Clamp(_sensorOffset + delta, 0, maxOffset);
        if (Math.Abs(next - _sensorOffset) < 0.01) return;
        _sensorOffset = next;
        ApplySensorOffset();
    }

    private void OnSensorWheel(object sender, MouseWheelEventArgs e)
    {
        if (!_sensorScrollable) return;
        ScrollSensorsBy(-Math.Sign(e.Delta) * Math.Max(24, _sensorViewportWidth * 0.35));
        e.Handled = true;
    }

    private void OnSensorMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left || _sensorHost is null) return;
        var pos = e.GetPosition(_sensorHost);
        _sensorPressing = true;
        _sensorPanMoved = false;
        _sensorPressX = pos.X;
        _sensorPressY = pos.Y;
        _sensorPanning = _sensorScrollable;
        if (_sensorScrollable)
        {
            _sensorPanStartX = pos.X;
            _sensorPanStartOffset = _sensorOffset;
        }
        _sensorHost.CaptureMouse();
        e.Handled = true;
    }

    private void OnSensorMouseMove(object sender, MouseEventArgs e)
    {
        if (!_sensorPressing || _sensorHost is null) return;
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            EndSensorPan();
            return;
        }
        var pos = e.GetPosition(_sensorHost);
        if (Math.Abs(pos.X - _sensorPressX) >= SystemParameters.MinimumHorizontalDragDistance ||
            Math.Abs(pos.Y - _sensorPressY) >= SystemParameters.MinimumVerticalDragDistance)
        {
            _sensorPanMoved = true;
        }
        if (_sensorPanning && _sensorScrollable)
        {
            var dx = pos.X - _sensorPanStartX;
            var maxOffset = Math.Max(0, _sensorContentWidth - _sensorViewportWidth);
            _sensorOffset = Math.Clamp(_sensorPanStartOffset - dx, 0, maxOffset);
            ApplySensorOffset();
        }
        e.Handled = true;
    }

    private void OnSensorMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_sensorPressing) return;
        var moved = _sensorPanMoved;
        if (_sensorHost is not null)
        {
            var pos = e.GetPosition(_sensorHost);
            if (Math.Abs(pos.X - _sensorPressX) >= SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(pos.Y - _sensorPressY) >= SystemParameters.MinimumVerticalDragDistance)
            {
                moved = true;
            }
        }
        EndSensorPan();
        e.Handled = true;
        if (!moved)
        {
            SensorPopup.Show();
        }
    }

    private void EndSensorPan()
    {
        _sensorPanning = false;
        _sensorPressing = false;
        _sensorPanMoved = false;
        if (_sensorHost?.IsMouseCaptured == true) _sensorHost.ReleaseMouseCapture();
    }

    private void OnSensorThumbDown(object sender, MouseButtonEventArgs e)
    {
        if (!_sensorScrollable || _sensorThumb is null || _sensorHost is null) return;
        _sensorThumbDragging = true;
        _sensorThumbStartX = e.GetPosition(_sensorHost).X;
        _sensorThumbStartOffset = _sensorOffset;
        _sensorThumb.CaptureMouse();
        _sensorThumb.SetResourceReference(Border.BackgroundProperty, "Theme.Accent");
        e.Handled = true;
    }

    private void OnSensorThumbMove(object sender, MouseEventArgs e)
    {
        if (!_sensorThumbDragging || _sensorHost is null || _sensorThumb is null) return;
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            EndSensorThumbDrag();
            return;
        }
        var usable = Math.Max(1, _sensorViewportWidth - 8);
        var thumbWidth = Math.Min(usable, _sensorThumb.Width);
        var travel = Math.Max(1, usable - thumbWidth);
        var maxOffset = Math.Max(0, _sensorContentWidth - _sensorViewportWidth);
        var dx = e.GetPosition(_sensorHost).X - _sensorThumbStartX;
        _sensorOffset = Math.Clamp(_sensorThumbStartOffset + dx * maxOffset / travel, 0, maxOffset);
        ApplySensorOffset();
        e.Handled = true;
    }

    private void OnSensorThumbUp(object sender, MouseButtonEventArgs e)
    {
        if (!_sensorThumbDragging) return;
        EndSensorThumbDrag();
        e.Handled = true;
    }

    private void EndSensorThumbDrag()
    {
        _sensorThumbDragging = false;
        if (_sensorThumb?.IsMouseCaptured == true) _sensorThumb.ReleaseMouseCapture();
        _sensorThumb?.SetResourceReference(Border.BackgroundProperty, "Theme.LineStrong");
    }

    public void Update()
    {
        UpdateNetwork();
        UpdateSensors();
        UpdateMusic();
        if (_layout == TaskbarLayout.SmartFocus) UpdateFocusRotation();
    }

    private void UpdateNetwork()
    {
        var settings = Settings.Current;
        var selected = NetworkMonitor.Selected();
        var (down, up) = selected is null ? default : NetworkMonitor.LiveRate(selected.Id);
        _netUp.Text = NetworkFormat.CompactRate(up, settings.TaskbarRateUnit, settings.TaskbarByteBase);
        _netDown.Text = NetworkFormat.CompactRate(down, settings.TaskbarRateUnit, settings.TaskbarByteBase);
        UpdateNetworkPopup();
    }

    private void ApplyBlockerBackground()
    {
        if (_blockerButton is null) return;
        if (_blockerHover)
        {
            _blockerButton.SetResourceReference(Border.BackgroundProperty, "Theme.ButtonFill");
            return;
        }
        var active = FirewallStatusCache.Current is { Known: true, HelperReady: true, BlockingActive: true };
        if (active)
            _blockerButton.SetResourceReference(Border.BackgroundProperty, "Theme.AccentSoft");
        else
            _blockerButton.Background = Brushes.Transparent;
    }

    /// <summary>Colours the blocker shortcut from the cached firewall state without touching COM.</summary>
    private void UpdateBlockerBadge()
    {
        if (_blockerButton is null || _blockerIcon is null) return;
        var status = FirewallStatusCache.Current;
        if (!status.Known)
        {
            _blockerIcon.SetResourceReference(TextBlock.ForegroundProperty, "Theme.Muted");
            _blockerButton.ToolTip = "Checking program blocker status...";
            ApplyBlockerBackground();
            return;
        }

        var active = status.BlockingActive && status.HelperReady;
        _blockerIcon.SetResourceReference(
            TextBlock.ForegroundProperty,
            !status.Readable ? "Theme.Danger" : active ? "Theme.Ok" : !status.HelperReady ? "Theme.Danger" : "Theme.Muted");
        _blockerButton.ToolTip = !status.Readable
            ? "Could not read Windows Firewall state. Click to open Network Programs."
            : active
                ? status.AllBlocked
                    ? "Program blocker active: all network connections are blocked and the administrator helper is ready. Click to open Network Programs."
                    : "Program blocker active: Blocking is on and the administrator helper is ready. Click to open Network Programs."
                : !status.HelperReady
                    ? status.BlockingActive
                        ? "Blocking rules are on, but the administrator helper is not connected. Click to open Network Programs and grant access."
                        : "Program blocker is off and administrator access is not granted. Click to open Network Programs."
                    : status.BlockedCount > 0
                        ? "Program blocker paused: Blocking is switched off. Click to open Network Programs."
                        : "Program blocker is off: no programs are blocked. Click to open Network Programs.";
        ApplyBlockerBackground();
    }

    private void UpdateNetworkPopup()
    {
        if (_networkPanel is null) return;
        UpdateBlockerBadge();
        var settings = Settings.Current;
        var selected = NetworkMonitor.Selected();
        var (down, up) = selected is null ? default : NetworkMonitor.LiveRate(selected.Id);
        var today = selected is null ? default : NetworkMonitor.UsageFor(selected.Id, DateTime.Today, DateTime.Today);

        if (_networkAdapter is not null)
        {
            _networkAdapter.Text = selected?.Name ?? "No network adapter";
            _networkAdapter.ToolTip = selected is null || string.IsNullOrWhiteSpace(selected.Description)
                ? null
                : $"{selected.Name}\n{selected.Description}";
        }
        if (_networkDown is not null)
            _networkDown.Text = NetworkFormat.Rate(down, settings.TaskbarRateUnit, settings.TaskbarByteBase);
        if (_networkUp is not null)
            _networkUp.Text = NetworkFormat.Rate(up, settings.TaskbarRateUnit, settings.TaskbarByteBase);
        if (_networkTodayDown is not null)
            _networkTodayDown.Text = NetworkFormat.Bytes(today.Down, settings.TaskbarByteBase);
        if (_networkTodayUp is not null)
            _networkTodayUp.Text = NetworkFormat.Bytes(today.Up, settings.TaskbarByteBase);

        var snapshot = NetworkProcessMonitor.Snapshot(NetworkTopCount);
        var allTraffic = snapshot.Mode == NetworkTrafficMode.AllTraffic;
        if (_networkMode is not null)
        {
            _networkMode.Text = allTraffic ? "All traffic" : "TCP only";
            _networkMode.SetResourceReference(TextBlock.ForegroundProperty, allTraffic ? "Theme.Accent" : "Theme.Muted");
            _networkMode.ToolTip = allTraffic
                ? "Advanced mode is active: live per-program rates include TCP and UDP traffic measured by an elevated ETW session."
                : "Live per-program rates come from TCP connections only. Turn on Advanced mode in Network Programs to include UDP.";
        }
        var rateSource = allTraffic ? "Rates: TCP + UDP (Advanced mode)" : "Rates: TCP connections only";
        for (var i = 0; i < NetworkTopCount; i++)
        {
            var row = _networkProgramRows[i];
            if (row is null) continue;
            if (i >= snapshot.Top.Count)
            {
                row.Visibility = Visibility.Collapsed;
                continue;
            }

            var program = snapshot.Top[i];
            row.Visibility = Visibility.Visible;
            row.ToolTip = (string.IsNullOrWhiteSpace(program.Path) ? program.Name : program.Path) + "\n" + rateSource;
            if (_networkProgramNames[i] is { } name) name.Text = program.Name;
            if (_networkProgramDown[i] is { } programDown)
                programDown.Text = NetworkFormat.Rate(program.Down, settings.TaskbarRateUnit, settings.TaskbarByteBase);
            if (_networkProgramUp[i] is { } programUp)
                programUp.Text = NetworkFormat.Rate(program.Up, settings.TaskbarRateUnit, settings.TaskbarByteBase);

            if (string.Equals(_networkProgramPaths[i], program.Path, StringComparison.OrdinalIgnoreCase)) continue;
            _networkProgramPaths[i] = program.Path;
            var icon = ProgramIcon.Get(program.Path, 32);
            if (_networkProgramIcons[i] is { } image)
            {
                image.Source = icon;
                image.Visibility = icon is null ? Visibility.Collapsed : Visibility.Visible;
            }
            if (_networkProgramFallbacks[i] is { } fallback)
                fallback.Visibility = icon is null ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_networkEmpty is not null)
        {
            _networkEmpty.Visibility = snapshot.Top.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            _networkEmpty.Text = snapshot.Ready ? "No active internet traffic right now" : "Measuring live traffic...";
        }
    }

    private static string Gigabytes(long bytes) =>
        bytes <= 0 ? "0.0 GB" : (bytes / 1024.0 / 1024.0 / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " GB";

    private static string CompactGigabytes(long bytes) =>
        bytes <= 0 ? "0.0G" : (bytes / 1024.0 / 1024.0 / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + "G";

    private void UpdateSensors()
    {
        var sample = SystemMonitor.Current;
        var settings = Settings.Current;
        var mode = settings.TaskbarRamMode;
        var glyph = _layout == TaskbarLayout.GlyphPills;
        var ramText = mode switch
        {
            TaskbarRamMode.UsedGb => glyph ? CompactGigabytes(sample.RamUsed) : Gigabytes(sample.RamUsed),
            TaskbarRamMode.FreeGb => glyph ? CompactGigabytes(sample.RamTotal - sample.RamUsed) : Gigabytes(sample.RamTotal - sample.RamUsed),
            _ => $"{sample.RamPercent:0}%",
        };
        _sensorValues[0] = sample.CpuTemperature is { } temperature ? $"{temperature:0}°" : $"{sample.CpuPercent:0}%";
        _sensorValues[1] = ramText;
        _sensorValues[2] = sample.GpuTemperature is { } gpuTemperature ? $"{gpuTemperature:0}°" : $"{sample.GpuPercent:0}%";
        _sensorValues[3] = sample.Fps is { } fps ? $"{fps:0}" : "—";

        var storage = StorageMonitor.Selected();
        if (_storageCaption is not null)
            _storageCaption.Text = storage is null ? SensorLabels[4] : StorageMonitor.DisplayName(storage);
        if (storage is null)
        {
            _sensorValues[4] = "—";
            _diskRead = "R —";
            _diskWrite = "W —";
            _sensorTips[4] = "No storage drive found.";
        }
        else
        {
            var (read, write) = StorageMonitor.Live(storage.Id);
            _diskRead = $"R {NetworkFormat.CompactMegabytes(read)}";
            _diskWrite = $"W {NetworkFormat.CompactMegabytes(write)}";
            _sensorValues[4] =
                $"{NetworkFormat.CompactMegabytes(read)}" +
                $"/{NetworkFormat.CompactMegabytes(write)}";
            var basis = settings.TaskbarByteBase;
            var title = storage.Parts.Count > 0
                ? $"{storage.Label} · whole disk ({string.Join(", ", storage.Parts)})"
                : $"{storage.Id} {storage.Label}";
            _sensorTips[4] =
                $"{title}\n" +
                $"Read  {NetworkFormat.Rate(read, RateUnit.Megabytes)}\n" +
                $"Write  {NetworkFormat.Rate(write, RateUnit.Megabytes)}\n" +
                $"Used  {NetworkFormat.Bytes(storage.Total - storage.Free, basis)} of {NetworkFormat.Bytes(storage.Total, basis)} ({storage.UsedPercent:0}%)\n" +
                "Choose one volume, a whole physical disk, or all drives combined in Settings.";
        }

        _sensorTips[0] = sample.CpuTemperature is { } cpuTemp
            ? $"CPU {sample.CpuPercent:0}% · {cpuTemp:0}°C"
            : $"CPU load {sample.CpuPercent:0}%\nEnable Temperature and FPS in Settings to show the temperature.";
        _sensorTips[2] = sample.GpuTemperature is { } gpuTemp
            ? $"GPU {sample.GpuPercent:0}% · {gpuTemp:0}°C"
            : SystemMonitor.GpuAvailable
                ? $"GPU load {sample.GpuPercent:0}%\nEnable Temperature and FPS in Settings to show the temperature."
                : "GPU counters are not available on this system.";
        _sensorTips[1] = sample.RamTotal > 0
            ? $"Memory {Gigabytes(sample.RamUsed)} used · {Gigabytes(sample.RamTotal - sample.RamUsed)} free of {Gigabytes(sample.RamTotal)} ({sample.RamPercent:0}%)"
            : "Memory";
        _sensorTips[3] = sample.Fps is null
            ? "FPS of the foreground window\nEnable Temperature and FPS in Settings; a static window presents no frames."
            : $"{sample.Fps:0} frames per second (foreground window)";

        if (_layout == TaskbarLayout.SmartFocus)
        {
            RefreshFocusDisplay();
            return;
        }

        _cpuValue.Text = _sensorValues[0];
        _ramValue.Text = _sensorValues[1];
        _gpuValue.Text = _sensorValues[2];
        _fpsValue.Text = _sensorValues[3];
        var diskHot = storage is { UsedPercent: >= 90 };
        foreach (var text in _diskReadValues)
        {
            text.Text = _diskRead;
            text.SetResourceReference(TextBlock.ForegroundProperty, diskHot ? "Theme.Accent2" : "Theme.Ink");
        }
        foreach (var text in _diskWriteValues)
        {
            text.Text = _diskWrite;
            text.SetResourceReference(TextBlock.ForegroundProperty, diskHot ? "Theme.Accent2" : "Theme.Ink");
        }
        for (var i = 0; i < SensorCount; i++)
        {
            if (_sensorWidgets[i] is { } widget) widget.Element.ToolTip = _sensorTips[i];
        }
    }

    private void UpdateMusic()
    {
        var queue = MusicLibrary.ActiveQueue;
        var state = MusicLibrary.State;
        var count = queue?.Tracks.Count ?? 0;
        var index = count == 0 ? 0 : Math.Clamp(state.Index, 0, count - 1);
        _musicText = count == 0 ? "0/0" : $"{index + 1}/{count}";
        _playGlyph.Text = MusicPlayer.IsPlaying ? "\uE769" : "\uE768";

        var duration = MusicPlayer.Duration;
        var fraction = duration.TotalSeconds > 0
            ? Math.Clamp(MusicPlayer.Position.TotalSeconds / duration.TotalSeconds, 0, 1)
            : 0;
        if (_musicFillColumn is not null && _musicRestColumn is not null)
        {
            _musicFillColumn.Width = new GridLength(fraction, GridUnitType.Star);
            _musicRestColumn.Width = new GridLength(1 - fraction, GridUnitType.Star);
        }

        var path = MusicLibrary.CurrentTrack;
        _musicPill.ToolTip = path is null
            ? "Music - drop audio or video files here, or click to open the player"
            : $"{System.IO.Path.GetFileNameWithoutExtension(path)}\n{queue?.Name ?? ""} · {index + 1}/{count}";
        _musicPill.Cursor = Cursors.Hand;
    }

    // ---- smart focus ------------------------------------------------------------------------

    private static int SensorIndex(SmartFocusSensor sensor) => sensor switch
    {
        SmartFocusSensor.Cpu => 0,
        SmartFocusSensor.Ram => 1,
        SmartFocusSensor.Gpu => 2,
        SmartFocusSensor.Fps => 3,
        _ => 4,
    };

    /// <summary>The chosen primary sensor when enabled; otherwise the first enabled sensor.</summary>
    private int PrimaryFocusIndex()
    {
        var preferred = SensorIndex(Settings.Current.TaskbarFocusSensor);
        if (_sensorEnabled[preferred]) return preferred;
        for (var i = 0; i < SensorCount; i++)
            if (_sensorEnabled[i]) return i;
        return -1;
    }

    /// <summary>Rotation order: the primary sensor first, then the other enabled sensors in strip order.</summary>
    private List<int> FocusOrder()
    {
        var order = new List<int>(SensorCount);
        var primary = SensorIndex(Settings.Current.TaskbarFocusSensor);
        if (_sensorEnabled[primary]) order.Add(primary);
        for (var i = 0; i < SensorCount; i++)
            if (_sensorEnabled[i] && i != primary) order.Add(i);
        return order;
    }

    private void EnsureFocusIndex()
    {
        if (_focusIndex >= 0 && _focusIndex < SensorCount && _sensorEnabled[_focusIndex]) return;
        var primary = PrimaryFocusIndex();
        if (primary < 0) return;
        _focusIndex = primary;
        // A pin on a sensor that was just hidden would otherwise freeze the rotation.
        _focusPinned = false;
        _focusLastAdvance = DateTime.UtcNow;
    }

    private string FocusSummary()
    {
        var parts = new List<string>();
        for (var i = 0; i < SensorCount; i++)
            if (_sensorEnabled[i]) parts.Add($"{SensorLabel(i)} {_sensorValues[i]}");
        return parts.Count == 0 ? "Sensors" : "Sensors  " + string.Join("  ·  ", parts);
    }

    private void RefreshFocusDisplay()
    {
        if (_layout != TaskbarLayout.SmartFocus || _focusLabel is null || _focusValue is null) return;
        EnsureFocusIndex();
        if (_sensorEnabled.Any(v => v))
        {
            _focusLabel.Text = SensorLabel(_focusIndex);
            var disk = _focusIndex == 4 && _sensorEnabled[4];
            if (_focusRead is not null) _focusRead.Text = _diskRead;
            if (_focusWrite is not null) _focusWrite.Text = _diskWrite;
            if (_focusPair is not null) _focusPair.Visibility = disk ? Visibility.Visible : Visibility.Collapsed;
            if (_focusValue is not null)
            {
                _focusValue.Visibility = disk ? Visibility.Collapsed : Visibility.Visible;
                if (!disk) _focusValue.Text = _sensorValues[_focusIndex];
            }
        }
        for (var i = 0; i < SensorCount; i++)
        {
            if (_focusDots[i] is not { } dot) continue;
            var enabled = _sensorEnabled[i];
            dot.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
            if (!enabled) continue;
            var active = i == _focusIndex;
            dot.Width = active ? 8 : 3;
            dot.SetResourceReference(Border.BackgroundProperty, active ? "Theme.Accent" : "Theme.LineStrong");
        }
        for (var i = 0; i < SensorCount; i++)
        {
            if (_detailCaptions[i] is { } caption) caption.Text = SensorLabel(i);
            if (_detailValues[i] is not { } text) continue;
            text.Text = i == 4 ? $"{_diskRead}\n{_diskWrite}" : _sensorValues[i];
            text.SetResourceReference(TextBlock.ForegroundProperty, IsHot(i) ? "Theme.Accent" : "Theme.Ink");
        }
        if (_focusPill is not null && _sensorEnabled.Any(v => v))
        {
            var primary = PrimaryFocusIndex();
            var primaryLabel = primary >= 0 ? SensorLabel(primary) : SensorLabel(_focusIndex);
            _focusPill.ToolTip = Settings.Current.TaskbarFocusRotate
                ? $"Smart Focus · {SensorLabel(_focusIndex)}\nPrimary {primaryLabel}. Click for all sensor values; scroll to cycle and pin a sensor; right-click to resume auto from the primary."
                : $"Smart Focus · {SensorLabel(_focusIndex)} (primary)\nAuto-rotate is off. Click for all sensor values; hover for all sensors.";
        }
    }

    private void BuildFocusPanel(Border target)
    {
        var panel = new Border
        {
            Width = 248,
            Padding = new Thickness(10, 10, 10, 11),
            BorderThickness = new Thickness(1),
            Effect = new DropShadowEffect { BlurRadius = 28, ShadowDepth = 6, Direction = 270, Opacity = 0.28, Color = Colors.Black },
        };
        panel.SetResourceReference(Border.BackgroundProperty, "Theme.Surface");
        panel.SetResourceReference(Border.BorderBrushProperty, "Theme.LineStrong");
        panel.SetResourceReference(Border.CornerRadiusProperty, "Theme.RadiusMedium");

        var stack = new StackPanel();
        var title = MutedText(9.5);
        title.Text = "ALL SENSORS · HOVER / CLICK";
        title.FontWeight = FontWeights.SemiBold;
        title.Margin = new Thickness(2, 0, 2, 6);
        stack.Children.Add(title);

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var rows = (SensorCount + 1) / 2;
        for (var row = 0; row < rows; row++)
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (var i = 0; i < SensorCount; i++)
        {
            var lastOdd = SensorCount % 2 == 1 && i == SensorCount - 1;
            var row = i / 2;
            var column = i % 2;
            var card = new Border
            {
                Padding = new Thickness(6, 4, 6, 4),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(column == 0 ? 0 : 3, row == 0 ? 0 : 3, lastOdd || column != 0 ? 0 : 3, row == rows - 1 ? 0 : 3),
            };
            card.SetResourceReference(Border.BackgroundProperty, "Theme.Surface2");
            card.SetResourceReference(Border.BorderBrushProperty, "Theme.Line");
            card.SetResourceReference(Border.CornerRadiusProperty, "Theme.RadiusSmall");
            var content = new Grid();
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var caption = MutedText(8);
            caption.Text = SensorLabel(i);
            _detailCaptions[i] = caption;
            caption.FontWeight = FontWeights.SemiBold;
            caption.VerticalAlignment = VerticalAlignment.Center;
            var value = ValueText(11.5);
            value.Text = "—";
            value.HorizontalAlignment = HorizontalAlignment.Right;
            value.VerticalAlignment = VerticalAlignment.Center;
            value.Margin = new Thickness(6, 0, 0, 0);
            content.Children.Add(caption);
            Grid.SetColumn(value, 1);
            content.Children.Add(value);
            card.Child = content;
            Grid.SetRow(card, row);
            Grid.SetColumn(card, column);
            Grid.SetColumnSpan(card, lastOdd ? 2 : 1);
            grid.Children.Add(card);
            _detailCards[i] = card;
            _detailValues[i] = value;
        }
        stack.Children.Add(grid);
        panel.Child = stack;
        panel.MouseEnter += (_, _) => _focusCloseTimer.Stop();
        panel.MouseLeave += (_, _) => ScheduleFocusPanelClose();
        _focusPanel = panel;
        _focusPopup = new Popup
        {
            PlacementTarget = target,
            Placement = PlacementMode.Top,
            VerticalOffset = -8,
            AllowsTransparency = true,
            StaysOpen = true,
            Focusable = false,
            PopupAnimation = PopupAnimation.None,
            Child = panel,
        };
    }

    private void ShowFocusPanel()
    {
        if (_layout != TaskbarLayout.SmartFocus || _focusPill is null || _focusPopup is null || _focusPanel is null) return;
        if (_focusPill.Visibility != Visibility.Visible) return;
        if (_focusPill.ActualWidth > 0)
            _focusPopup.HorizontalOffset = (_focusPill.ActualWidth - _focusPanel.Width) / 2;
        _focusPopup.IsOpen = true;
    }

    private void ScheduleFocusPanelClose()
    {
        if (_focusPopup?.IsOpen != true) return;
        _focusCloseTimer.Stop();
        _focusCloseTimer.Start();
    }

    private void CloseFocusPanel()
    {
        _focusCloseTimer.Stop();
        if (_focusPopup is not null) _focusPopup.IsOpen = false;
    }

    internal Border? DetachFocusPanel()
    {
        CloseFocusPanel();
        var panel = _focusPanel;
        if (_focusPopup is not null)
        {
            _focusPopup.Child = null;
            _focusPopup = null;
        }
        _focusPanel = null;
        return panel;
    }

    private void CycleFocusAndPin()
    {
        if (_layout != TaskbarLayout.SmartFocus) return;
        if (!Settings.Current.TaskbarFocusRotate)
        {
            // Fixed mode stays on the primary sensor; a click only opens the detail panel.
            var primary = PrimaryFocusIndex();
            if (primary >= 0) _focusIndex = primary;
            RefreshFocusDisplay();
            ShowFocusPanel();
            return;
        }
        _focusPinned = true;
        AdvanceFocus();
        ShowFocusPanel();
    }

    private void ResumeFocusAuto()
    {
        _focusPinned = false;
        _focusLastAdvance = DateTime.UtcNow;
        var best = PickSmartFocus();
        var primary = PrimaryFocusIndex();
        if (!Settings.Current.TaskbarFocusRotate)
        {
            if (primary >= 0) _focusIndex = primary;
        }
        else if (best >= 0)
        {
            _focusIndex = best;
        }
        else if (primary >= 0)
        {
            _focusIndex = primary;
        }
        RefreshFocusDisplay();
        CloseFocusPanel();
    }

    private void AdvanceFocus()
    {
        var order = FocusOrder();
        if (order.Count == 0) return;
        var position = order.IndexOf(_focusIndex);
        _focusIndex = position < 0 ? order[0] : order[(position + 1) % order.Count];
        RefreshFocusDisplay();
    }

    private void UpdateFocusRotation()
    {
        if (_layout != TaskbarLayout.SmartFocus || !_sensorEnabled.Any(v => v)) return;
        if (!Settings.Current.TaskbarFocusRotate)
        {
            _focusPinned = false;
            var primary = PrimaryFocusIndex();
            if (primary >= 0 && primary != _focusIndex)
            {
                _focusIndex = primary;
                RefreshFocusDisplay();
            }
            return;
        }
        if (_focusPinned) return;
        var now = DateTime.UtcNow;
        if ((now - _focusLastAdvance).TotalSeconds < 4) return;
        _focusLastAdvance = now;
        if (_focusPill?.IsMouseOver == true || _focusPanel?.IsMouseOver == true) return;

        var notable = PickSmartFocus();
        if (notable >= 0)
        {
            if (notable == _focusIndex) return;
            _focusIndex = notable;
            RefreshFocusDisplay();
            return;
        }
        AdvanceFocus();
    }

    private int PickSmartFocus()
    {
        var best = -1;
        var top = 0.0;
        foreach (var i in FocusOrder())
        {
            var score = AlertScore(i);
            if (score <= top) continue;
            top = score;
            best = i;
        }
        return best;
    }

    private static double AlertScore(int index)
    {
        var sample = SystemMonitor.Current;
        switch (index)
        {
            case 0:
            {
                var score = 0.0;
                if (sample.CpuTemperature is { } temperature && temperature >= 80) score = 100 + (temperature - 80);
                if (sample.CpuPercent >= 90) score = Math.Max(score, 100 + (sample.CpuPercent - 90));
                return score;
            }
            case 1:
                return sample.RamPercent >= 90 ? 100 + (sample.RamPercent - 90) : 0;
            case 2:
            {
                var score = 0.0;
                if (sample.GpuTemperature is { } temperature && temperature >= 80) score = 100 + (temperature - 80);
                if (sample.GpuPercent >= 90) score = Math.Max(score, 100 + (sample.GpuPercent - 90));
                return score;
            }
            case 3:
                return sample.Fps is { } fps && fps > 0 && fps < 30 ? 100 + (30 - fps) : 0;
            default:
            {
                var used = StorageMonitor.Selected()?.UsedPercent ?? 0;
                return used >= 90 ? 100 + (used - 90) : 0;
            }
        }
    }

    private static bool IsHot(int index) => AlertScore(index) >= 100;

    // ---- measurements -----------------------------------------------------------------------

    private double MeasureText(string text, FontWeight weight, double size)
    {
        var typeface = new Typeface(Theme.Font, FontStyles.Normal, weight, FontStretches.Normal);
        var dip = 1.0;
        try
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            if (dpi.PixelsPerDip > 0) dip = dpi.PixelsPerDip;
        }
        catch
        {
            // Not attached to a presentation source yet; layout measurements only need a close estimate.
        }
        var formatted = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, size, Brushes.Black, dip);
        return formatted.WidthIncludingTrailingWhitespace;
    }

    /// <summary>Widest compact rate string at the current font; the actual numbers change twice a second.</summary>
    private double NetworkTextWidth()
    {
        var widest = 0.0;
        foreach (var sample in new[] { "888.8G", "888.8M", "88.8K", "999B", "888.8K" })
            widest = Math.Max(widest, MeasureText(sample, FontWeights.SemiBold, _netUp.FontSize));
        return widest;
    }

    private double[] ComputeDockSegmentWidths()
    {
        var total = SystemMonitor.Current.RamTotal;
        var ramSample = Settings.Current.TaskbarRamMode == TaskbarRamMode.Percent
            ? "100%"
            : Gigabytes(total > 0 ? total : 888L * 1024 * 1024 * 1024);
        var load = Math.Max(
            Math.Max(MeasureText("100%", FontWeights.SemiBold, _valueSize), MeasureText("100°", FontWeights.SemiBold, _valueSize)),
            MeasureText("999", FontWeights.SemiBold, _valueSize));
        var widths = new double[SensorCount];
        widths[0] = SegmentWidth(load);
        widths[1] = SegmentWidth(MeasureText(ramSample, FontWeights.SemiBold, _valueSize));
        widths[2] = widths[0];
        widths[3] = SegmentWidth(MeasureText("999", FontWeights.SemiBold, _valueSize));
        // The disk pair is the widest readout, but it is stacked as two short rows so its column
        // stays close to the other segments instead of widening the whole dock.
        widths[4] = SegmentWidth(Math.Max(
            MeasureText("R 8888M", FontWeights.SemiBold, _rateSize),
            MeasureText("W 8888M", FontWeights.SemiBold, _rateSize)));
        return widths;
    }

    private static double SegmentWidth(double widest) => Math.Max(DockBaseSegment, Math.Ceiling(widest) + 4);

    private double ComputeGlyphWidth(int index)
    {
        var total = SystemMonitor.Current.RamTotal;
        string[] samples = index switch
        {
            0 or 2 => ["100%", "100°"],
            1 when Settings.Current.TaskbarRamMode == TaskbarRamMode.Percent => ["100%"],
            1 => [total > 0 ? CompactGigabytes(total) : "888.8G"],
            4 => ["R 8888M", "W 8888M"],
            _ => ["999"],
        };
        var widest = samples.Max(s => MeasureText(s, FontWeights.SemiBold, _valueSize));
        return Math.Ceiling(2 + GlyphPadding * 2 + GlyphIconSize + GlyphGap + widest);
    }

    private double ComputeFocusPillWidth()
    {
        var label = SensorLabels.Max(s => MeasureText(s, FontWeights.SemiBold, 6.5));
        var value = Math.Max(MeasureText("100%", FontWeights.SemiBold, _valueSize), MeasureText("100°", FontWeights.SemiBold, _valueSize));
        value = Math.Max(value, MeasureText("999", FontWeights.SemiBold, _valueSize));
        value = Math.Max(value, MeasureText("R 8888M", FontWeights.SemiBold, 8));
        if (Settings.Current.TaskbarRamMode != TaskbarRamMode.Percent)
        {
            var total = SystemMonitor.Current.RamTotal;
            value = Math.Max(value, MeasureText(Gigabytes(total > 0 ? total : 888L * 1024 * 1024 * 1024), FontWeights.SemiBold, _valueSize));
        }
        return Math.Max(FocusBaseWidth, Math.Ceiling(2 + 4 + label + 3 + value));
    }

    private void UpdateSoloTransport()
    {
        var show = _layout != TaskbarLayout.GlyphPills || _musicHover;
        var visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (_musicPrev is not null) _musicPrev.Visibility = visibility;
        if (_musicNext is not null) _musicNext.Visibility = visibility;
    }

    // ---- building blocks --------------------------------------------------------------------

    private static Border Capsule(double width, string tip)
    {
        var pill = new Border
        {
            Width = width,
            Height = 32,
            VerticalAlignment = VerticalAlignment.Center,
            BorderThickness = new Thickness(1),
            Margin = new Thickness(2, 4, 2, 4),
            Padding = new Thickness(6, 0, 6, 0),
            SnapsToDevicePixels = true,
            ToolTip = string.IsNullOrEmpty(tip) ? null : tip,
        };
        pill.SetResourceReference(Border.BackgroundProperty, "Theme.Surface");
        pill.SetResourceReference(Border.BorderBrushProperty, "Theme.Line");
        pill.SetResourceReference(Border.CornerRadiusProperty, "Theme.RadiusSmall");
        return pill;
    }

    private static TextBlock ValueText(double size, string text = "0")
    {
        var block = new TextBlock
        {
            Text = text,
            FontSize = size,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
        };
        block.SetResourceReference(TextBlock.ForegroundProperty, "Theme.Ink");
        block.SetResourceReference(TextBlock.FontFamilyProperty, "Theme.Font");
        return block;
    }

    private static TextBlock MutedText(double size)
    {
        var block = new TextBlock { FontSize = size, VerticalAlignment = VerticalAlignment.Center };
        block.SetResourceReference(TextBlock.ForegroundProperty, "Theme.Muted");
        block.SetResourceReference(TextBlock.FontFamilyProperty, "Theme.Font");
        return block;
    }

    private static Shape Arrow(bool up)
    {
        var arrow = new Path
        {
            Data = Geometry.Parse(up ? "M 0 6 L 4 0 L 8 6 Z" : "M 0 0 L 8 0 L 4 6 Z"),
            Width = 7,
            Height = 6,
            Stretch = Stretch.Fill,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 4, 0),
        };
        arrow.SetResourceReference(Shape.FillProperty, up ? "Theme.Accent2" : "Theme.Accent");
        return arrow;
    }

    private static void AddRateRow(Grid rows, int index, Shape arrow, TextBlock text)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(arrow);
        row.Children.Add(text);
        Grid.SetRow(row, index);
        rows.Children.Add(row);
    }

    private static (Border Button, TextBlock Glyph) TinyButton(string glyph, string help, Action click, double width, double glyphSize)
    {
        var text = new TextBlock
        {
            Text = glyph,
            FontFamily = Theme.Icons,
            FontSize = glyphSize,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        text.SetResourceReference(TextBlock.ForegroundProperty, "Theme.Ink");
        var button = new Border
        {
            Width = width,
            Height = 18,
            Child = text,
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            ToolTip = help,
        };
        button.SetResourceReference(Border.CornerRadiusProperty, "Theme.RadiusSmall");
        button.MouseLeftButtonUp += (_, e) => { click(); e.Handled = true; };
        button.MouseEnter += (_, _) => button.SetResourceReference(Border.BackgroundProperty, "Theme.AccentSoft");
        button.MouseLeave += (_, _) => button.Background = Brushes.Transparent;
        return (button, text);
    }

    private static FrameworkElement SensorIcon(string kind)
    {
        var canvas = new Canvas { Width = 16, Height = 16 };

        void Stroke(Shape shape, double thickness)
        {
            shape.SetResourceReference(Shape.StrokeProperty, "Theme.Accent");
            shape.StrokeThickness = thickness;
            shape.StrokeStartLineCap = PenLineCap.Round;
            shape.StrokeEndLineCap = PenLineCap.Round;
            shape.StrokeLineJoin = PenLineJoin.Round;
            shape.Fill = null;
            canvas.Children.Add(shape);
        }

        void Fill(Shape shape)
        {
            shape.SetResourceReference(Shape.FillProperty, "Theme.Accent");
            shape.Stroke = null;
            canvas.Children.Add(shape);
        }

        void Rect(double x, double y, double width, double height, double radius, double thickness = 1.35)
        {
            var rect = new Rectangle { Width = width, Height = height, RadiusX = radius, RadiusY = radius };
            Canvas.SetLeft(rect, x);
            Canvas.SetTop(rect, y);
            Stroke(rect, thickness);
        }

        void Line(string data, double thickness = 1.3) => Stroke(new Path { Data = Geometry.Parse(data) }, thickness);

        switch (kind)
        {
            case "cpu":
                Rect(4, 4, 8, 8, 1.2);
                Line("M 6,2 L 6,4 M 8,2 L 8,4 M 10,2 L 10,4 M 6,12 L 6,14 M 8,12 L 8,14 M 10,12 L 10,14 M 2,6 L 4,6 M 2,8 L 4,8 M 2,10 L 4,10 M 12,6 L 14,6 M 12,8 L 14,8 M 12,10 L 14,10");
                break;
            case "ram":
                Rect(2.5, 4.5, 11, 7, 1);
                Line("M 5,7.5 L 11,7.5 M 5,9.5 L 11,9.5 M 4.5,11.5 L 4.5,13 M 7,11.5 L 7,13 M 9,11.5 L 9,13 M 11.5,11.5 L 11.5,13", 1.2);
                break;
            case "gpu":
                Rect(2, 4.5, 12, 7, 1.2);
                var fan = new Ellipse { Width = 3.4, Height = 3.4 };
                Canvas.SetLeft(fan, 4.3);
                Canvas.SetTop(fan, 6.3);
                Stroke(fan, 1.3);
                Line("M 10,7 L 12,7 M 10,9 L 12,9", 1.2);
                break;
            case "disk":
                Rect(2.5, 4.5, 11, 7, 1.2);
                Line("M 5,7.5 L 11,7.5 M 5,9.5 L 8,9.5", 1.2);
                var led = new Ellipse { Width = 1.6, Height = 1.6 };
                Canvas.SetLeft(led, 10.2);
                Canvas.SetTop(led, 9.2);
                Fill(led);
                break;
            default:
                Line("M 3,11 A 5.5,5.5 0 1 1 13,11", 1.35);
                Line("M 8,10 L 10.6,7.2", 1.35);
                var hub = new Ellipse { Width = 1.8, Height = 1.8 };
                Canvas.SetLeft(hub, 7.1);
                Canvas.SetTop(hub, 9.5);
                Fill(hub);
                break;
        }

        return new Viewbox
        {
            Width = GlyphIconSize,
            Height = GlyphIconSize,
            Stretch = Stretch.Uniform,
            VerticalAlignment = VerticalAlignment.Center,
            Child = canvas,
        };
    }

    private static void Hover(Border pill, bool on)
    {
        pill.SetResourceReference(Border.BackgroundProperty, on ? "Theme.AccentSoft" : "Theme.Surface");
        pill.SetResourceReference(Border.BorderBrushProperty, on ? "Theme.Accent" : "Theme.Line");
    }

    // ---- the dot gestures -------------------------------------------------------------------

    private void OnDotDown(object sender, MouseButtonEventArgs e)
    {
        // Screen pixels, not element coordinates: the taskbar child is created inside a mirrored
        // RTL bar and its layout transform can flip Y, which would turn an upward drag into a
        // downward one. The cursor's physical position is unambiguous.
        _pressed = Native.GetCursorPos(out var cursor) ? new Point(cursor.X, cursor.Y) : e.GetPosition(this);
        _dragged = false;
        // Capture the dot itself, not the view: the move/up handlers live on the dot, and WPF
        // routes captured mouse events to the capturing element, so capturing the view would
        // starve them and the drag-up gesture would never be seen.
        _dotPill.CaptureMouse();
        e.Handled = true;
    }

    private void OnDotMove(object sender, MouseEventArgs e)
    {
        if (_pressed is not { } start || e.LeftButton != MouseButtonState.Pressed) return;
        if (!Native.GetCursorPos(out var cursor)) return;
        if (start.Y - cursor.Y < DragUp) return;

        // Remember the gesture but keep the capture: the wheel opens on release, otherwise the
        // button-up that ends this drag would land on the freshly shown wheel and close it.
        _dragged = true;
        _pressed = null;
        e.Handled = true;
    }

    private void OnDotUp(object sender, MouseButtonEventArgs e)
    {
        var dragged = _dragged;
        // Capture guarantees a MouseUp here even when the pointer left the dot; fall back to the
        // release point in case no MouseMove was delivered before the button came up.
        if (!dragged && _pressed is { } start && Native.GetCursorPos(out var cursor) && start.Y - cursor.Y >= DragUp)
            dragged = true;
        _dragged = false;
        _pressed = null;
        _dotPill.ReleaseMouseCapture();
        if (dragged)
        {
            if (Native.GetCursorPos(out var release))
                QuickWheel.ShowAt(new Point(release.X, release.Y));
        }
        else
        {
            OpenMenu();
        }
        e.Handled = true;
    }

    // ---- drag and drop ----------------------------------------------------------------------

    private void OnMusicDragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
            Hover(_musicPill, true);
            e.Handled = true;
        }
    }

    private void OnMusicDrop(object sender, DragEventArgs e)
    {
        Hover(_musicPill, false);
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
        {
            var added = MusicLibrary.AddFiles(files);
            if (added > 0 && !MusicPlayer.IsPlaying) MusicPlayer.PlayTrack(MusicLibrary.State.Index);
            UpdateMusic();
            e.Effects = DragDropEffects.Copy;
        }
        e.Handled = true;
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
        e.Effects = DragDropEffects.Copy;
        e.Handled = true;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files || files.Length == 0) return;
        ShowWheel(files);
        e.Effects = DragDropEffects.Copy;
        e.Handled = true;
    }

    private static void ShowWheel(IReadOnlyList<string> files)
    {
        if (AdawatApp.SharedWheel is not { } wheel) return;
        if (!Native.GetCursorPos(out var cursor)) return;
        wheel.ShowFiles(Settings.Current.LastWheelMode, files, new Point(cursor.X, cursor.Y));
    }

    // ---- menus ------------------------------------------------------------------------------

    private static void OpenMenu()
    {
        var menu = Tray.AppMenu();
        menu.Placement = PlacementMode.MousePoint;
        menu.IsOpen = true;
    }

    private void OpenMoreMenu()
    {
        var menu = UI.Menu();
        void Add(Widget widget)
        {
            if (widget.Enabled && widget.Folded) menu.Items.Add(UI.MenuEntry(widget.Summary(), enabled: false));
        }
        foreach (var id in Settings.Current.OrderedTaskbarWidgets())
        {
            switch (id)
            {
                case "network":
                    Add(_networkWidget);
                    break;
                case "music":
                    Add(_musicWidget);
                    break;
                case "sensors":
                    if (_layout == TaskbarLayout.SmartFocus)
                    {
                        if (_focusWidget is not null) Add(_focusWidget);
                    }
                    else
                    {
                        foreach (var index in _sensorDisplayOrder)
                            if (_sensorWidgets[index] is { } widget) Add(widget);
                    }
                    break;
            }
        }
        if (menu.Items.Count > 0) menu.Items.Add(new Separator());
        menu.Items.Add(UI.MenuEntry("Widget settings…", () => SettingsWindow.Present(4), "\uE713"));
        menu.Placement = PlacementMode.MousePoint;
        menu.IsOpen = true;
    }
}
