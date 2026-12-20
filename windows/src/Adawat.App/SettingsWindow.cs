using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Adawat.Core;
using Adawat.Core.Backup;
using Adawat.Core.SpellCheck;
using Adawat.Core.Translation;
using Microsoft.Win32;

namespace Adawat.App;

/// <summary>Appearance, keys, where results go, compression defaults and startup, split into tabs
/// so the window never grows past the screen.</summary>
public static class SettingsWindow
{
    private static ToolWindow? _open;

    public static void Present() => Present(0);

    public static void Present(int page)
    {
        if (_open != null) { WindowLifecycle.ActivateIfOpen(_open); return; }
        _open = Make(page);
        _open.Closed += (_, _) => _open = null;
        _open.Present();
    }

    public static ToolWindow Make(int page = 0)
    {
        var settings = Settings.Current;
        var window = new ToolWindow("Adawat Settings", 820);
        (ModifierKey, string)[] keys = [(ModifierKey.Shift, "Shift"), (ModifierKey.Ctrl, "Ctrl"), (ModifierKey.Alt, "Alt"), (ModifierKey.None, "None")];

        void Save() => settings.Save();

        // Only the titles live in the array. The pages are built by a switch inside Show, because
        // converting the builder methods to delegates would make the compiler capture pages/nav/host
        // before they are assigned (CS0165).
        var pages = new (string Title, string Glyph)[]
        {
            ("Appearance", "\uE790"),
            ("Shortcuts", "\uE765"),
            ("General", "\uE713"),
            ("Tools", "\uE90F"),
            ("Taskbar", "\uE7F4"),
            ("Order", "\uE8CB"),
            ("Alerts", "\uE7BA"),
            ("Network", "\uE968"),
            ("Results", "\uE8A5"),
            ("Compression", "\uE7C3"),
            ("Translation", "\uE8C1"),
            ("Backup", "\uE74E"),
        };

        var root = new Grid();
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
        root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var nav = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
        var host = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            MinHeight = 360,
            MaxHeight = 468,
            Padding = new Thickness(2, 0, 10, 0),
        };
        Grid.SetColumn(host, 1);
        root.Children.Add(nav);
        root.Children.Add(host);

        var items = new List<(Border Box, TextBlock Label, TextBlock Glyph)>();
        var active = 0;

        void Show(int index)
        {
            active = Math.Clamp(index, 0, pages.Length - 1);
            host.Content = active switch
            {
                0 => Appearance(),
                1 => Shortcuts(),
                2 => General(),
                3 => Tools(),
                4 => Taskbar(),
                5 => Order(),
                6 => Alerts(),
                7 => Network(),
                8 => Results(),
                9 => Compression(),
                10 => Translation(),
                _ => Backup(),
            };
            host.ScrollToTop();
        }

        void PaintNav()
        {
            for (var i = 0; i < items.Count; i++)
            {
                var on = i == active;
                items[i].Box.Background = on ? Theme.AccentSoft : Brushes.Transparent;
                items[i].Label.Foreground = on ? Theme.Accent : Theme.Ink;
                items[i].Label.FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal;
                items[i].Glyph.Foreground = on ? Theme.Accent : Theme.Muted;
            }
        }

        void BuildNav()
        {
            nav.Children.Clear();
            items.Clear();
            for (var i = 0; i < pages.Length; i++)
            {
                var index = i;
                var glyph = UI.Icon(pages[i].Glyph, 14, Theme.Muted);
                var label = UI.Text(pages[i].Title, 12.5, FontWeights.Normal, Theme.Ink);
                var row = new StackPanel { Orientation = Orientation.Horizontal };
                row.Children.Add(glyph);
                row.Children.Add(new Border { Width = 10 });
                row.Children.Add(label);
                var box = new Border
                {
                    Child = row, Padding = new Thickness(10, 8, 10, 8),
                    Margin = new Thickness(0, 2, 0, 2), Cursor = Cursors.Hand, Background = Brushes.Transparent,
                }.Radius("Theme.RadiusSmall");
                box.MouseLeftButtonUp += (_, _) => { Show(index); PaintNav(); };
                nav.Children.Add(box);
                items.Add((box, label, glyph));
            }
        }

        static void Section(StackPanel stack, string title)
        {
            var head = UI.Text(title, 12, FontWeights.SemiBold, Theme.Muted);
            head.Margin = new Thickness(0, stack.Children.Count == 0 ? 0 : 18, 0, 10);
            stack.Children.Add(head);
        }

        StackPanel Appearance()
        {
            var stack = new StackPanel();
            Section(stack, "Theme");
            stack.Children.Add(UI.Row("Theme", UI.Segmented([
                (AppTheme.PaperInk, "Paper & Ink"),
                (AppTheme.GraphitePro, "Graphite Pro")
            ], settings.Theme, v => { settings.Theme = v; ApplyAppearance(); })));
            stack.Children.Add(UI.Row("Mode", UI.Segmented([
                (AppThemeMode.Light, "Light"),
                (AppThemeMode.Dark, "Dark")
            ], settings.ThemeMode, v => { settings.ThemeMode = v; ApplyAppearance(); })));
            stack.Children.Add(UI.Caption("Paper & Ink is warm and quiet. Graphite Pro is dense and technical. Each keeps its own Light and Dark palette.").Pad(0, 8));
            return stack;
        }

        StackPanel Shortcuts()
        {
            var stack = new StackPanel();
            (string, string)[] hotkeys = [
                ("Ctrl+Shift+F", "Ctrl + Shift + F"),
                ("Ctrl+Alt+F", "Ctrl + Alt + F"),
                ("Ctrl+Shift+Space", "Ctrl + Shift + Space"),
                ("Alt+Shift+F", "Alt + Shift + F"),
                ("None", "None")
            ];
            (string, string)[] quickHotkeys = [
                ("Ctrl+Space", "Ctrl + Space"),
                ("Ctrl+Shift+Space", "Ctrl + Shift + Space"),
                ("Alt+Space", "Alt + Space"),
                ("Ctrl+Alt+Space", "Ctrl + Alt + Space"),
                ("None", "None")
            ];
            Section(stack, "Global shortcuts");
            stack.Children.Add(UI.Row("Open Float shelf", UI.Picker(hotkeys, settings.FloatHotkey, k => { settings.FloatHotkey = k; Save(); GlobalHotkeys.Update(); })));
            stack.Children.Add(UI.Row("Quick tools wheel", UI.Picker(quickHotkeys, settings.QuickWheelHotkey, k => { settings.QuickWheelHotkey = k; Save(); GlobalHotkeys.Update(); })));
            stack.Children.Add(UI.Caption("Drag files anywhere, then press the key to open its wheel right away.").Pad(0, 8));

            Section(stack, "Wheel modifiers");
            stack.Children.Add(UI.Row("Convert wheel", UI.Picker(keys, settings.ConvertKey, k => { settings.ConvertKey = k; Save(); })));
            stack.Children.Add(UI.Row("Tools wheel", UI.Picker(keys, settings.ToolsKey, k => { settings.ToolsKey = k; Save(); })));
            stack.Children.Add(UI.Row("Actions wheel", UI.Picker(keys, settings.ActionsKey, k => { settings.ActionsKey = k; Save(); })));
            stack.Children.Add(UI.Caption("Hold a modifier while dropping files to open that wheel directly.").Pad(0, 8));
            return stack;
        }

        StackPanel Tools()
        {
            var stack = new StackPanel();
            Section(stack, "Quick Wheel");
            (string Id, string Name)[] quickTools = [
                ("screenshot", "Screenshot"),
                ("bluetooth", "Bluetooth Transfer"),
                ("make_qr", "Create QR Code"),
                ("read_qr", "Read QR Code"),
                ("keyboard_swap", "Fix Keyboard Layout (Ar/En)"),
                ("launcher", "Quick Launcher"),
                ("notepad", "Notepad"),
                ("clipboard", "Clipboard History"),
                ("documents", "Document Viewer"),
                ("screen_text", "Extract Text (OCR)"),
                ("translate", "Translate"),
                ("screen_translate", "Screen Translation"),
                ("spellcheck", "Spell Check"),
                ("color_picker", "Color Picker"),
                ("record_screen", "Screen Recorder"),
            ];
            var ocrOptions = new StackPanel
            {
                Visibility = settings.IsQuickToolEnabled("screen_text") ? Visibility.Visible : Visibility.Collapsed,
            };
            foreach (var (id, name) in quickTools)
            {
                var toolId = id;
                stack.Children.Add(UI.Check(name, settings.IsQuickToolEnabled(toolId), v =>
                {
                    settings.SetQuickToolEnabled(toolId, v);
                    Save();
                    if (toolId == "screen_text")
                        ocrOptions.Visibility = v ? Visibility.Visible : Visibility.Collapsed;
                }).Pad(0, 3));
            }

            Section(ocrOptions, "Text extraction");
            var ocrLangs = new List<(string Value, string Title)> { ("auto", "Auto (All)") };
            foreach (var l in ScreenTextExtractor.GetInstalledLanguages())
            {
                ocrLangs.Add((l.Tag, l.DisplayName));
            }
            ocrOptions.Children.Add(UI.Row("OCR Language", UI.Picker(ocrLangs, settings.OcrLanguage ?? "auto", v => { settings.OcrLanguage = v; Save(); })));
            stack.Children.Add(ocrOptions);

            Section(stack, "Spell check");
            stack.Children.Add(UI.Caption("Words are checked against the enabled languages that match the word's script. Arabic and English are bundled; add more languages with the dictionary manager.").Pad(0, 2));
            var spellLanguages = new StackPanel();
            void FillSpellLanguages()
            {
                spellLanguages.Children.Clear();
                var installed = SpellCheckRuntime.Store.Installed();
                if (installed.Count == 0)
                {
                    spellLanguages.Children.Add(UI.Caption("No dictionaries are installed.").Pad(0, 2));
                    return;
                }
                foreach (var dictionary in installed)
                {
                    var id = dictionary.Id;
                    spellLanguages.Children.Add(UI.Check(dictionary.DisplayName, settings.IsSpellCheckLanguageEnabled(id), v =>
                    {
                        settings.SetSpellCheckLanguage(id, v);
                        Save();
                    }).Pad(0, 3));
                }
            }
            FillSpellLanguages();
            stack.Children.Add(spellLanguages);
            var spellManager = UI.Button("Manage Dictionaries…", () => SpellCheckDictionariesWindow.Present(), icon: "\uE8F1");
            spellManager.HorizontalAlignment = HorizontalAlignment.Left;
            stack.Children.Add(spellManager.Pad(0, 6));
            void OnSpellDictionariesChanged()
            {
                if (window.Dispatcher.HasShutdownStarted || window.Dispatcher.HasShutdownFinished) return;
                _ = window.Dispatcher.BeginInvoke(new Action(FillSpellLanguages));
            }
            SpellCheckRuntime.Changed += OnSpellDictionariesChanged;
            stack.Unloaded += (_, _) => SpellCheckRuntime.Changed -= OnSpellDictionariesChanged;
            return stack;
        }

        StackPanel Taskbar()
        {
            var stack = new StackPanel();
            Section(stack, "Layout");
            StackPanel? focusOptions = null;
            stack.Children.Add(UI.Row("Strip layout", UI.Segmented([
                (TaskbarLayout.UnifiedDock, "Unified Dock"),
                (TaskbarLayout.GlyphPills, "Glyph Pills"),
                (TaskbarLayout.SmartFocus, "Smart Focus Slot"),
            ], settings.TaskbarLayout, v =>
            {
                settings.TaskbarLayout = v;
                Save();
                TaskbarMonitor.RefreshDeferred();
                if (focusOptions is not null)
                    focusOptions.Visibility = v == TaskbarLayout.SmartFocus ? Visibility.Visible : Visibility.Collapsed;
            })));
            stack.Children.Add(UI.Caption("Unified Dock (default) merges CPU, memory, GPU, FPS and disk into one five-column capsule beside compact network and music capsules. Glyph Pills replaces sensor names with small icons and keeps values visible. Both scroll the sensor area horizontally with the mouse wheel, drag, or the slim bar that appears when space is tight, so a narrow taskbar never cuts off a sensor; network and music always stay visible at full width, and only the sensor box shrinks, scrolls, or folds into ⋯ when even the minimum viewport cannot fit. Smart Focus Slot shows one sensor, highlights the most notable one, and opens a 2×3 detail panel on hover or click. Reorder the widgets and individual sensors in Settings → Order.").Pad(0, 8));

            focusOptions = new StackPanel
            {
                Visibility = settings.TaskbarLayout == TaskbarLayout.SmartFocus ? Visibility.Visible : Visibility.Collapsed,
            };
            Section(focusOptions, "Smart Focus Slot");
            focusOptions.Children.Add(UI.Check("Auto-rotate every 4 seconds", settings.TaskbarFocusRotate, v =>
            {
                settings.TaskbarFocusRotate = v;
                Save();
                TaskbarMonitor.RefreshDeferred();
            }).Pad(0, 3));
            focusOptions.Children.Add(UI.Row("Primary sensor", UI.Picker([
                (SmartFocusSensor.Cpu, "CPU"),
                (SmartFocusSensor.Ram, "Memory"),
                (SmartFocusSensor.Gpu, "GPU"),
                (SmartFocusSensor.Fps, "FPS"),
                (SmartFocusSensor.Storage, "Storage"),
            ], settings.TaskbarFocusSensor, v =>
            {
                settings.TaskbarFocusSensor = v;
                Save();
                TaskbarMonitor.RefreshDeferred();
            })));
            focusOptions.Children.Add(UI.Caption("The primary sensor is always the anchor. With auto-rotate on it appears first, then the slot cycles through the other enabled sensors and jumps to whichever sensor is running hottest; click the slot to cycle and pin a sensor, right-click to resume auto from the primary. Turn auto-rotate off to keep the primary visible all the time: clicking still opens the detail panel but never switches sensors. If the primary sensor is turned off under Widgets, the first enabled sensor takes its place.").Pad(0, 8));
            stack.Children.Add(focusOptions);

            Section(stack, "Widgets");
            stack.Children.Add(UI.Check("Network speeds", settings.TaskbarNetwork, v =>
            {
                settings.SetTaskbarWidgetEnabled("network", v);
                Save();
                TaskbarMonitor.RefreshDeferred();
            }).Pad(0, 3));
            stack.Children.Add(UI.Check("Music player with quick transport", settings.TaskbarMusic, v =>
            {
                settings.SetTaskbarWidgetEnabled("music", v);
                Save();
                TaskbarMonitor.RefreshDeferred();
            }).Pad(0, 3));
            stack.Children.Add(UI.Check("CPU", settings.TaskbarCpu, v =>
            {
                settings.SetTaskbarSensorEnabled("cpu", v);
                Save();
                TaskbarMonitor.RefreshDeferred();
            }).Pad(0, 3));
            StackPanel? ramOptions = null;
            stack.Children.Add(UI.Check("Memory", settings.TaskbarRam, v =>
            {
                settings.SetTaskbarSensorEnabled("ram", v);
                Save();
                TaskbarMonitor.RefreshDeferred();
                if (ramOptions is not null)
                    ramOptions.Visibility = v ? Visibility.Visible : Visibility.Collapsed;
            }).Pad(0, 3));
            ramOptions = new StackPanel { Visibility = settings.TaskbarRam ? Visibility.Visible : Visibility.Collapsed };
            ramOptions.Children.Add(UI.Row("Memory readout", UI.Segmented([
                (TaskbarRamMode.Percent, "Percent"),
                (TaskbarRamMode.UsedGb, "Used GB"),
                (TaskbarRamMode.FreeGb, "Free GB"),
            ], settings.TaskbarRamMode, v =>
            {
                settings.TaskbarRamMode = v;
                Save();
                TaskbarMonitor.RefreshDeferred();
                SensorOverlay.Refresh();
            })));
            ramOptions.Children.Add(UI.Caption("Percent shows the share used. Used and Free show gigabytes with one decimal; Glyph Pills abbreviates the GB value to fit its narrow capsule, and the tooltip always lists used, free, total and percent.").Pad(0, 8));
            stack.Children.Add(ramOptions);
            stack.Children.Add(UI.Check("GPU", settings.TaskbarGpu, v =>
            {
                settings.SetTaskbarSensorEnabled("gpu", v);
                Save();
                TaskbarMonitor.RefreshDeferred();
            }).Pad(0, 3));
            stack.Children.Add(UI.Check("FPS", settings.TaskbarFps, v =>
            {
                settings.SetTaskbarSensorEnabled("fps", v);
                Save();
                SensorBridge.SyncFps();
                TaskbarMonitor.RefreshDeferred();
            }).Pad(0, 3));
            StackPanel? storageOptions = null;
            stack.Children.Add(UI.Check("Storage read/write", settings.TaskbarStorage, v =>
            {
                settings.SetTaskbarSensorEnabled("storage", v);
                Save();
                TaskbarMonitor.RefreshDeferred();
                SensorOverlay.Refresh();
                if (storageOptions is not null)
                    storageOptions.Visibility = v ? Visibility.Visible : Visibility.Collapsed;
            }).Pad(0, 3));
            storageOptions = new StackPanel { Visibility = settings.TaskbarStorage ? Visibility.Visible : Visibility.Collapsed };
            var drives = StorageMonitor.Volumes();
            var driveOptions = new List<(string Value, string Title)>();
            foreach (var drive in drives)
            {
                var parts = new List<string>
                {
                    $"{drive.Id}  {NetworkFormat.Bytes(drive.Total, settings.TaskbarByteBase)} total",
                    $"{NetworkFormat.Bytes(drive.Free, settings.TaskbarByteBase)} free",
                };
                if (!string.IsNullOrWhiteSpace(drive.Label)) parts.Add(drive.Label);
                if (drive.Removable) parts.Add("removable");
                if (!string.IsNullOrWhiteSpace(drive.Device))
                    parts.Add(drive.Device.Length <= 24 ? drive.Device : drive.Device[..23] + "…");
                driveOptions.Add((drive.Id, string.Join("  ·  ", parts)));
            }
            foreach (var disk in StorageMonitor.PhysicalVolumes())
            {
                var parts = string.Join(" + ", disk.Parts);
                var model = string.IsNullOrWhiteSpace(disk.Label) ? "Physical disk" : disk.Label;
                driveOptions.Add((disk.Id,
                    $"Whole disk  ·  {model}  ·  {parts}  ·  {NetworkFormat.Bytes(disk.Total, settings.TaskbarByteBase)} total  ·  {NetworkFormat.Bytes(disk.Free, settings.TaskbarByteBase)} free"));
            }
            if (drives.Count > 0)
            {
                var allTotal = drives.Sum(drive => drive.Total);
                var allFree = drives.Sum(drive => drive.Free);
                driveOptions.Add((StorageMonitor.AllVolumesId,
                    $"All drives  ·  {NetworkFormat.Bytes(allTotal, settings.TaskbarByteBase)} total  ·  {NetworkFormat.Bytes(allFree, settings.TaskbarByteBase)} free  ·  {drives.Count} drives"));
            }
            if (driveOptions.Count == 0) driveOptions.Add(("", "No storage drive found"));
            string TitleFor(string value) =>
                driveOptions.FirstOrDefault(o => o.Value == value).Title ?? driveOptions[0].Title;
            ComboBox? drivePicker = null;
            drivePicker = UI.Picker(driveOptions, settings.StorageVolumeId, v =>
            {
                settings.StorageVolumeId = v;
                Save();
                if (drivePicker is not null) drivePicker.ToolTip = TitleFor(v);
                TaskbarMonitor.RefreshDeferred();
                SensorOverlay.Refresh();
            });
            drivePicker.MaxWidth = 380;
            drivePicker.ToolTip = TitleFor(settings.StorageVolumeId is { Length: > 0 } chosen ? chosen : drives.Count > 0 ? drives[0].Id : "");
            storageOptions.Children.Add(UI.Row("Storage drive", drivePicker));
            storageOptions.Children.Add(UI.Caption("Storage shows the live read/write pair in megabytes per second, read above write (R 12.3M / W 3.2M), for the chosen volume, a whole physical disk, or all drives combined as one sum, in both the taskbar strip and the overlay. The list covers every ready volume: internal and external hard disks, USB flash drives and memory cards, each with its model, full capacity and free space. When one physical disk holds several ready volumes, a Whole disk entry (for example the full NVMe, or the second hard drive) adds their capacity and read/write rates together and shows NVMe, SSD or DISK on the capsule. The tooltip lists the exact MB/s rates plus used, free and total capacity; the value turns accent when the selection passes 90% used. When the strip runs out of room the sensor capsule scrolls horizontally instead of dropping a sensor.").Pad(0, 8));
            stack.Children.Add(storageOptions);
            stack.Children.Add(UI.Caption("Hide every widget and the accent dot stays on its own: click it for this menu, drag it up for the Quick Wheel, or drop files on it. In Unified Dock and Glyph Pills the sensor area becomes a horizontal scroll viewport when space is tight — wheel over it, drag it, or use the slim bar at its bottom — while network and music always stay visible at full width; only the sensor block folds into ⋯ when even the minimum viewport cannot fit. The reserved taskbar width never grows.").Pad(0, 8));

            Section(stack, "Readout");
            stack.Children.Add(UI.Row("Text size", UI.Slider(8, 13, settings.TaskbarReadoutFontSize, v =>
            {
                settings.TaskbarReadoutFontSize = v;
                Save();
                TaskbarMonitor.RefreshDeferred();
            }, v => $"{v:0.0} pt", reset: 10.5, width: 140, step: 0.5)));
            stack.Children.Add(UI.Row("Unit", UI.Picker([
                (RateUnit.Auto, "Automatic (B to GB)"),
                (RateUnit.Bytes, "Bytes (B/s)"),
                (RateUnit.Kilobytes, "Kilobytes (KB/s)"),
                (RateUnit.Megabytes, "Megabytes (MB/s)"),
            ], settings.TaskbarRateUnit, v =>
            {
                settings.TaskbarRateUnit = v;
                Save();
                TaskbarMonitor.RefreshDeferred();
            })));
            stack.Children.Add(UI.Row("Kilobyte", UI.Picker([
                (ByteBase.Decimal, "1000 bytes (KB)"),
                (ByteBase.Binary, "1024 bytes (KiB)"),
            ], settings.TaskbarByteBase, v =>
            {
                settings.TaskbarByteBase = v;
                Save();
                TaskbarMonitor.RefreshDeferred();
            })));
            stack.Children.Add(UI.Caption("The two-line network readout widens by itself to fit the larger text, and the task buttons give up exactly that much room. NetBalancer uses 1000 bytes per kilobyte; choose 1024 for the Windows convention.").Pad(0, 8));
            stack.Children.Add(UI.Caption("The strip lives inside the taskbar and is the app's only entrance: there is no notification-area icon. It stays on the tray side, so hiding another deskband such as NetBalancer does not move it. Click any capsule to open its window, right-click the dot for the full menu, drag the dot up for the Quick Wheel, or drop files on the strip to open the drag wheel.").Pad(0, 4));

            Section(stack, "Sensor overlay");
            var overlaySensors = new StackPanel
            {
                Margin = new Thickness(18, 2, 0, 2),
                Visibility = settings.SensorOverlayEnabled ? Visibility.Visible : Visibility.Collapsed,
            };
            stack.Children.Add(UI.Check("Show always-on-top sensor overlay", settings.SensorOverlayEnabled, v =>
            {
                settings.SensorOverlayEnabled = v;
                Save();
                overlaySensors.Visibility = v ? Visibility.Visible : Visibility.Collapsed;
                SensorBridge.SyncFps();
                SensorOverlay.Refresh();
            }).Pad(0, 3));
            foreach (var info in OverlayWidgets.All)
            {
                var widget = info;
                overlaySensors.Children.Add(UI.Check(widget.Label, widget.IsEnabled(settings), v =>
                {
                    widget.SetEnabled(settings, v);
                    Save();
                    if (widget.Id == "fps") SensorBridge.SyncFps();
                    SensorOverlay.Refresh();
                }).Pad(0, 3));
            }
            stack.Children.Add(overlaySensors);
            stack.Children.Add(UI.Caption("A compact, semi-transparent HUD that stays above other windows and borderless fullscreen games without taking focus when it opens. Drag it anywhere; right-click it to hide it, reset its position, undo fullscreen compatibility fixes, or return to this page. Every widget starts selected, and any widget added to Adawat later appears here automatically. Temperature and FPS need the sensor helper below; without it the overlay shows load percentages and —. Memory follows the Memory readout choice above; Storage follows the Storage drive choice above. Fullscreen support is a permanent feature, not an option: Adawat keeps its plate topmost, keeps GTA V in its native Borderless mode in settings.xml (one-time .adawat-backup), and when any Direct3D program is detected in exclusive fullscreen it adds Windows' DXMAXIMIZEDWINDOWEDMODE compatibility flag for that executable so its next launch opens as a borderless window. Reopen a game once after Adawat marks it. No injection or game-process hooking is used; the right-click menu can undo the compatibility flags Adawat added.").Pad(0, 8));

            Section(stack, "Temperature and FPS (administrator)");
            var sensorStatus = UI.Text("", 11.5, FontWeights.Normal, Theme.Muted, wrap: true);
            sensorStatus.Margin = new Thickness(0, 0, 0, 8);
            var sensorActions = new StackPanel { Orientation = Orientation.Horizontal };

            var sensorState = -1;

            void RefreshSensors()
            {
                var text = SensorHelper.Stopping
                    ? "Helper: stopping…"
                    : SensorHelper.Starting
                        ? "Helper: starting…"
                        : SensorBridge.Describe();
                if (!string.IsNullOrWhiteSpace(SensorHelper.LastError))
                    text += " · " + SensorHelper.LastError;
                sensorStatus.Text = text;

                var state = SensorHelper.Stopping ? 3 : SensorBridge.Connected ? 2 : SensorHelper.Starting ? 1 : 0;
                if (sensorState == state) return;
                sensorState = state;

                sensorActions.Children.Clear();
                if (state == 2)
                {
                    sensorActions.Children.Add(UI.Button("Disable", () =>
                    {
                        SensorHelper.Disable();
                        RefreshSensors();
                    }));
                }
                else if (state == 1)
                {
                    var busy = UI.Button("Starting…", () => { }, primary: true, icon: "\uE7EF");
                    busy.IsEnabled = false;
                    sensorActions.Children.Add(busy);
                }
                else if (state == 3)
                {
                    var busy = UI.Button("Stopping…", () => { });
                    busy.IsEnabled = false;
                    sensorActions.Children.Add(busy);
                }
                else
                {
                    sensorActions.Children.Add(UI.Button("Enable temperature & FPS\u2026", () =>
                    {
                        SensorHelper.Enable();
                        RefreshSensors();
                    }, primary: true, icon: "\uE7EF"));
                }
            }

            stack.Children.Add(sensorStatus);
            stack.Children.Add(sensorActions);
            stack.Children.Add(UI.Caption("Adawat stays unelevated. Enabling starts a small helper once (Windows asks for administrator), installs the signed PawnIO sensor driver if it is missing, and registers a logon task so later starts are silent. The helper reads CPU and GPU temperatures and runs PresentMon for the foreground app's frame rate, including browsers that present from a helper process.").Pad(0, 8));
            stack.Children.Add(UI.Caption("Without the helper the capsules keep load percentages and FPS shows —. Disable stops the helper and removes the logon task.").Pad(0, 4));

            var sensorTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            sensorTimer.Tick += (_, _) => RefreshSensors();
            stack.Loaded += (_, _) => { RefreshSensors(); sensorTimer.Start(); };
            stack.Unloaded += (_, _) => sensorTimer.Stop();
            RefreshSensors();
            return stack;
        }

        StackPanel Alerts()
        {
            var stack = new StackPanel();
            var alertsBody = new StackPanel
            {
                Visibility = settings.AlertsEnabled ? Visibility.Visible : Visibility.Collapsed,
            };

            void Metric(
                string title,
                string condition,
                bool enabled,
                Action<bool> setEnabled,
                double value,
                double min,
                double max,
                double step,
                double reset,
                Func<double, string> format,
                Action<double> setLimit)
            {
                var block = new StackPanel { Margin = new Thickness(0, 2, 0, 8) };
                StackPanel? controls = null;
                alertsBody.Children.Add(block);
                var check = UI.Check(title, enabled, v =>
                {
                    setEnabled(v);
                    Save();
                    if (controls is null) return;
                    controls.IsEnabled = v;
                    controls.Opacity = v ? 1 : 0.42;
                });
                block.Children.Add(check.Pad(0, 3));
                controls = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(18, 0, 0, 2),
                    IsEnabled = enabled,
                    Opacity = enabled ? 1 : 0.42,
                };
                controls.Children.Add(UI.Text(condition, 12, color: Theme.Muted));
                var slider = UI.Slider(min, max, value, v => { setLimit(v); Save(); }, format, reset, width: 130, step: step);
                slider.Margin = new Thickness(10, 0, 0, 0);
                controls.Children.Add(slider);
                block.Children.Add(controls);
            }

            Section(stack, "Threshold alerts");
            stack.Children.Add(UI.Check("Show Adawat alerts at the top of the screen", settings.AlertsEnabled, v =>
            {
                settings.AlertsEnabled = v;
                Save();
                alertsBody.Visibility = v ? Visibility.Visible : Visibility.Collapsed;
            }).Pad(0, 3));
            var test = UI.Button("Test alert", AlertNotifier.ShowTest, icon: "\uE7BA");
            test.HorizontalAlignment = HorizontalAlignment.Left;
            test.Margin = new Thickness(0, 8, 0, 6);
            stack.Children.Add(test);
            stack.Children.Add(UI.Caption("Alerts use Adawat's own top-centre notification card: it appears above other windows without taking focus, stays for six seconds, pauses while the pointer is over it, and dismisses on click. A limit must stay crossed for 2 seconds before an alert appears; each sensor repeats at most every 5 minutes and only re-arms after the reading recovers by a small margin. Missing readings are ignored.").Pad(0, 4));

            Section(alertsBody, "Temperatures");
            Metric("CPU temperature", "Alert when above", settings.AlertCpuTemp, v => settings.AlertCpuTemp = v,
                settings.AlertCpuTempLimit, 40, 110, 1, 85, v => $"{v:0} °C", v => settings.AlertCpuTempLimit = v);
            Metric("GPU temperature", "Alert when above", settings.AlertGpuTemp, v => settings.AlertGpuTemp = v,
                settings.AlertGpuTempLimit, 40, 110, 1, 85, v => $"{v:0} °C", v => settings.AlertGpuTempLimit = v);
            alertsBody.Children.Add(UI.Caption("Temperature alerts need Temperature and FPS enabled on the Taskbar page (sensor helper). Without live readings they stay silent.").Pad(0, 4));

            Section(alertsBody, "Load and memory");
            Metric("CPU load", "Alert when above", settings.AlertCpuLoad, v => settings.AlertCpuLoad = v,
                settings.AlertCpuLoadLimit, 50, 100, 1, 95, v => $"{v:0}%", v => settings.AlertCpuLoadLimit = v);
            Metric("GPU load", "Alert when above", settings.AlertGpuLoad, v => settings.AlertGpuLoad = v,
                settings.AlertGpuLoadLimit, 50, 100, 1, 95, v => $"{v:0}%", v => settings.AlertGpuLoadLimit = v);
            Metric("Memory used", "Alert when above", settings.AlertRamUsed, v => settings.AlertRamUsed = v,
                settings.AlertRamUsedLimit, 50, 99, 1, 90, v => $"{v:0}%", v => settings.AlertRamUsedLimit = v);
            Metric("Memory free", "Alert when below", settings.AlertRamFree, v => settings.AlertRamFree = v,
                settings.AlertRamFreeLimit, 0.5, 64, 0.5, 1.0, v => $"{v:0.0} GB", v => settings.AlertRamFreeLimit = v);

            Section(alertsBody, "Storage");
            Metric("Storage used", "Alert when above", settings.AlertStorageUsed, v => settings.AlertStorageUsed = v,
                settings.AlertStorageUsedLimit, 50, 99, 1, 90, v => $"{v:0}%", v => settings.AlertStorageUsedLimit = v);
            Metric("Storage free", "Alert when below", settings.AlertStorageFree, v => settings.AlertStorageFree = v,
                settings.AlertStorageFreeLimit, 0.5, 1024, 0.5, 5.0, v => $"{v:0.0} GB", v => settings.AlertStorageFreeLimit = v);
            alertsBody.Children.Add(UI.Caption("Storage alerts follow the Storage drive choice on the Taskbar page, including a whole physical disk and All drives combined as one total.").Pad(0, 4));

            Section(alertsBody, "Frame rate");
            Metric("Low frame rate", "Alert when below", settings.AlertLowFps, v => settings.AlertLowFps = v,
                settings.AlertLowFpsLimit, 5, 120, 1, 30, v => $"{v:0} FPS", v => settings.AlertLowFpsLimit = v);
            alertsBody.Children.Add(UI.Caption("Low FPS needs Temperature and FPS enabled on the Taskbar page and a foreground app that presents frames.").Pad(0, 4));
            stack.Children.Add(alertsBody);
            return stack;
        }

        StackPanel Network()
        {
            var stack = new StackPanel();
            Section(stack, "Adapter");
            stack.Children.Add(UI.Row("Monitor", UI.Picker(NetworkMonitor.AdapterChoices(), settings.NetworkAdapterId, v => { settings.NetworkAdapterId = v; Save(); })));
            stack.Children.Add(UI.Caption("Automatic follows the connection Windows is using right now. Pick a specific adapter to keep its totals in view even when another connection is active.").Pad(0, 8));
            stack.Children.Add(UI.Caption("The taskbar speed readout and its unit live on the Taskbar page.").Pad(0, 4));

            Section(stack, "History");
            stack.Children.Add(UI.Caption($"Adawat records upload and download totals while it is running. History starts {NetworkMonitor.TrackingSince.ToString("d MMM yyyy", CultureInfo.InvariantCulture)}; usage before that date cannot be recovered."));
            var open = UI.Button("Open Network Usage\u2026", NetworkWindow.Present);
            open.Margin = new Thickness(0, 12, 0, 0);
            open.HorizontalAlignment = HorizontalAlignment.Left;
            stack.Children.Add(open);
            return stack;
        }

        StackPanel Results()
        {
            var stack = new StackPanel();
            Section(stack, "Output");
            stack.Children.Add(UI.Row("Save results", UI.Picker([(OutputLocation.NextToOriginal, "Next to the original"), (OutputLocation.Downloads, "Downloads folder"), (OutputLocation.Desktop, "Desktop")],
                                                                 settings.OutputLocation, v => { settings.OutputLocation = v; Save(); })));
            stack.Children.Add(UI.Check("Show results in a Float", settings.ShowResultsInFloat, v => { settings.ShowResultsInFloat = v; Save(); }).Pad(0, 6));

            Section(stack, "Sounds");
            stack.Children.Add(UI.Check("Play application sounds (ticks, notifications, and chimes)", settings.PlaySounds, v => { settings.PlaySounds = v; Save(); }).Pad(0, 6));
            stack.Children.Add(UI.Caption("Uncheck to mute all sounds across the entire app."));
            return stack;
        }

        StackPanel Compression()
        {
            var stack = new StackPanel();
            Section(stack, "Defaults");
            stack.Children.Add(UI.Row("Default preset", UI.Segmented([(CompressPreset.Light, "Light"), (CompressPreset.Balanced, "Balanced"), (CompressPreset.Strong, "Strong")],
                                                                     settings.CompressPreset, v => { settings.CompressPreset = v; Save(); })));
            stack.Children.Add(UI.Row("Video", UI.Segmented([(VideoQuality.High, "High quality"), (VideoQuality.Balanced, "Balanced"), (VideoQuality.Small, "Smallest file")],
                                                            settings.VideoQuality, v => { settings.VideoQuality = v; Save(); })));
            stack.Children.Add(UI.Caption("These presets fill in the compression dialogs; you can still change them per file.").Pad(0, 8));
            return stack;
        }

        StackPanel General()
        {
            var stack = new StackPanel();
            Section(stack, "Startup");
            stack.Children.Add(UI.Check("Start Adawat when Windows starts", Startup.IsEnabled, Startup.Set).Pad(0, 6));

            Section(stack, "Clipboard");
            stack.Children.Add(UI.Row("Text history limit", UI.Picker([(100, "100 items"), (500, "500 items"), (1000, "1000 items"), (0, "Unlimited")], settings.ClipboardTextLimit, v => { settings.ClipboardTextLimit = v; Save(); ClipboardHistory.Save(ClipboardHistory.Load()); })));
            stack.Children.Add(UI.Row("Image history limit", UI.Picker([(10, "10 images"), (30, "30 images"), (50, "50 images")], settings.ClipboardImageLimit, v => { settings.ClipboardImageLimit = v; Save(); ClipboardHistory.Save(ClipboardHistory.Load()); })));
            stack.Children.Add(UI.Caption("Pinned items are kept. Lower limits remove the oldest non-pinned entries.").Pad(0, 4));

            Section(stack, "Deleting");
            stack.Children.Add(UI.Check("Confirm before deleting clipboard entries", settings.ConfirmClipboardDelete, v => { settings.ConfirmClipboardDelete = v; Save(); }).Pad(0, 3));
            stack.Children.Add(UI.Check("Confirm before deleting notes", settings.ConfirmNoteDelete, v => { settings.ConfirmNoteDelete = v; Save(); }).Pad(0, 3));
            stack.Children.Add(UI.Caption("Uncheck for direct delete with no question."));

            Section(stack, "Tools");
            var ffmpeg = ProcessRunner.Find("ffmpeg");
            stack.Children.Add(UI.Caption(ffmpeg != null ? $"ffmpeg: {ffmpeg}" : "ffmpeg is not installed. Install it with: winget install ffmpeg"));
            return stack;
        }

        StackPanel Translation()
        {
            var stack = new StackPanel();
            var packs = TranslationRuntime.Packs;
            Section(stack, "Offline translation");
            stack.Children.Add(UI.Caption("Adawat ships the translation engine only; each language pack is downloaded when you ask for it. Packs are checked with a SHA-256 checksum, stored in your local app data, and used fully offline afterward. The base engine uses OPUS-MT models from Helsinki-NLP (CC-BY-4.0 / Apache-2.0) running on ONNX Runtime.").Pad(0, 0));

            static List<(string Value, string Title)> LanguageOptions(IEnumerable<TranslationLanguage> languages) =>
                languages.Select(l => (Value: l.Code, Title: $"{l.Name} ({l.Code})")).ToList();
            var pair = TranslationCatalog.NormalizePair(settings.TranslationSource, settings.TranslationTarget);
            settings.TranslationSource = pair.Source;
            settings.TranslationTarget = pair.Target;
            var sourceOptions = LanguageOptions(TranslationCatalog.SourceLanguages);
            var targetOptions = LanguageOptions(TranslationCatalog.TargetLanguages(pair.Source));
            ComboBox? targetDefault = null;
            var sourceDefault = UI.Picker(sourceOptions, pair.Source, v =>
            {
                var next = TranslationCatalog.NormalizePair(v, settings.TranslationTarget);
                settings.TranslationSource = next.Source;
                settings.TranslationTarget = next.Target;
                var fresh = LanguageOptions(TranslationCatalog.TargetLanguages(next.Source));
                targetOptions.Clear();
                targetOptions.AddRange(fresh);
                if (targetDefault != null)
                {
                    targetDefault.Items.Clear();
                    foreach (var option in fresh) targetDefault.Items.Add(L10n.T(option.Title));
                    var index = fresh.FindIndex(option => option.Value == next.Target);
                    targetDefault.SelectedIndex = index >= 0 ? index : 0;
                }
                Save();
            });
            targetDefault = UI.Picker(targetOptions, pair.Target, v =>
            {
                settings.TranslationTarget = v;
                Save();
            });
            sourceDefault.MinWidth = 150;
            targetDefault.MinWidth = 150;
            var defaultsRow = new Grid { Margin = new Thickness(0, 6, 0, 2) };
            defaultsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            defaultsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            defaultsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            defaultsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var fromLabel = UI.Text("Translate from", 12.5, color: Theme.Muted);
            fromLabel.Margin = new Thickness(0, 0, 8, 0);
            defaultsRow.Children.Add(fromLabel);
            Grid.SetColumn(sourceDefault, 1);
            defaultsRow.Children.Add(sourceDefault);
            var toLabel = UI.Text("to", 12.5, color: Theme.Muted);
            toLabel.Margin = new Thickness(12, 0, 8, 0);
            Grid.SetColumn(toLabel, 2);
            defaultsRow.Children.Add(toLabel);
            Grid.SetColumn(targetDefault, 3);
            defaultsRow.Children.Add(targetDefault);
            stack.Children.Add(defaultsRow);
            stack.Children.Add(UI.Caption("The translation window and the screen translation toolbar start with this pair. You can always change it there and swap with one click.").Pad(0, 4));

            Section(stack, "Language packs");
            var summary = UI.Caption("");
            stack.Children.Add(summary);
            var list = new StackPanel();
            stack.Children.Add(list);

            var refreshers = new Dictionary<string, Action>();

            void RefreshSummary()
            {
                var installed = packs.Packs.Count(p => packs.IsInstalled(p.Id));
                summary.Text = $"{installed} of {packs.Packs.Count} packs installed · {NetworkFormat.Bytes(packs.InstalledBytes(), ByteBase.Binary)} stored";
            }

            static void SetButtonText(Button button, string text)
            {
                if (button.Content is StackPanel panel && panel.Children.OfType<TextBlock>().LastOrDefault() is { } label)
                    label.Text = L10n.T(text);
            }

            stack.Loaded += (_, _) =>
            {
                foreach (var refresh in refreshers.Values) refresh();
                RefreshSummary();
            };

            foreach (var pack in packs.Packs)
            {
                var item = pack;
                var row = new Border
                {
                    Background = Theme.Field,
                    BorderBrush = Theme.Line,
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(12, 9, 10, 9),
                    Margin = new Thickness(0, 5, 0, 5),
                }.Radius("Theme.RadiusMedium");

                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                var title = UI.Text(item.Title, 12.5, FontWeights.SemiBold, Theme.Ink);
                var status = UI.Caption("");
                status.Margin = new Thickness(0, 2, 0, 0);
                var bar = new ProgressBar
                {
                    Height = 3, Minimum = 0, Maximum = 100, Foreground = Theme.Accent, Background = Theme.ButtonFill,
                    Margin = new Thickness(0, 6, 0, 0), Visibility = Visibility.Collapsed,
                };
                info.Children.Add(title);
                info.Children.Add(status);
                info.Children.Add(bar);
                grid.Children.Add(info);

                var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
                var downloadBtn = UI.Button("Download", () => { }, primary: true, icon: "\uE896");
                var cancelBtn = UI.IconButton("\uE711", () => packs.Cancel(item.Id), "Cancel download");
                cancelBtn.Margin = new Thickness(6, 0, 0, 0);
                var deleteBtn = UI.IconButton("\uE74D", () =>
                {
                    if (!ConfirmDialog.Ask(window, "Delete Language Pack",
                        $"Delete the {item.Title} pack? It will need to be downloaded again to translate this pair offline.")) return;
                    try { packs.Delete(item.Id); }
                    catch (Exception ex) { status.Text = ex.Message; status.Foreground = Theme.Danger; }
                }, "Delete language pack");
                deleteBtn.Margin = new Thickness(6, 0, 0, 0);
                actions.Children.Add(downloadBtn);
                actions.Children.Add(cancelBtn);
                actions.Children.Add(deleteBtn);
                Grid.SetColumn(actions, 1);
                grid.Children.Add(actions);
                row.Child = grid;
                list.Children.Add(row);

                void Refresh()
                {
                    var state = packs.Status(item.Id);
                    var partial = item.Id == state.PackId ? packs.PartialBytes(item) : 0;
                    var total = NetworkFormat.Bytes(item.Bytes, ByteBase.Binary);
                    bar.Visibility = Visibility.Collapsed;
                    cancelBtn.Visibility = Visibility.Collapsed;
                    downloadBtn.Visibility = Visibility.Visible;
                    deleteBtn.Visibility = Visibility.Collapsed;
                    status.Foreground = Theme.Muted;

                    switch (state.State)
                    {
                        case PackState.Downloading:
                            status.Text = $"Downloading… {state.Progress:P0} · {NetworkFormat.Bytes(state.BytesDownloaded, ByteBase.Binary)} of {total}";
                            bar.Value = state.Progress * 100;
                            bar.IsIndeterminate = false;
                            bar.Visibility = Visibility.Visible;
                            downloadBtn.Visibility = Visibility.Collapsed;
                            cancelBtn.Visibility = Visibility.Visible;
                            break;
                        case PackState.Verifying:
                            status.Text = "Verifying files and checksums…";
                            bar.IsIndeterminate = true;
                            bar.Visibility = Visibility.Visible;
                            downloadBtn.Visibility = Visibility.Collapsed;
                            cancelBtn.Visibility = Visibility.Visible;
                            break;
                        case PackState.Installed:
                            status.Text = $"Installed · {total} · {item.License} · {item.Attribution}";
                            downloadBtn.Visibility = Visibility.Collapsed;
                            deleteBtn.Visibility = Visibility.Visible;
                            break;
                        case PackState.Failed:
                            status.Text = state.Error ?? "Download failed.";
                            status.Foreground = Theme.Danger;
                            SetButtonText(downloadBtn, partial > 0 ? "Resume" : "Download");
                            if (partial > 0) deleteBtn.Visibility = Visibility.Visible;
                            break;
                        default:
                            if (partial > 0)
                            {
                                status.Text = $"Paused · {NetworkFormat.Bytes(Math.Min(partial, item.Bytes), ByteBase.Binary)} of {total} downloaded";
                                SetButtonText(downloadBtn, "Resume");
                                deleteBtn.Visibility = Visibility.Visible;
                            }
                            else
                            {
                                status.Text = $"Not installed · {total} download";
                                SetButtonText(downloadBtn, "Download");
                            }
                            break;
                    }
                    RefreshSummary();
                }

                async Task StartDownload()
                {
                    try { await packs.DownloadAsync(item.Id, null, CancellationToken.None); }
                    catch (OperationCanceledException) { }
                    catch (Exception ex) { Log.Write($"translation pack download failed: {ex.Message}"); }
                }

                downloadBtn.Click += (_, _) => _ = StartDownload();
                refreshers[item.Id] = Refresh;
                Refresh();
            }

            void OnPackChanged(string packId)
            {
                stack.Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (refreshers.TryGetValue(packId, out var refresh)) refresh();
                    RefreshSummary();
                }), DispatcherPriority.Background);
            }

            packs.Changed += OnPackChanged;
            stack.Unloaded += (_, _) => packs.Changed -= OnPackChanged;
            stack.Children.Add(UI.Caption($"Packs are stored in: {packs.Root}").Pad(0, 10));
            return stack;
        }

        StackPanel Backup()
        {
            var stack = new StackPanel();
            var service = BackupRuntime.Service;
            var saving = false;

            Button? createBtn = null;
            Button? restoreBtn = null;
            ComboBox? daysPicker = null;
            ComboBox? keepPicker = null;
            CheckBox? autoCheck = null;
            ProgressBar? bar = null;
            TextBlock? status = null;
            TextBlock? autoStatus = null;
            TextBlock? appInfo = null;
            TextBlock? spellInfo = null;
            TextBlock? modelsInfo = null;
            CheckBox? includeModels = null;

            static string Bytes(long bytes) => NetworkFormat.Bytes(bytes, ByteBase.Binary);

            void RefreshSummary()
            {
                var include = Settings.Current.BackupIncludeModels;
                var all = service.Describe(true);
                BackupCategoryInfo Find(string id) => all.FirstOrDefault(c => c.Id == id) ?? new BackupCategoryInfo(id, "", 0, 0);
                var appData = Find(BackupCategories.AppData);
                var spell = Find(BackupCategories.SpellCheck);
                var models = Find(BackupCategories.TranslationModels);
                if (appInfo != null) appInfo.Text = $"{appData.Title}: {Bytes(appData.SizeBytes)} · {appData.FileCount} files";
                if (spellInfo != null) spellInfo.Text = $"{spell.Title}: {Bytes(spell.SizeBytes)} · {spell.FileCount} files";
                if (modelsInfo != null) modelsInfo.Text = $"{models.Title}: {Bytes(models.SizeBytes)} · {models.FileCount} files — {(include ? "included" : "not included")}";
            }

            void SetAutoPickersEnabled()
            {
                var on = !saving && Settings.Current.BackupAutoEnabled;
                if (daysPicker != null) daysPicker.IsEnabled = on;
                if (keepPicker != null) keepPicker.IsEnabled = on;
            }

            void SetBusy(bool value)
            {
                saving = value;
                if (createBtn != null) createBtn.IsEnabled = !value;
                if (restoreBtn != null) restoreBtn.IsEnabled = !value;
                if (autoCheck != null) autoCheck.IsEnabled = !value;
                if (includeModels != null) includeModels.IsEnabled = !value;
                if (keepPicker != null) keepPicker.IsEnabled = !value && Settings.Current.BackupAutoEnabled;
                SetAutoPickersEnabled();
            }

            void RefreshAutoStatus()
            {
                if (autoStatus == null) return;
                var s = Settings.Current;
                if (!s.BackupAutoEnabled)
                {
                    autoStatus.Text = "Automatic backups are off.";
                    return;
                }
                var when = "No automatic backup has run yet.";
                if (DateTimeOffset.TryParse(s.BackupLastAutoUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var last))
                    when = $"Last automatic backup: {last.ToLocalTime():yyyy-MM-dd HH:mm}.";
                var every = s.BackupAutoDays switch { 1 => "daily", 7 => "weekly", _ => "monthly" };
                autoStatus.Text = $"{when} It runs {every} while Adawat is open and keeps the newest {s.BackupAutoKeep} automatic backups.";
            }

            void OpenBackupsFolder()
            {
                try
                {
                    var folder = BackupRuntime.BackupsFolder;
                    Directory.CreateDirectory(folder);
                    Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true });
                }
                catch (Exception ex) { Log.Write($"open backups folder failed: {ex.Message}"); }
            }

            string StageText(BackupProgress p) => p.Stage switch
            {
                "inspecting" => "Reading the backup…",
                "safety" => $"Saving a safety copy of the current data first… {p.Fraction:P0}",
                "compressing" => $"Compressing… {p.Fraction:P0} · {Bytes(p.BytesDone)} of {Bytes(p.BytesTotal)}",
                "verifying" => $"Verifying backup files… {p.Fraction:P0}",
                "applying" => "Applying the restored data…",
                "done" => "Done.",
                _ => p.Stage,
            };

            void ApplyProgress(BackupProgress p)
            {
                if (bar == null || status == null) return;
                status.Foreground = Theme.Ink;
                status.Text = StageText(p);
                bar.Visibility = Visibility.Visible;
                if (p.Stage is "applying" or "inspecting")
                {
                    bar.IsIndeterminate = true;
                }
                else
                {
                    bar.IsIndeterminate = false;
                    bar.Value = Math.Clamp(p.Fraction * 100, 0, 100);
                }
            }

            IProgress<BackupProgress> MakeProgress()
            {
                var lastFraction = -1.0;
                var lastStage = "";
                return new Progress<BackupProgress>(p =>
                {
                    if (p.Stage is "compressing" or "verifying" or "safety")
                    {
                        if (p.Stage == lastStage && p.Fraction < 1 && p.Fraction - lastFraction < 0.01) return;
                        lastStage = p.Stage;
                        lastFraction = p.Fraction;
                    }
                    ApplyProgress(p);
                });
            }

            async Task CreateBackupAsync(string path)
            {
                if (saving) return;
                SetBusy(true);
                if (bar != null) { bar.Visibility = Visibility.Visible; bar.IsIndeterminate = true; }
                if (status != null) { status.Foreground = Theme.Ink; status.Text = "Preparing backup…"; }
                var progress = MakeProgress();
                var includeModelsNow = Settings.Current.BackupIncludeModels;
                try
                {
                    var result = await Task.Run(() => service.CreateAsync(path, includeModelsNow, progress, CancellationToken.None));
                    if (status != null)
                    {
                        status.Foreground = Theme.Accent;
                        status.Text = $"Backup saved · {Bytes(result.ArchiveBytes)} ({result.FileCount} files, {Bytes(result.SourceBytes)} of data) · {result.ArchivePath}";
                    }
                }
                catch (Exception ex)
                {
                    if (status != null) { status.Foreground = Theme.Danger; status.Text = "Backup failed: " + ex.Message; }
                }
                finally
                {
                    if (bar != null) bar.Visibility = Visibility.Collapsed;
                    SetBusy(false);
                    RefreshSummary();
                }
            }

            async Task RestoreBackupAsync(string path)
            {
                if (saving) return;
                SetBusy(true);
                if (bar != null) { bar.Visibility = Visibility.Visible; bar.IsIndeterminate = true; }
                if (status != null) { status.Foreground = Theme.Ink; status.Text = "Reading the backup…"; }
                BackupInspection inspection;
                try
                {
                    inspection = await Task.Run(() => service.Inspect(path));
                }
                catch (Exception ex)
                {
                    if (status != null) { status.Foreground = Theme.Danger; status.Text = "Cannot restore: " + ex.Message; }
                    if (bar != null) bar.Visibility = Visibility.Collapsed;
                    SetBusy(false);
                    return;
                }

                var manifest = inspection.Manifest;
                var created = manifest.CreatedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
                var categories = string.Join("\n", manifest.Categories.Select(c => $"• {c.Title}: {c.FileCount} files, {Bytes(c.SizeBytes)}"));
                var message = $"Restore the backup from {created}?\n\n{path}\n\nIt contains:\n{categories}\n\nYour current Adawat data in these categories will be replaced. A safety copy of your current data is saved first, then Adawat restarts to apply the restored files.";
                if (!ConfirmDialog.Ask(window, "Restore Backup", message, "Restore"))
                {
                    if (status != null) { status.Foreground = Theme.Muted; status.Text = "Restore cancelled."; }
                    if (bar != null) bar.Visibility = Visibility.Collapsed;
                    SetBusy(false);
                    return;
                }

                // No automatic backup may read or write data while a restore is being applied.
                AutoBackup.Suspend();
                if (status != null) status.Text = "Waiting for any running automatic backup to finish…";
                await AutoBackup.WaitForIdleAsync();
                if (AutoBackup.IsRunning)
                {
                    AutoBackup.Resume();
                    if (status != null) { status.Foreground = Theme.Danger; status.Text = "An automatic backup is still running. Try restoring again in a moment."; }
                    if (bar != null) bar.Visibility = Visibility.Collapsed;
                    SetBusy(false);
                    return;
                }
                BackupRuntime.IsRestoring = true;
                try
                {
                    var folder = BackupRuntime.BackupsFolder;
                    Directory.CreateDirectory(folder);
                    var baseSafety = Path.Combine(folder, BackupRuntime.SafetyFileName(DateTimeOffset.Now));
                    var stem = Path.Combine(folder, Path.GetFileNameWithoutExtension(baseSafety));
                    var safety = baseSafety;
                    var suffix = 1;
                    while (File.Exists(safety)) safety = stem + $"-{suffix++}.zip";
                    var progress = MakeProgress();
                    var restored = await Task.Run(() => service.RestoreAsync(path, safety, progress, CancellationToken.None));
                    if (status != null)
                    {
                        status.Foreground = Theme.Accent;
                        status.Text = $"Restored {restored.FilesRestored} files. Safety copy: {restored.SafetyBackupPath}. Restarting Adawat to apply the backup…";
                    }
                    if (bar != null) bar.IsIndeterminate = true;
                    var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1600) };
                    timer.Tick += (_, _) => { timer.Stop(); AppRestart.Restart(); };
                    timer.Start();
                }
                catch (Exception ex)
                {
                    BackupRuntime.IsRestoring = false;
                    AutoBackup.Resume();
                    if (status != null) { status.Foreground = Theme.Danger; status.Text = "Restore failed: " + ex.Message; }
                    if (bar != null) bar.Visibility = Visibility.Collapsed;
                    SetBusy(false);
                }
            }

            Section(stack, "Manual backup");
            stack.Children.Add(UI.Caption("A backup is one .zip archive with everything Adawat keeps for you: settings, notes, clipboard history (with images), music library, network history, launcher shortcuts, saved preview tabs, practice data, plus downloaded spell-check dictionaries and your user words. Logs, caches and partial downloads are left out.").Pad(0, 0));

            appInfo = UI.Caption("");
            spellInfo = UI.Caption("");
            modelsInfo = UI.Caption("");
            appInfo.Margin = new Thickness(0, 8, 0, 0);
            spellInfo.Margin = new Thickness(0, 2, 0, 0);
            modelsInfo.Margin = new Thickness(0, 2, 0, 0);
            stack.Children.Add(appInfo);
            stack.Children.Add(spellInfo);
            stack.Children.Add(modelsInfo);

            includeModels = UI.Check("Include downloaded translation models (large, but lets you restore fully offline)", settings.BackupIncludeModels, v =>
            {
                Settings.Current.BackupIncludeModels = v;
                Settings.Current.Save();
                RefreshSummary();
            });
            includeModels.Margin = new Thickness(0, 10, 0, 6);
            stack.Children.Add(includeModels);

            var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            var create = UI.Button("Create Backup…", () => { }, primary: true, icon: "\uE74E");
            var openFolder = UI.Button("Open Backups Folder", OpenBackupsFolder, icon: "\uE838");
            openFolder.Margin = new Thickness(8, 0, 0, 0);
            createBtn = create;
            actions.Children.Add(create);
            actions.Children.Add(openFolder);
            stack.Children.Add(actions);

            bar = new ProgressBar { Height = 4, Minimum = 0, Maximum = 100, Foreground = Theme.Accent, Background = Theme.ButtonFill, Margin = new Thickness(0, 10, 0, 0), Visibility = Visibility.Collapsed };
            stack.Children.Add(bar);
            status = UI.Caption("");
            status.Margin = new Thickness(0, 8, 0, 0);
            status.Text = $"Backups folder: {BackupRuntime.BackupsFolder}";
            stack.Children.Add(status);

            create.Click += async (_, _) =>
            {
                if (saving) return;
                var folder = BackupRuntime.BackupsFolder;
                try { Directory.CreateDirectory(folder); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                var dlg = new SaveFileDialog
                {
                    Title = "Create Adawat backup",
                    Filter = "Adawat backup (*.zip)|*.zip",
                    DefaultExt = ".zip",
                    AddExtension = true,
                    OverwritePrompt = true,
                    FileName = $"Adawat-backup-{DateTime.Now:yyyyMMdd-HHmmss}.zip",
                    InitialDirectory = folder,
                };
                if (dlg.ShowDialog(window) != true) return;
                await CreateBackupAsync(dlg.FileName);
            };

            Section(stack, "Restore");
            stack.Children.Add(UI.Caption("Restoring replaces the categories stored in the backup (the main app data is always replaced; translation models are only replaced when the backup includes them). Every file is checked against its SHA-256 in the manifest before anything is touched, a safety copy of the current data is saved to the backups folder, and Adawat restarts to load the restored data.").Pad(0, 0));
            restoreBtn = UI.Button("Restore Backup…", () => { }, icon: "\uE7A7");
            restoreBtn.HorizontalAlignment = HorizontalAlignment.Left;
            restoreBtn.Margin = new Thickness(0, 10, 0, 0);
            stack.Children.Add(restoreBtn);
            restoreBtn.Click += async (_, _) =>
            {
                if (saving) return;
                var dlg = new OpenFileDialog
                {
                    Title = "Restore Adawat backup",
                    Filter = "Adawat backup (*.zip)|*.zip|All files (*.*)|*.*",
                    CheckFileExists = true,
                };
                if (dlg.ShowDialog(window) != true) return;
                await RestoreBackupAsync(dlg.FileName);
            };

            Section(stack, "Automatic backups");
            autoCheck = UI.Check("Back up automatically", settings.BackupAutoEnabled, v =>
            {
                Settings.Current.BackupAutoEnabled = v;
                Settings.Current.Save();
                RefreshAutoStatus();
                SetAutoPickersEnabled();
                if (v) _ = AutoBackup.RunIfDueAsync();
            });
            autoCheck.Margin = new Thickness(0, 0, 0, 4);
            stack.Children.Add(autoCheck);
            daysPicker = UI.Picker([(1, "Daily"), (7, "Weekly"), (30, "Monthly")], settings.BackupAutoDays, v =>
            {
                Settings.Current.BackupAutoDays = v;
                Settings.Current.Save();
                RefreshAutoStatus();
                if (Settings.Current.BackupAutoEnabled) _ = AutoBackup.RunIfDueAsync();
            });
            keepPicker = UI.Picker([(3, "3 backups"), (5, "5 backups"), (10, "10 backups"), (20, "20 backups")], settings.BackupAutoKeep, v =>
            {
                Settings.Current.BackupAutoKeep = v;
                Settings.Current.Save();
                RefreshAutoStatus();
            });
            stack.Children.Add(UI.Row("Frequency", daysPicker));
            stack.Children.Add(UI.Row("Keep", keepPicker));
            autoStatus = UI.Caption("");
            autoStatus.Margin = new Thickness(0, 6, 0, 0);
            stack.Children.Add(autoStatus);
            stack.Children.Add(UI.Caption($"Automatic backups are written to {BackupRuntime.BackupsFolder} as Adawat-auto-YYYYMMDD-HHMMSS.zip while Adawat is running. They use the same \"Include downloaded translation models\" setting as manual backups, and older automatic backups beyond the keep limit are deleted. Manual backups and safety copies are never touched.").Pad(0, 6));

            void OnAutoChanged()
            {
                if (window.Dispatcher.HasShutdownStarted || window.Dispatcher.HasShutdownFinished) return;
                _ = window.Dispatcher.BeginInvoke(new Action(() =>
                {
                    RefreshAutoStatus();
                    RefreshSummary();
                }));
            }
            AutoBackup.Changed += OnAutoChanged;
            stack.Unloaded += (_, _) => AutoBackup.Changed -= OnAutoChanged;
            stack.Loaded += (_, _) =>
            {
                RefreshSummary();
                RefreshAutoStatus();
                SetAutoPickersEnabled();
            };

            RefreshSummary();
            RefreshAutoStatus();
            SetAutoPickersEnabled();
            return stack;
        }

        StackPanel Order()
        {
            var stack = new StackPanel();
            void ApplyOrder()
            {
                Save();
                TaskbarMonitor.RefreshDeferred();
                SensorOverlay.Refresh();
            }

            var quickMeta = new Dictionary<string, (string Label, string Icon)>(StringComparer.Ordinal)
            {
                ["screenshot"] = ("Screenshot", Catalog.Icons.Camera),
                ["bluetooth"] = ("Bluetooth Transfer", "\uE702"),
                ["make_qr"] = ("Create QR Code", Catalog.Icons.Qr),
                ["read_qr"] = ("Read QR Code", Catalog.Icons.Crop),
                ["keyboard_swap"] = ("Fix Keyboard Layout (Ar/En)", "\uE765"),
                ["launcher"] = ("Quick Launcher", "\uE71D"),
                ["notepad"] = ("Notepad", Catalog.Icons.Edit),
                ["clipboard"] = ("Clipboard History", "\uE77F"),
                ["documents"] = ("Document Viewer", Catalog.Icons.Document),
                ["screen_text"] = ("Extract Text (OCR)", Catalog.Icons.TextScan),
                ["translate"] = ("Translate", "\uE8C1"),
                ["screen_translate"] = ("Screen Translation", "\uE774"),
                ["spellcheck"] = ("Spell Check", "\uE73E"),
                ["color_picker"] = ("Color Picker", Catalog.Icons.Eyedropper),
                ["record_screen"] = ("Screen Recorder", Catalog.Icons.Record),
            };
            Section(stack, "Quick Wheel");
            var quickItems = settings.OrderedQuickTools()
                .Where(quickMeta.ContainsKey)
                .Select(id => new OrderList.OrderItem(id, quickMeta[id].Label, quickMeta[id].Icon))
                .ToList();
            stack.Children.Add(new OrderList(quickItems, order =>
            {
                settings.ReorderQuickTools(order);
                ApplyOrder();
            }));
            stack.Children.Add(UI.Caption("Only enabled tools are listed. Drag a row above or below another to change the order around the wheel; the change applies the next time the wheel opens. A tool turned off here is hidden, and when it is turned on again it is added to the end of the order.").Pad(0, 6));

            Section(stack, "Taskbar strip");
            var stripMeta = new Dictionary<string, (string Label, string Icon)>(StringComparer.Ordinal)
            {
                ["network"] = ("Network speeds", "\uE968"),
                ["music"] = ("Music player", "\uE8D6"),
                ["sensors"] = ("Sensors (one block)", "\uE950"),
            };
            var stripItems = settings.OrderedTaskbarWidgets()
                .Where(stripMeta.ContainsKey)
                .Select(id => new OrderList.OrderItem(id, stripMeta[id].Label, stripMeta[id].Icon))
                .ToList();
            stack.Children.Add(new OrderList(stripItems, order =>
            {
                settings.ReorderTaskbarWidgets(order);
                ApplyOrder();
            }));
            stack.Children.Add(UI.Caption("Only enabled widgets are listed. Network and music always stay visible at full width; the sensor block is the only one that shrinks, scrolls horizontally, or folds into ⋯ when the strip is narrow. Drag the sensor block alongside Music and Network to place it; a widget turned off here returns to the end when turned on again.").Pad(0, 6));

            Section(stack, "Sensors inside the taskbar box");
            var sensorMeta = new Dictionary<string, (string Label, string Icon)>(StringComparer.Ordinal)
            {
                ["cpu"] = ("CPU", "\uE950"),
                ["ram"] = ("Memory", "\uE964"),
                ["gpu"] = ("GPU", "\uE9D9"),
                ["fps"] = ("FPS", "\uEC4A"),
                ["storage"] = ("Storage read/write", "\uE8B7"),
            };
            var sensorItems = settings.OrderedTaskbarSensors()
                .Where(sensorMeta.ContainsKey)
                .Select(id => new OrderList.OrderItem(id, sensorMeta[id].Label, sensorMeta[id].Icon))
                .ToList();
            var sensorPanel = new Border
            {
                Padding = new Thickness(10, 9, 10, 4),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 0, 6),
                Child = new OrderList(sensorItems, order =>
                {
                    settings.ReorderTaskbarSensors(order);
                    ApplyOrder();
                }),
            };
            sensorPanel.SetResourceReference(Border.BackgroundProperty, "Theme.Surface");
            sensorPanel.SetResourceReference(Border.BorderBrushProperty, "Theme.Line");
            sensorPanel.SetResourceReference(Border.CornerRadiusProperty, "Theme.RadiusMedium");
            stack.Children.Add(sensorPanel);
            stack.Children.Add(UI.Caption("Each enabled sensor is ordered individually inside the shared sensor box; a sensor turned off is hidden and returns to the end when turned on again.").Pad(0, 4));

            Section(stack, "Sensor overlay");
            var overlayIcons = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["cpu"] = "\uE950",
                ["ram"] = "\uE964",
                ["gpu"] = "\uE9D9",
                ["fps"] = "\uEC4A",
                ["storage"] = "\uE8B7",
                ["network"] = "\uE968",
                ["music"] = "\uE8D6",
            };
            var overlayItems = OverlayWidgets.EnabledInOrder(settings)
                .Select(info => new OrderList.OrderItem(info.Id, info.Label, overlayIcons.GetValueOrDefault(info.Id, "")))
                .ToList();
            stack.Children.Add(new OrderList(overlayItems, order =>
            {
                settings.ReorderOverlayWidgets(order);
                ApplyOrder();
            }));
            stack.Children.Add(UI.Caption("Only enabled overlay widgets are listed. Drag a row to change their left-to-right order on the floating overlay; the overlay updates immediately. A widget turned off in Taskbar → Sensor overlay returns to the end when turned on again.").Pad(0, 6));
            return stack;
        }

        void BuildFooter()
        {
            window.ClearLeading();
            window.ClearTrailing();
            window.Leading(UI.Button("Restore Defaults", () =>
            {
                settings.ResetUserDefaults();
                Theme.Apply(settings.Theme, settings.ThemeMode);
                UI.InstallThemeResources();
                UI.RefreshOpenWindows();
                GlobalHotkeys.Update();
                ClipboardHistory.Save(ClipboardHistory.Load());
                Save();
                SensorBridge.SyncFps();
                SensorOverlay.Refresh();
                GameOverlayCompat.ApplyIfWanted();
                TaskbarMonitor.Refresh();
                // Reopen after this window has fully closed; reopening inside the click handler races the close.
                window.Closed += (_, _) => Present();
                window.CloseOnce();
            }));
            window.Trailing(UI.Button("Close", window.CloseOnce, primary: true));
        }

        void ApplyAppearance()
        {
            Save();
            Theme.Apply(settings.Theme, settings.ThemeMode);
            UI.InstallThemeResources();
            UI.RefreshOpenWindows();
            BuildNav();
            PaintNav();
            Show(active);
            BuildFooter();
        }

        BuildNav();
        Show(page);
        PaintNav();
        BuildFooter();
        window.Body = root;
        return window;
    }
}

/// <summary>Starting with Windows, through the per-user Run key (no administrator rights needed).</summary>
public static class Startup
{
    private const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static bool IsEnabled => Registry.CurrentUser.OpenSubKey(Key)?.GetValue("Adawat") != null;

    public static void Set(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(Key);
        if (enabled) key.SetValue("Adawat", $"\"{Environment.ProcessPath}\"");
        else key.DeleteValue("Adawat", false);
    }
}
