# فهرس لقطات واجهات Adawat

> **ملاحظة مهمة:** المشروع لا يحتوي على ملفات XAML؛ كل التصميم مبني بالكود في C# عبر WPF. لذلك «ملف التصميم» أدناه هو ملف `.cs` ورقم السطر الذي يبدأ عنده بناء النافذة/التصميم.
>
> اللقطات مولّدة بحساب مؤقت معزول (`ADAWAT_PROFILE_DIR`) وببيانات تجريبية مؤقتة، بدقة 2x، وتُظهر الحالة الافتراضية/الفارغة غالبًا. لم يُعدّل أي ملف مصدري في المشروع.

## 1) الواجهات العامة والقوائم والشريط

| اللقطة                        | الواجهة                                                    | ملف التصميم                                                                                                                   |
| ----------------------------- | ---------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------- |
| `menu.png`                    | القائمة الرئيسية (Tools / Taskbar widgets & sensors / ...) | `windows/src/Adawat.App/Tray.cs:20` — والعناصر المشتركة في `windows/src/Adawat.App/UI.cs:336` و`:358` و`:366` و`:767` و`:795` |
| `taskbar.png`                 | شريط المهام (الوضع الافتراضي)                              | `windows/src/Adawat.App/TaskbarMonitorView.cs:23` (البناء: `:400`، `:420`، `:737`) — `TaskbarMonitor.cs:225`                  |
| `taskbar-dock.png`            | شريط المهام — Unified Dock                                 | `windows/src/Adawat.App/TaskbarMonitorView.cs:870` — `TaskbarMonitor.cs:225`                                                  |
| `taskbar-dock-scrolled.png`   | Unified Dock بحالة تمرير                                   | `windows/src/Adawat.App/TaskbarMonitorView.cs:870` و`:1424`                                                                   |
| `taskbar-glyph.png`           | شريط المهام — Glyph Pills                                  | `windows/src/Adawat.App/TaskbarMonitorView.cs:944`                                                                            |
| `taskbar-glyph-scrolled.png`  | Glyph Pills بحالة تمرير                                    | `windows/src/Adawat.App/TaskbarMonitorView.cs:944` و`:1424`                                                                   |
| `taskbar-focus.png`           | شريط المهام — Smart Focus                                  | `windows/src/Adawat.App/TaskbarMonitorView.cs:994`                                                                            |
| `taskbar-focus-panel.png`     | لوحة Smart Focus                                           | `windows/src/Adawat.App/TaskbarMonitorView.cs:2001` و`:2083`                                                                  |
| `taskbar-network-panel.png`   | لوحة الشبكة المنبثقة من شريط المهام (TOP PROGRAMS)         | `windows/src/Adawat.App/TaskbarMonitorView.cs:457` و`:1702` — `TaskbarMonitor.cs:254`                                         |
| `quick-wheel.png`             | Quick Wheel                                                | `windows/src/Adawat.App/Wheel/QuickWheelWindow.cs:66` و`:277`                                                                 |
| `quick-wheel-hover.png`       | Quick Wheel مع تمرير                                       | `windows/src/Adawat.App/Wheel/QuickWheelWindow.cs:66` و`:277`                                                                 |
| `quick-wheel-hover-spell.png` | Quick Wheel — عنصر Spell                                   | `windows/src/Adawat.App/Wheel/QuickWheelWindow.cs:66`                                                                         |
| `quick-wheel-hover-color.png` | Quick Wheel — عنصر Color                                   | `windows/src/Adawat.App/Wheel/QuickWheelWindow.cs:66`                                                                         |
| `wheel-convert.png`           | Wheel — Convert                                            | `windows/src/Adawat.App/Wheel/WheelWindow.cs:127` و`:748`                                                                     |
| `wheel-tools.png`             | Wheel — Tools                                              | `windows/src/Adawat.App/Wheel/WheelWindow.cs:127` و`:748`                                                                     |
| `wheel-actions.png`           | Wheel — Actions                                            | `windows/src/Adawat.App/Wheel/WheelWindow.cs:127` و`:748`                                                                     |
| `color-picker.png`            | Color Picker Overlay                                       | `windows/src/Adawat.App/ColorPickerOverlay.cs:46` و`:120` و`:156`                                                             |
| `live-box.png`                | صندوق الترجمة الحية                                        | `windows/src/Adawat.App/LiveTranslateBoxWindow.cs:20` و`:362`                                                                 |
| `region-translation.png`      | نافذة ترجمة المنطقة                                        | `windows/src/Adawat.App/RegionTranslateWindow.cs:16` و`:161`                                                                  |
| `screen-translate-modes.png`  | اختيار أوضاع ترجمة الشاشة                                  | `windows/src/Adawat.App/ScreenTranslateOverlayWindow.cs:18` و`:332`                                                           |
| `sensor-popup.png`            | نافذة قيم الحساسات                                         | `windows/src/Adawat.App/SensorPopup.cs:16` و`:180`                                                                            |
| `sensor-overlay.png`          | طبقة الحساسات العلوية                                      | `windows/src/Adawat.App/SensorOverlay.cs:20` و`:82` و`:572`                                                                   |
| `alert-toast.png`             | إشعار Alert Toast                                          | `windows/src/Adawat.App/AlertNotifier.cs:71` و`:155`                                                                          |
| `hud.png`                     | HUD الصغير (رسالة نجاح/خطأ)                                | `windows/src/Adawat.App/Hud.cs:13`                                                                                            |
| `confirm.png`                 | نافذة تأكيد (ConfirmDialog)                                | `windows/src/Adawat.App/ConfirmDialog.cs:7` و`:13`                                                                            |
| `float.png`                   | نافذة Float                                                | `windows/src/Adawat.App/Floats.cs:61` و`:88`                                                                                  |
| `rename.png`                  | إعادة تسمية ملف واحد                                       | `windows/src/Adawat.App/FloatDialogs.cs:52` و`:60`                                                                            |
| `batchrename.png`             | إعادة تسمية جماعية                                         | `windows/src/Adawat.App/FloatDialogs.cs:159` و`:179`                                                                          |
| `properties.png`              | نافذة الخصائص                                              | `windows/src/Adawat.App/FloatDialogs.cs:460` و`:462`                                                                          |
| `bluetooth.png`               | اختيار جهاز إرسال Bluetooth                                | `windows/src/Adawat.App/BluetoothPickerWindow.cs:17` و`:51`                                                                   |

## 2) النوافذ الرئيسية

| اللقطة | النافذة | ملف التصميم |
|---|---|---|
| `welcome0.png` | Welcome Guide — Intro | `windows/src/Adawat.App/WelcomeWindow.cs:27` و`:66` |
| `welcome1.png` | Welcome Guide — Strip | `windows/src/Adawat.App/WelcomeWindow.cs:27` و`:78` |
| `welcome2.png` | Welcome Guide — Tools | `windows/src/Adawat.App/WelcomeWindow.cs:27` و`:143` |
| `welcome3.png` | Welcome Guide — Finish | `windows/src/Adawat.App/WelcomeWindow.cs:27` و`:232` |
| `settings.png` | Settings — Appearance (صفحة 0) | `windows/src/Adawat.App/SettingsWindow.cs:32` و`:43` و`:143` |
| `settings1.png` | Settings — Shortcuts (صفحة 1) | `windows/src/Adawat.App/SettingsWindow.cs:159` |
| `settings2.png` | Settings — General (صفحة 2) | `windows/src/Adawat.App/SettingsWindow.cs:691` |
| `settings-tools.png` | Settings — Tools (صفحة 3) | `windows/src/Adawat.App/SettingsWindow.cs:189` |
| `settings-taskbar.png` | Settings — Taskbar (صفحة 4) | `windows/src/Adawat.App/SettingsWindow.cs:272` |
| `settings-order.png` | Settings — Order (صفحة 5) | `windows/src/Adawat.App/SettingsWindow.cs:1288` |
| `settings-alerts.png` | Settings — Alerts (صفحة 6) | `windows/src/Adawat.App/SettingsWindow.cs:555` |
| `settings-network.png` | Settings — Network (صفحة 7) | `windows/src/Adawat.App/SettingsWindow.cs:648` |
| `settings8.png` | Settings — Results (صفحة 8) | `windows/src/Adawat.App/SettingsWindow.cs:665` |
| `settings9.png` | Settings — Compression (صفحة 9) | `windows/src/Adawat.App/SettingsWindow.cs:679` |
| `settings-translation.png` | Settings — Translation (صفحة 10) | `windows/src/Adawat.App/SettingsWindow.cs:713` |
| `settings-backup.png` | Settings — Backup (صفحة 11) | `windows/src/Adawat.App/SettingsWindow.cs:930` |
| `notepad.png` | Notepad | `windows/src/Adawat.App/NotepadWindow.cs:26` و`:44` |
| `clipboard.png` | Clipboard History | `windows/src/Adawat.App/ClipboardWindow.cs:304` و`:316` |
| `launcher.png` | Quick Launcher | `windows/src/Adawat.App/QuickLauncherWindow.cs:25` و`:39` |
| `translation.png` | Translation | `windows/src/Adawat.App/TranslationWindow.cs:15` و`:27` |
| `spellcheck.png` | Spell Check | `windows/src/Adawat.App/SpellCheckWindow.cs:15` و`:27` |
| `spellcheck-dictionaries.png` | Spell Check Dictionaries | `windows/src/Adawat.App/SpellCheckDictionariesWindow.cs:14` و`:26` |
| `network.png` | Network Usage | `windows/src/Adawat.App/NetworkWindow.cs:15` و`:29` (البطاقات `:320` والرسم `:338`) |
| `network-programs.png` | Network Programs | `windows/src/Adawat.App/NetworkProgramsWindow.cs:18` و`:42` (رأس القائمة `:199`، قائمة السياق `:436`) |
| `music.png` | Music Player | `windows/src/Adawat.App/MusicWindow.cs:15` و`:27` |
| `recorder.png` | Screen Recorder | `windows/src/Adawat.App/ScreenRecording.cs:172` و`:398` |
| `documents.png` | Documents (الحالة الفارغة) | `windows/src/Adawat.App/Documents/DocumentViewer.cs:23` و`:27` و`:91` |
| `documents-md.png` | Documents — معاينة Markdown | `windows/src/Adawat.App/Documents/DocumentViewer.cs:685` و`:766` — `Documents/MarkdownFlow.cs:31` |
| `documents-pdf.png` | Documents — معاينة PDF | `windows/src/Adawat.App/Documents/DocumentViewer.cs:685` — `Documents/PdfView.cs:23` |
| `documents-png.png` | Documents — معاينة صورة | `windows/src/Adawat.App/Documents/DocumentViewer.cs:685` |
| `qr-result.png` | نتيجة مسح QR | `windows/src/Adawat.App/QrResultWindow.cs:16` و`:28` |
| `screenshot-preview.png` | معاينة لقطة الشاشة | `windows/src/Adawat.App/ScreenshotPreviewWindow.cs:16` و`:30` |
| `text-overlay.png` | Extract Text Overlay | `windows/src/Adawat.App/TextOverlayWindow.cs:20` و`:40` و`:445` |
| `scrolling-capture.png` | Long/Wide Screenshot | `windows/src/Adawat.App/ScrollingCaptureWindow.cs:18` و`:42` |

## 3) أدوات الصور وPDF والفيديو والصوت وQR

| اللقطة | الأداة | ملف التصميم |
|---|---|---|
| `image-editor-adjust.png` | Image Editor — Adjust | `windows/src/Adawat.App/Windows/ImageEditorWindow.cs:28` و`:96` و`:213` و`:535` |
| `image-editor-annotate.png` | Image Editor — Annotate | `windows/src/Adawat.App/Windows/ImageEditorWindow.cs:540` و`:172` |
| `image-editor-redact.png` | Image Editor — Redact | `windows/src/Adawat.App/Windows/ImageEditorWindow.cs:546` |
| `image-editor-crop.png` | Image Editor — Crop | `windows/src/Adawat.App/Windows/ImageEditorWindow.cs:551` |
| `image-editor-background.png` | Image Editor — Background | `windows/src/Adawat.App/Windows/ImageEditorWindow.cs:557` |
| `annotate.png` | Annotate (نافذة مستقلة) | `windows/src/Adawat.App/Windows/AnnotateWindow.cs:277` و`:298` (الرسم `:47` و`:166`) |
| `compress.png` | Compress | `windows/src/Adawat.App/Windows/CompressWindow.cs:10` و`:15` |
| `metadata.png` | Metadata | `windows/src/Adawat.App/Windows/ImageWindows.cs:333` و`:335` |
| `edit.png` | Edit Photo | `windows/src/Adawat.App/Windows/ImageWindows.cs:271` و`:273` |
| `frame.png` | Frame | `windows/src/Adawat.App/Windows/ImageWindows.cs:73` و`:75` |
| `crop.png` | Crop | `windows/src/Adawat.App/Windows/ImageWindows.cs:17` و`:21` |
| `redact.png` | Redact | `windows/src/Adawat.App/Windows/ImageWindows.cs:220` و`:222` |
| `collage.png` | Collage | `windows/src/Adawat.App/Windows/ImageWindows.cs:151` و`:153` |
| `organize.png` | Organize PDF | `windows/src/Adawat.App/Windows/PdfWindows.cs:79` و`:83` |
| `merge.png` | Merge PDFs | `windows/src/Adawat.App/Windows/PdfWindows.cs:13` و`:15` |
| `join.png` | Join Videos | `windows/src/Adawat.App/Windows/PdfWindows.cs:13` و`:18` |
| `trim.png` | Trim Video | `windows/src/Adawat.App/Windows/VideoWindows.cs:14` و`:16` و`:18` |
| `crop-video.png` | Crop Video | `windows/src/Adawat.App/Windows/VideoWindows.cs:235` و`:237` و`:239` |
| `speed.png` | Video Speed | `windows/src/Adawat.App/Windows/VideoWindows.cs:129` و`:154` و`:156` |
| `frames.png` | Frames | `windows/src/Adawat.App/Windows/VideoWindows.cs:440` و`:442` و`:444` |
| `split.png` | Split Video | `windows/src/Adawat.App/Windows/VideoWindows.cs:315` و`:317` و`:319` |
| `redact-video.png` | Redact Video | `windows/src/Adawat.App/Windows/VideoWindows.cs:520` و`:522` و`:526` |
| `normalize.png` | Normalize Audio | `windows/src/Adawat.App/Windows/AudioWindows.cs:14` و`:16` و`:18` |
| `visualizer.png` | Visualizer | `windows/src/Adawat.App/Windows/AudioWindows.cs:86` و`:88` و`:90` |
| `channels.png` | Channels | `windows/src/Adawat.App/Windows/AudioWindows.cs:198` و`:200` و`:202` |
| `bleep.png` | Bleep | `windows/src/Adawat.App/Windows/AudioWindows.cs:276` و`:278` و`:282` |
| `qr.png` | Make QR | `windows/src/Adawat.App/Windows/QrWindow.cs:14` و`:24` و`:64` و`:104` |

> نوافذ الفيديو/الصوت تشترك في إطار العرض والتايم لاين في `windows/src/Adawat.App/Windows/MediaKit.cs:190` (Timeline) و`:293` (MediaUI) و`:356` (Open).

## 4) ملفات تصميم مشتركة

- `windows/src/Adawat.App/UI.cs`: عناصر الواجهة المشتركة (الأزرار، الحقول، القوائم، `ToolWindow` عند `:996`، القائمة عند `:336`، القائمة الفرعية عند `:366`، نمط القائمة عند `:767`، موضع القائمة الفرعية عند `:795`).
- `windows/src/Adawat.App/Theme.cs`: الألوان والخطوط والثيم (`:12`، التطبيق `:93`).
- `windows/src/Adawat.App/OrderList.cs`: قائمة إعادة الترتيب المشتركة.
- `windows/src/Adawat.App/Documents/DocFlow.cs:18`، `FlowChunksView.cs:33`، `FlowKit.cs:18`، `MarkdownFlow.cs:31`، `MathText.cs:16`، `PdfView.cs:23`، `TexFlow.cs:19`: عارضات المستندات.
- `windows/src/Adawat.App/FloatDialogs.cs`: نوافذ الحوار العائمة (إعادة التسمية/الخصائص).
- `windows/src/Adawat.App/Windows/ImageWindows.cs` و`VideoWindows.cs` و`AudioWindows.cs` و`PdfWindows.cs`: تجميع نوافذ الأدوات حسب النوع.

## 5) نافذة/طبقة لا توجد لها لقطة جاهزة حاليًا

هذه العناصر لا يدعمها هيكل اللقطات الحالي (`Snapshots.cs`) أو تحتاج شاشة/جلسة حية، ويمكن التقاطها لاحقًا عند الطلب:

- **RecordingControlBar** (شريط التحكم أثناء التسجيل): `windows/src/Adawat.App/ScreenRecording.cs:405` و`:419`.
- **SnippingOverlayWindow** (طبقة اقتناص الشاشة): `windows/src/Adawat.App/ScreenCapture.cs:307` و`:327`.
- **ScreenTranslateOverlayWindow** (طبقة الترجمة فوق الشاشة نفسها؛ لقطة اختيار الأوضاع متوفرة): `windows/src/Adawat.App/ScreenTranslateOverlayWindow.cs:18` و`:49` و`:965`.

## 6) كيف أُنتجت اللقطات؟

- النوافذ القياسية عبر `Adawat.exe --snapshot-window <name> <out.png>` (وبعضها بملف صورة/PDF/صوت/فيديو تجريبي مؤقت)، و`--snapshot-wheel` و`--snapshot-menu`.
- الصفحات الأربع الناقصة من Settings وبعض النوافذ غير المكشوفة في `Snapshots.cs` أُنتجت بأداة التقاط مؤقتة خارج المشروع (لم تُعدّل أي ملفات مصدرية).
- كل اللقطات في هذا المجلد بدقة ضعف DPI (مقاسات الصور 2x) وبخلفية شفافة حيث تكون النافذة شفافة.
