# تقرير الاختبار

> **المرحلة:** 4 (العارض والدفعات A–E) — تحقق ساكن + بناء Release + لقطات آلية. المرحلة 1 مكتملة ومتحققة، والمرحلة 2 معتمدة، والمرحلة 3 بانتظار البناء النهائي. أُضيفت في 2026-12-14 تحققات شريط الوحدات (S-119–S-128) وخيارات قراءة الذاكرة ومعاملات الحرارة وFPS عبر المساعد المرتفع، وفي 2026-12-15 أُضيفت تحققات S-130–S-132 (مطابقة اسم تطبيق FPS، وتنظيم صفحة Taskbar في Settings، وتثبيت موضع الشريط مع NetBalancer)، ثم S-133–S-139 (التخطيطات الثلاثة: Unified Dock وGlyph Pills وSmart Focus Slot، ومنتقي التخطيط، والطي بعرض `⋯`)، ثم S-140–S-143 (النافذة العائمة وإصلاح الإخفاء)، ثم S-144–S-147 (تسريع مساعد الحساسات، الشبكة والموسيقى في النافذة بسجل توسعي، وحارس البقاء فوق الألعاب)، ثم S-148–S-151 (تنظيف الخروج الكامل، حراسة المساعد وJob Object، وGTA V Borderless)، ثم S-152–S-153 (حساس قراءة/كتابة القرص، ودعم ملء الشاشة الشامل تلقائياً، 2026-12-16)، ثم S-154–S-156 (Smart Focus بالحساس الأساسي والتدوير الاختياري، وتمرير مستطيل الحساسات أفقياً، وتنبيهات العتبات عبر بطاقة علوية غير مفعِّلة، 2026-12-16)، ثم S-157–S-162 (الترجمة دون إنترنت بالخيار A: عقود الخدمة والكتالوج ومدير الحزم والمحرك المحلي وTokenizer وترجمة en→ar فعلية وإدارة الحزم ولقطتا النافذة والإعدادات وترجمة الشاشة، 2026-12-17)، ثم S-163 (تبسيط العجلة السريعة بأيقونات بلا تسميات مع حشوة متوازنة ولقطتا `quick-wheel`، 2026-12-17)، ثم S-164 (تبسيط نافذة الترجمة واتجاه الناتج التلقائي وزر RTL/LTR لمربع الناتج وحده واللغات المشتقة من manifest وتحسين المحرك والتسخين، 2026-12-17)، ثم S-165 (صندوق الترجمة الحي العائم وقلب اتجاه الناتج كاملاً وأيقونات العجلة المتمايزة والنقر مقابل السحب على الحساسات وقائمتها المعاد تصميمها، 2026-12-17)، ثم S-166 (إصلاح التقاط الصندوق الحي وترجمته بالفقرات وتحديثه عند الحركة/تغيّر المحتوى فقط، وتحويله إلى نافذة غير طبقية معتمة بخلفية التقاط داخلية تحت تظليل بعد تعليق مسار Acrylic/`SetWindowRgn`، وشاشة Translate باختيار الوضع أولاً وخيار Select Region بنافذة نتيجة مبسطة ولقطتي `screen-translate-modes` و`region-translation`، 2026-12-17)، ثم S-167 (فحص الإملاء دون إنترنت في العجلة السريعة بأداة `spellcheck` ومحرك Hunspell المستورد وقاموسين مضمّنين و23 حزمة قابلة للتنزيل بتحقق SHA-256 واستيراد `.aff/.dic` ومدير القواميس وقسم اللغات في Settings ← Tools، 2026-12-17)، ثم S-168 (نظام النسخ الاحتياطي الشامل والاستعادة المتحقِّقة والنسخ التلقائي: أرشيف ZIP بmanifest وSHA-256 لكل ملف وثلاث فئات مع استبعاد السجلات والكاشات، ورفض الأرشيف التالف قبل لمس البيانات، ونسخة أمان ثم استعادة فئات الأرشيف فقط، وصفحة Backup في Settings، والنسخ التلقائي الدوري والتقليم وإعادة التشغيل الآمنة، 2026-12-18)، ثم S-169 (إصلاح قراءة بيانات الرفع في مراقبة الشبكة بترتيب `MIB_IF_ROW2` الصحيح وتطابق الرفع مع عدّاد الواجهة، وإضافة نافذة Network Programs لقائمة برامج TCP/UDP الحالية وحجب/فك حجب إنترنت كل مسار تنفيذي عبر Windows Firewall بمساعد مؤقت مرتفع ومدخل Tray/نافذة الشبكة ولقطة `network-programs`، 2026-12-18)، ثم S-170 (المساعد المرتفع الدائم عبر Named Pipe بجلسة واحدة وطلبات JSON أحادية السطر مع حماية `CurrentUserOnly` وتصنيف Medium، وتصحيح اتجاه `NET_FW_RULE_DIRECTION` واتساق حالة الحجب/التعطيل والتحقق بعد كل عملية، وقواعد حجب صادرة وواردة مع إعادة ضبط اتصالات IPv4 TCP، وأيقونات البرامج، ومفتاح **Blocking** العام، وحجب كل الاتصالات مع **Allow all connections**، وتحققات البناء والأنبوب واللقطة، 2026-12-18)، ثم S-171 (تثبيت ارتفاع نافذة Network Programs ضمن مساحة العمل مع قائمة قابلة للتمرير، وإزالة مربع البحث، وتسليم تشغيل Adawat كمسؤول بين النسخة الجارية والنسخة المرتفعة عبر حدث `Local\Adawat.ElevationRequest` مع خيار **Restart as administrator** في Tray، وسجلات تشخيص لبدء المساعد واتصاله، والبناء واللقطة، 2026-12-18).
> **نطاق هذا التقرير:** التحقق الساكن من الكود + نتائج البناء واللقطات الآلية + نتائج تحقق المستخدم.
> **لم يُنفَّذ هنا:** Publish / تشغيل النسخة المنشورة / اختبار واجهة يدوي.
> **المسؤول عن النشر والتشغيل اليدوي:** المستخدم.

---

## 1. ملخص

| البند | النتيجة |
|---|---|
| تحليل ساكن | ✅ مكتمل (المرحلة 0 + تحققات 1–4 + الدفعات A–E) |
| بناء | ✅ `dotnet build -c Release` (آخر تحقق 2026-12-18) |
| تشغيل | 🟡 لقطات آلية داخل العملية + تحقق فعلي لمحرك الترجمة en→ar ومدير الحزم عبر برنامج مرجعي؛ لا تشغيل للنسخة المنشورة |
| اختبار واجهة | ⛔ لم يُنفَّذ يدوياً |
| اختبارات تشغيلية من المستخدم | ✅ T-01 وT-02 وفق تأكيد المستخدم (2026-11-17)؛ T-35 وT-36 بانتظار النسخة الجديدة |

**البناء موثق في الأقسام 1.x؛ التشغيل الفعلي والتحقق النهائي عند المستخدم.**

---

## 1.1 المرحلة 2 — تحقق ساكن لعرض التصاميم (2026-11-17)

| # | التحقق | الطريقة | النتيجة |
|---|---|---|---|
| S-15 | صحة JavaScript | `node --check Docs/design-preview/preview.js` | ✅ لا أخطاء |
| S-16 | توازن أقواس CSS | عدّ `{` و`}` في `preview.css` | ✅ الرصيد 0 |
| S-17 | بنية HTML | فحص تطابق فتح/إغلاق الوسوم | ✅ لا وسوم غير مغلقة |
| S-18 | المعرفات والمراجع | فحص تكرار `id` ومراجع `href="#..."` و`getElementById` | ✅ لا تكرار، ولا مراجع مفقودة |
| S-19 | نطاق المرحلة | مراجعة الملفات المعدّلة | ✅ لا تغيير جديد في C# خلال المرحلة 2؛ الملفات الجديدة داخل `Docs/design-preview` فقط |

**ملاحظة:** لم يُفتح أي متصفح ولم تُشغَّل الصفحة ضمن الجلسة؛ الفحص ساكن فقط. على المستخدم فتح `Docs/design-preview/index.html` واختيار التصميم.

---

## 1.2 المرحلة 3 — تحقق ساكن لتنفيذ الثيمين (2026-11-18)

| # | التحقق | الطريقة | النتيجة |
|---|---|---|---|
| S-20 | صحة JavaScript للعرض | `node --check Docs/design-preview/preview.js` | ✅ لا أخطاء |
| S-21 | توازن أقواس CSS | عدّ `{` و`}` في `preview.css` | ✅ 488/488 |
| S-22 | رموز الثيم | جرد كل `Theme.*` مستخدمة ومقارنتها بـ`Theme.cs` | ✅ كل الرموز موجودة |
| S-23 | بقايا ألوان/زوايا ثابتة | بحث `Brushes.White/Black` و`new CornerRadius` | ✅ المتبقي محتوى مقصود (صفحات PDF، فيديو، QR، دوائر) |
| S-24 | توازن أقواس C# | عدّ `{}` و`()` في 28 ملفاً معدّلاً | ✅ لا اختلال |
| S-25 | سلامة الفروق | `git diff --check` | ✅ لا أخطاء مسافات |

**ملاحظة:** لم يُنفَّذ Build أو تشغيل أو اختبار واجهة. هذه التحققات لا تُعد دليلاً على نجاح تشغيلي.

---

## 1.2.1 دفعة إصلاحات ما بعد البناء (2026-11-18)

| # | التحقق | الطريقة | النتيجة |
|---|---|---|---|
| S-26 | مفاتيح موارد الثيم | استخراج كل `Theme.*` من `Res(...)`/`SetResourceReference(...)` ومقارنتها بـ`Theme.Publish()` | ✅ لا مفاتيح ناقصة |
| S-27 | عدم تجميد الفرش | البحث عن فرش `Theme` داخل `Style`/`ControlTemplate`/`Setter`/`FrameworkElementFactory` | ✅ المتبقي أنصاف أقطار (`CornerRadius`) وخط `Theme.Icons` الثابت فقط |
| S-28 | توازن أقواس الملفات المعدّلة | عدّ `{}` و`()` في UI/Theme/Settings/QuickLauncher/Notepad/Wheel/QuickWheel | ✅ متوازنة |
| S-29 | سلامة الفروق | `git diff --check` | ✅ لا أخطاء مسافات (تحذيرات CRLF فقط) |
| S-30 | قالب السكرول بار | مراجعة أن `Track` يُبنى بعناصر خصائص XAML لا `AppendChild` | ✅ `Track.DecreaseRepeatButton`/`Thumb`/`IncreaseRepeatButton` |
| S-31 | تخطيط الإعدادات | قراءة `SettingsWindow.Make` | ✅ 820 px، تنقّل 190 px، تمرير 360–468، ستة تبويبات |
| S-32 | توسيط النص | قراءة قالب `TextBox` | ✅ مشغّل `VerticalContentAlignment=Center` يوسّط حامل النص + `MinHeight 32` + حشوة 9,4، والمحررات متعددة الأسطر على `Top` |
| S-33 | عجلة الخيارات | قراءة `WheelGeometry.LabelWidth/LabelFontSize` واستخدامهما في العجلتين | ✅ عرض محسوب، خط متقلّص، التفاف، حشوة |
| S-34 | الصفحة الافتراضية | قراءة `Program.cs` و`Settings.cs` | ✅ Paper & Ink + Light، والأنماط تُثبّت قبل النوافذ |
| S-35 | تجميد فرش التطبيق | مراجعة `Theme.Publish` و`ResourceDictionary.SealValue` في WPF | ✅ يُنشر `Clone` مجمّد فقط؛ الفرش الحيّة خارج `Application.Resources` |
| S-36 | حماية `Apply` | قراءة `Theme.Set` | ✅ أي فرش مجمّد يُستبدل بنسخة جديدة، فلا يتوقف التبديل |
| S-37 | تباعد العناصر | قراءة `UI.Row`/`FieldRow`/`Segmented`/`Button` و`SettingsWindow`/`ClipboardWindow` | ✅ هوامش وحشوات موحّدة 4/8/12/16 |
| S-38 | سلامة الفروق | `git diff --check` | ✅ لا أخطاء مسافات (تحذيرات CRLF فقط) |
| S-39 | مصنع القوائم | قراءة `UI.Menu`/`UI.MenuEntry` واستخدامهما في Tray/Floats/PdfWindows | ✅ مراجع موارد حيّة لكل عنصر، وقائمة الشريط تُفتح يدوياً وتُعاد بناؤها عند `Theme.Changed` |
| S-40 | شفافية التحديد | قراءة `SnippingOverlayWindow` | ✅ `Background = Brushes.Transparent` + `IsHitTestVisible = false` والإطار بلون الأكسنت |
| S-41 | مفاتيح أنصاف الأقطار | جرد `Theme.Radius*` مقابل `Publish` واستخدامات `SetResourceReference` | ✅ 45 موضعاً في 18 ملفاً، ولا قيم `Theme.*Radius` متبقية |
| S-42 | رسم الزوايا اليدوي | قراءة `UI.RefreshOpenWindows` و`MediaKit`/`AudioWindows` | ✅ `InvalidateVisual` لكل شجرة نافذة مفتوحة، والقيم تُقرأ داخل `OnRender` |
| S-43 | تقريب إطار DWM | قراءة `Native.RoundCorners` ومواضع الاستدعاء | ✅ Paper → `ROUNDSMALL`، Graphite → `ROUND`، ويُعاد عند تبديل الثيم |
| S-44 | سلامة الفروق والأقواس | `git diff --check` وعدّ `{}`/`()` في 22 ملفاً معدّلاً | ✅ لا أخطاء مسافات ولا اختلال أقواس |

**ملاحظة:** التحققات ساكنة فقط؛ لا Build/تشغيل/اختبار واجهة. يلزم بناء المستخدم واختبار T-10/T-11.

---

## 1.3 المرحلة 4 — تحقق ساكن لعارض النصوص المنسّق (2026-11-23)

> نُفِّذ بعد قرار المستخدم بإلغاء WebView2/KaTeX/PDF.js. التحقق هنا ساكن فقط؛ لا Build ولا تشغيل.

| # | التحقق | الطريقة | النتيجة |
|---|---|---|---|
| S-45 | استخدام Markdig/WebView2 | بحث `Markdig`/`WebView2` في `src` | ✅ Markdig في `Formats` و`MarkdownFlow`؛ WebView2 في `PdfPrinter` فقط |
| S-46 | تغطية Markdown | قراءة `MarkdownFlow.AddBlock`/`AddInline` ومقارنتها بواجهات Markdig | ✅ عناوين، فقرات، كود مسوّر/عادي، جداول، قوائم، اقتباسات، فواصل، footnotes، HTML، صور، روابط |
| S-47 | تعارض أسماء WPF/Markdig | فحص `using` والبدائل (`MdTable`/`WpfBlock`/`WpfList`) | ✅ كل تعارض مُستعار صراحةً |
| S-48 | واجهات Markdig المستخدمة | `Assembly.LoadFrom` + انعكاس على `netstandard2.0` | ✅ `LiteralInline.Content` حقل، `CodeInline.Content` خاصية، `AutolinkInline.Url`، `TaskList.Checked`، `TableRow.IsHeader`، `FootnoteLink.Index` |
| S-49 | LaTeX | قراءة `MathText.Protect`/`Parse`/`Command` | ✅ `$…$`، `$$…$$`، `\(…\)`، `\[…\]`، كسور، أسس، جذور، رموز؛ المجهول يبقى نصاً |
| S-50 | عزل الرياضيات عن Markdown | قراءة منطق العلامات الخاصة (`\uE000`/`\uE001`) | ✅ الكتل البرمجية والكود المضمّن لا يُمسّان، و`$` السعرية تُترك |
| S-51 | أمان المسارات | قراءة `FlowKit.LoadImage` و`MarkdownViewer.OpenTarget` | ✅ الصور داخل مجلد المستند فقط، وفحص بروتوكول الروابط قبل `Process.Start` |
| S-52 | دورة حياة النافذة | قراءة `PreviewWindow` | ✅ يرث `ToolWindow`/`CloseOnce`، و`OnClosed` يبطل الرمز، ولا `Show` مكرر |
| S-53 | مستهلكو العارض | بحث `MarkdownViewer.` في `src` | ✅ `OpenPreview` في Clipboard×3 وNotepad×2، و`OpenFile` جديد للعجلة/الإفلات |
| S-54 | الثيم الحيّ | قراءة مراجع الفرش في `FlowKit`/`DocFlow`/`MarkdownFlow` | ✅ فرش حيّة + `SetResourceReference` للزوايا |
| S-55 | سلامة الفروق والأقواس | `git diff --check` وعدّ `{}`/`()` في الملفات الجديدة والمعدّلة | ✅ لا أخطاء مسافات ولا اختلال أقواس |

**ملاحظة:** يلزم بناء المستخدم ثم اختبار T-13.

---

## 1.4 الدفعات A–E — تحقق ساكن (2026-11-25)

> تحقق قراءة كود فقط بعد تجميد اللقطة، إصلاح استعادة النوافذ، فصل المعاينة عن العارض، PDF بحد 256MB، وقارئ LaTeX الموسّع. لا Build ولا تشغيل.

| # | التحقق | الطريقة | النتيجة |
|---|---|---|---|
| S-56 | تجميد صورة اللقطة | قراءة `SnippingOverlayWindow` | ✅ الصورة الملتقطة أول عنصر خلف القناع، `Stretch.Fill`، جودة عالية، `IsHitTestVisible = false`، وتُعاد مطابعتها عند `SizeChanged` |
| S-57 | استعادة النوافذ المصغّرة | قراءة `WindowLifecycle.ActivateIfOpen`/`BringToFront` و`ToolWindow.Present` | ✅ إعادة `WindowState.Normal` قبل `Activate`، وعرض المخفية، والتركيز بعدها |
| S-58 | فصل المعاينة عن العارض | قراءة `MarkdownViewer` و`DocumentViewer` | ✅ المعاينة بلا Open/سحب ملفات أخرى؛ العارض وحده يملك Open والسحب والتبويبات |
| S-59 | حفظ التبويبات | قراءة `PreviewTabsStore` | ✅ `preview-tabs.json` في مجلد الإعدادات، 20 تبويباً، المسار/الترتيب/النشط/التمرير/التكبير، وتجاهل المفقود |
| S-60 | التكامل مع العجلتين | قراءة `Catalog.Actions` و`Windows/Catalog` و`QuickWheelWindow` و`Settings` | ✅ `action.open` للملفات القابلة للعرض، تسجيل `documents`، إضافته إلى Ctrl+Space وقائمة الأدوات، وترحيل `QuickToolsVersion` |
| S-61 | واجهة PDFtoImage | انعكاس على `PDFtoImage 5.4.0` ومقارنة `PdfOps` | ✅ `GetPageSizes(Stream, bool, string?)` و`RenderOptions` بالوسائط المسمّاة المطابقة |
| S-62 | حد ذاكرة PDF | قراءة `PdfView` | ✅ `BudgetBytes = 256MB`، إزالة أقدم صفحة عند التجاوز، وتفريغ تبويبات PDF غير النشطة |
| S-63 | رسم الصفحات عند الطلب | قراءة `PdfView.QueueVisible`/`RenderAsync` | ✅ مكان لكل صفحة بمقاسها، 6 رسمات لكل مسح، فتح/إغلاق الملف لكل صفحة، وحماية `generation`/`_disposed` |
| S-64 | التكبير والتمرير | قراءة `PdfView.SetZoom` و`DocumentViewer` | ✅ مقاسات الصفحات تتبع التكبير، نسبة التمرير تُحفظ وتُستعاد، و`QueueVisible` بعد إبطال الرسم |
| S-65 | تغطية LaTeX | قراءة `TexFlow` وقوائم الأوامر/البيئات | ✅ أقسام، قوائم، اقتباسات، كود، جداول، صور، روابط، حواشٍ، مراجع، نظريات، تنسيق، رموز، ورياضيات عبر `MathText` |
| S-66 | إصلاحات النص الحرفي | قراءة `MathText`/`TexFlow.RemoveComments` | ✅ `$` داخل `verbatim/lstlisting/minted` و`\verb` محمي، و`\\[2mm]` ليس رياضيات عرض |
| S-67 | أوامر التنسيق | قراءة `SkipIgnored` | ✅ تُسقط وسائطها فقط، ولا تبتلع بقية السطر |
| S-68 | سلامة البنية الساكنة | `git diff --check` + فحص توازن الأقواس | ✅ لا أخطاء مسافات؛ أقواس `TexFlow`/`MathText` متوازنة (فحص نصي يتجاهل النصوص والتعليقات) |
| S-69 | تحسينات PDF (بعد الدفعة E) | قراءة `PdfView` و`DocumentViewer` | ✅ `PageCount/CurrentPage/GoToPage`، حدث `PageChanged`، `FitWidthZoom/FitPageZoom`، شريط صفحة و`Ctrl+G`، مفاتيح `PageUp/PageDown/Home/End`، زر Open in app، رسالة PDF المحمي، مدى تكبير 40–250% وDPI حتى 250 |
| S-70 | تمرير PDF وأداء البحث الثنائي | قراءة `PdfView` | ✅ `DispatcherTimer` ~90ms لتأخير المسح، `MaxRendersPerScan = 3`، `BitmapScalingMode.Linear`، وحساب الصفحة الحالية ببحث ثنائي |
| S-71 | زر فتح واحد | قراءة `DocumentViewer` | ✅ لا زر Open في التذييل؛ زر `+` في شريط التبويبات يظهر فقط عند وجود تبويبات، وزر Open الكبير يظهر في الواجهة الفارغة |
| S-72 | طبقة نص/بحث PDF | قراءة `PdfOps` و`PdfView` و`DocumentViewer` | ✅ `PageWords/FindPageAsync` بإحداثيات دوران، طبقة كلمات شفافة، تحديد/نسخ/قائمة سياق، تمييز نتائج البحث، شريط بحث `Ctrl+F/F3/Enter/Shift+Enter/Escape`، وكاش كلمات محدود |
| S-73 | إزالة Export من العارض | قراءة `DocumentViewer` | ✅ لا زر/منطق Export في التذييل؛ تبويبات النص تحتفظ بالنسخ، وPDF يبقى بلا تصدير نصي كما قبل |
| S-74 | توحيد تفاعل الحافظة/المفكرة | قراءة `ClipboardWindow` و`NotepadWindow` | ✅ نقرة مفردة تحديد بصري فقط؛ نقرة مزدوجة فتح تعديل/تفاصيل (أو معاينة صورة بالحافظة)؛ قائمة سياق يمنى موحدة للإجراءات؛ إزالة زر تعديل البطاقة المكرر من الحافظة |
| S-75 | معاينة مؤقتة من الحافظة/المفكرة | قراءة `ClipboardWindow` و`NotepadWindow` | ✅ «Open in viewer» يفتح `MarkdownViewer.OpenPreview` (معاينة مؤقتة) ولا يستدعي `DocumentViewer.Present` |
| S-76 | بحث FlowDocument وتمرير أكثر سلاسة | قراءة `DocumentViewer` | ✅ شريط البحث يعمل لتبويبات PDF وFlowDocument؛ FlowDocument يستخدم البحث في `TextRange` مع تمييز المطابقة، ومعالجة `PreviewMouseWheel` للتمرير عبر `ScrollViewer` الداخلي |
| S-77 | تكافؤ المعاينة المبسطة | قراءة `MarkdownViewer` | ✅ شريط بحث `Ctrl+F/F3/Enter/Shift+Enter/Escape` وزر Find، تمرير `PreviewMouseWheel` عبر `ScrollViewer` الداخلي، تحديد/نسخ، مع بقاء التكبير وRTL والتصدير |
| S-78 | بطاقات الحافظة/المفكرة بلا أزرار وظائف | قراءة `ClipboardWindow` و`NotepadWindow` | ✅ أزيلت أزرار النسخ/التثبيت/الحذف/المعاينة/الحفظ من البطاقات؛ الإجراءات في قائمة السياق؛ النقر الأيمن يضلل الكارد نفسه (خلفية AccentSoft وحد LineStrong) |
| S-79 | دعم LaTeX/HTML في المعاينة المبسطة | قراءة `TexFlow` و`MarkdownViewer` | ✅ `TexFlow.LooksLikeLatex` يكشف preamble/البيئات/الأوامر البنيوية دون تحويل Markdown ذي الرياضيات؛ `MarkdownViewer` يستخدم `TexFlow.FromLatex` و`HtmlReader`+`DocFlow` قبل Markdown/النص العادي |
| S-80 | منع تصغير المالك عند إغلاق التابع | قراءة `UI.cs` و`Native.cs` و`NotepadWindow` | ✅ `ToolWindow` يفصل المالك فعلياً على مستوى Win32 في `Closing` (`SetWindowLongPtr` مع `GWL_HWNDPARENT = 0`) لأن `Owner = null` يعيد أبوة نوافذ `ShowInTaskbar = false` إلى نافذة WPF المخفية؛ ويخفي النافذة قبل الفصل تفادي وميض زر شريط المهام، ويستعيد سلسلة المالكين كشبكة أمان. وصار محرر الملاحظة مثل حوار تعديل الحافظة تماماً (`Owner` بلا `ShowInTaskbar = false`، يظهر في شريط المهام) لإزالة الفرق البنيوي الوحيد بين المسارين |
| S-81 | إزالة تضليل البطاقة السابقة فوراً | قراءة `ClipboardWindow` و`NotepadWindow` | ✅ `Highlight` يمر على كل `itemsPanel.Children` بدل مرجع `selectedCard` قد يصبح قديماً بعد `RefreshList`؛ لا متغير مرجعي متبقٍ |
| S-82 | إعادة قائمة المفكرة/الحافظة إن صغّرها النظام | قراءة `WindowLifecycle` و`NotepadWindow`/`ClipboardWindow` | ✅ `WindowLifecycle.KeepRestored` يعيد النافذة إلى `Normal` عند `StateChanged` إن صارت `Minimized` وهي ليست في طور الإغلاق؛ مطبّق على قائمتي المفكرة والحافظة |
| S-83 | عدم إغلاق القائمة أثناء حوار حفظ الملف | قراءة `WindowLifecycle` و`NotepadWindow`/`ClipboardWindow`/`MarkdownViewer` | ✅ `WindowLifecycle.HoldAutoClose` يرفع عدّاداً على خاصية مرفقة يفحصه `CanAutoClose`، ويُطبَّق حول `SaveFileDialog.ShowDialog` فقط في تصدير الملاحظة، حفظ صورة الحافظة، تصدير نص الحافظة، وتصدير المعاينة؛ الإغلاق عند فقدان التركيز يبقى فعّالاً خارج هذا النطاق |
| S-84 | تكافؤ حوار الحافظة وتصدير النص من قائمة السياق | قراءة `ClipboardWindow` | ✅ حوار `Edit Clipboard Entry` صار يملك `Copy` و`Export...` مثل حوار المفكرة؛ `ExportText` يصدّر النص الحالي إلى `.md`/`.txt` مع اسم زمني؛ قائمة سياق العناصر النصية تضيف `Export...` مستقلاً عن المعاينة؛ والحوار بعرض 620 مثل حوار المفكرة حتى لا تُقص الأزرار الستة |
| S-85 | تأكيد الحذف وإعداداته | قراءة `ConfirmDialog` و`Settings`/`SettingsWindow` و`ClipboardWindow`/`NotepadWindow` | ✅ `ConfirmDialog.Ask` مملوك ومودال ويُعيد `false` عند Cancel/Escape؛ خياران مستقلان في تبويب General (`ConfirmClipboardDelete` و`ConfirmNoteDelete`) افتراضهما `true` ويُحفظان؛ حذف العنصر وClear History في الحافظة وحذف الملاحظة يمرون بالحوار عند التفعيل؛ إلغاء التحديد يحذف مباشرة |
| S-86 | حذف عنصر الحافظة بعد التأكيد | قراءة `ClipboardWindow` | ✅ بعد حوار التأكيد تُعاد قراءة `entries` من القرص ويُزال العنصر بالمعرّف (`RemoveAll(e => e.Id == item.Id)`) لا بالمرجع؛ ملف الصورة يُحذف بعد نجاح الإزالة، ثم `Save` و`RefreshList`، فلا يبقى عنصر فارغ |
| S-87 | فاصل سهم القوائم وأزرار الإضافة والتنقل بالأسهم | قراءة `UI.cs` و`NotepadWindow` و`ClipboardWindow` | ✅ سهم `ComboBox` صار بهامش 8px يساراً فلا يلاصق النص؛ حوار `New Note` يعرض `Cancel`/`RTL / LTR`/`Import...`/`Preview...` فقط وزرّه `Add`، وحوار `Add to Clipboard` بعرض 620 ويعرض `Cancel`/`RTL / LTR`/`Import...`/`Preview...`/`Add`، مع استيراد `.txt`/`.md` يستبدل المحتوى؛ `Up/Down` ينقلان التحديد بين البطاقات الظاهرة بلا التفاف ويُمرَّران إلى مجال الرؤية، و`Enter` يفتح المحدد (تعديل الملاحظة/تفاصيل النص/معاينة الصورة)، وأزرار النافذة تحتفظ بمفتاح Enter |
| S-88 | تحميل النصوص الطويلة على دفعات وسلامة النص الكامل | قراءة `NotepadWindow` و`ClipboardWindow` | ✅ كل حوار تحرير يحمّل 5000 حرف أولاً ثم يُلحق الدفعة التالية عند الوصول إلى أسفل مربع النص (`AppendNextChunk` + `ScrollChanged` + `DispatcherTimer` 120ms)؛ `IsUndoEnabled = false` أثناء التحميل حتى لا تتكدس وحدات تراجع؛ `CurrentContent`/`CurrentText` يُعيدان النص كاملاً للحفظ والنسخ والتصدير والمعاينة؛ التحرير قبل اكتمال التحميل يستدعي `FlushPending` فلا يُفقد الذيل؛ الاستيراد يضبط الحالة كمكتملة قبل استبدال النص؛ البحث في قائمتي الملاحظات والحافظة يعمل على `Content`/`Text` الكامل |
| S-89 | تسريع تخطيط FlowDocument | قراءة `FlowKit.cs` و`MarkdownFlow`/`DocFlow`/`DocumentViewer` | ✅ `IsOptimalParagraphEnabled = false` في `NewDocument`؛ كل بواني المستندات تمر عبره (Markdown/نص/HTML/LaTeX)؛ البناء غير المتزامن (`FromMarkdownAsync`/`FromPlainAsync`/`FromDocAsync` مع `yieldForUi`) يبقى، والنسخ المتزامنة `FromMarkdown`/`FromPlain`/`FromDoc` لا تُنتج `await` فعلياً فلا تحدث مصادرة خيط الواجهة |

**النتيجة:** تم توثيق اختبارات المرحلة 4 كحالات T-14..T-30. T-14..T-27 مؤكدة من المستخدم؛ T-28/T-29 (E-01 والأداء) وT-30 (تحميل النصوص الطويلة) تحتاج تحقق مستخدم بعد البناء.

---

## 1.5 المرحلة 8 وقارئ النصوص الافتراضي — تحقق وقياس (2026-12-03)

> نُفِّذ `dotnet build -c Release` بنجاح بعد إزالة كل أدوات القياس المؤقتة (بقي تحذير `NU1900` وتحقير `Hud.Style` السابقان). القياسات أدناه آلية عبر `--snapshot-window documents` على نسخة Release. لم تُشغَّل نافذة الشبكة بعد، والتحقق النهائي للمستخدم.

| # | التحقق | الطريقة | النتيجة |
|---|---|---|---|
| S-90 | قراءة عدادات الشبكة | قراءة `NetworkUsage` | ✅ `GetIfEntry2` لكل `NetworkInterface`، بلا `NetworkInformation` في مسار العيّنة، والوحدات 64-bit مع `InOctets`/`OutOctets` |
| S-91 | استمرارية الاستهلاك | قراءة `NetworkUsage` | ✅ إجماليات لكل محول ولكل يوم في `%APPDATA%\Adawat\network.json`، والكتابة خارج قفل البيانات، ودمج العيّنات بعد إعادة التشغيل |
| S-92 | تحديث الواجهة | قراءة `NetworkWindow` و`NetworkUsage` | ✅ عيّنة كل 3 ثوانٍ، تعداد المحولات مخزّن خارج خيط الواجهة، وتحديث النص/الرسم فقط عند تغيّر البصمة |
| S-93 | مداخل الشبكة والإعدادات | قراءة `Tray.cs` و`SettingsWindow` | ✅ «Network Usage…» في قائمة الأيقونة، واختيار المحول في تبويب الشبكة، والفارغ = Automatic، والثيم والوضع Light/Dark فقط |
| S-94 | تقطيع النص الطويل | قراءة `FlowChunksView` و`MarkdownFlow.Chunk`/`DocFlow.Chunk` | ✅ `ItemsControl` + `VirtualizingStackPanel` بإعادة تدوير وتمرير بالبكسل؛ الشرائح تُبنى كسولاً عند دخول مجال الرؤية، وTeX شريحة واحدة وPDF كما هو |
| S-95 | إزالة المستند الواحد الضخم | قراءة `DocumentViewer` و`MarkdownViewer` | ✅ لا يُرفق `FlowDocument` كامل للنصوص؛ الفتح يبني الشرائح الظاهرة فقط، وشاشات التحميل/الأخطاء/PDF بقيت كما هي |
| S-96 | بحث بلا قياس الشرائح السابقة | قراءة `FlowChunksView.Find`/`Reveal` | ✅ الترشيح على نص الشريحة المطبّع (حروف وأرقام فقط)، ثم انتقال تقديري بنسبة الأحرف وتصحيح بالمدى المُدرك، بلا `BringIndexIntoViewPublic` |
| S-97 | تقطيع خطّي للفقرات | قراءة `MarkdownFlow.SplitParagraphs` | ✅ مرور واحد بدل إعادة تقطيع الذيل (كانت تربيعية)، والتقطيع عند حدود الأسطر، ولا تُقطع إلا الأسطر الفردية الأطول من الحد |
| S-98 | سلامة البناء | `dotnet build -c Release` | ✅ نجح؛ لا أخطاء، وبقيت التحذيرات السابقة فقط |

### قياسات آلية (العارض، Release)

| الملف | الحجم | أقصى توقف لواجهة المستخدم | القفز إلى 50% | البحث |
|---|---|---|---|---|
| `medium.md` | 132KB | ~0.20s | ~0.05s | «Paragraph 599» ✅ |
| `large.md` | 803KB | ~0.23s | — | — |
| `large.txt` | 902KB | ~0.19s | ~0.04s | — |
| `big.md` | 6.4MB | ~0.20–0.27s | ~0.05–0.11s | «Section 9700» ✅ في ~0.23–0.33s |
| `huge-log.txt` | 7.2MB | ~0.15s | ~0.07s | — |

> قبل التغيير: مستند 900KB احتاج نحو 3.5 ثوانٍ لقياس واحد، و803KB Markdown ظل يُبنى بعد 40 ثانية عند إرفاقه. بعد التغيير صارت التكلفة محصورة في الشرائح الظاهرة، وظهر منتصف `big.md` و`huge-log.txt` صحيحاً بعد القفز.

---

## 1.6 تسمية Float وقوائم السياق — تحقق وبناء (2026-12-04)

> نُفِّذ `dotnet build -c Release` بنجاح، ورُسمت نافذة Float وقائمة سياق نموذجية آلياً للتأكد من الشكل. لم تُنشر النسخة ولم تُختبر التفاعلات يدوياً بعد.

| # | التحقق | الطريقة | النتيجة |
|---|---|---|---|
| S-99 | تسمية نافذة Float | قراءة `FloatWindow` | ✅ اسم افتراضي «Float»، زر قلم بجانبه، تحرير مباشر في الرأس، `Enter`/فقدان التركيز يحفظ، `Escape` يلغي، والاسم الفارغ يعود إلى «Float» ويُضبط كعنوان للنافذة |
| S-100 | منع اقتصاص القوائم | قراءة `UI.Menu`/`ContextMenuStyle`/`MenuItemStyle` | ✅ عرض أدنى 220px، سقف ارتفاع/عرض حسب الشاشة، `ScrollViewer` رأسي داخل القالب، حشوة 10×6 وخط 13px، والأيقونة بمسافة 7px |
| S-101 | الإغلاق عند النقر خارج القائمة | قراءة `UI.Menu` | ✅ `StaysOpen = false` لكل قوائم `UI.Menu()`، ومنها شريط النظام وFloat والحافظة والمفكرة |
| S-102 | سلامة البناء واللقطات | `dotnet build -c Release` + لقطة Float ولقطة قائمة | ✅ البناء ناجح؛ رأس Float يظهر «Float ✎ 2 files» بلا تداخل، والقائمة النموذجية تظهر كاملة بلا قصّ |

---

## 1.7 مراقب السرعة داخل شريط المهام — تحقق وبناء (2026-12-04)

> **ملاحظة تاريخية:** يصف هذا القسم المراقب القديم بأيقونة صينية وHide/Show Taskbar Monitor. أُزيلت الأيقونة وصار المراقب شريط وحدات في 2026-12-13؛ استخدم T-35 و1.8 للنسخة الحالية.

> رُكّب المراقب فعلياً كطفل لـ`Shell_TrayWnd` في جلسة لقطة منفصلة، ورُسمت صورة لشريط المهام تُظهره بجوار NetBalancer. نجح `dotnet build -c Release`، ولم تُنشر النسخة ولم تُختبر الإيماءات يدوياً.

| # | التحقق | الطريقة | النتيجة |
|---|---|---|---|
| S-103 | التركيب داخل الشريط | تشغيل `--snapshot-taskbar-live` + تعداد نوافذ `Shell_TrayWnd` + لقطة `PrintWindow` | ✅ ظهر طفل `HwndWrapper[Adawat…]` بعرض 104 نقاط داخل الشريط وبجوار NetBalancer، لا كنافذة عائمة |
| S-104 | شكل السطرين والثيم | لقطة `--snapshot-window taskbar` ولقطة حية | ✅ نقطة `Accent` أكبر (10 نقاط) مع فراغ واضح قبل المعدل، سهم رفع `Accent`، سهم تنزيل `Accent2`، سطران «0 B/s»، سطح وزوايا من الثيم |
| S-105 | النقر والقائمة والسحب والإفلات | مراجعة `TaskbarMonitor.cs` + `Tray.AppMenu` | ✅ النقر يفتح Network Usage، والزر الأيمن يفتح القائمة الكاملة المشتركة مع أيقونة الصينية (Network Usage، Quick Wheel، New Float، Close All Floats، Welcome Guide، Settings، Exit Adawat) وHide Taskbar Monitor، والسحب 18 نقطة يفتح Quick Wheel عند الإفلات، والإفلات يفتح عجلة الملفات بآخر وضع وتنتظر نقرة على زهرة |
| S-106 | تبديل العجلات بالفأرة وأزرار المفاتيح | مراجعة `WheelWindow.CycleMode`/`WheelTurned` + `DragMonitor` + لقطة عجلة | ✅ الدوران ينتقل Convert↔Tools↔Actions، ويظهر الموضع `2/3`، ويُحفظ `LastWheelMode`؛ خطّاف فأرة منخفض المستوى يلتقط الدوران أثناء سحب Shell أيضاً، ويُجمّع دلتا العجلات عالية الدقة. عجلة الإفلات تبقى بعد نهاية سحب Shell وتُفعَّل لاستقبال الدوران، وتُغلق بالنقر خارجها أو بالمركز. فوق العجلة ثلاث كبسولات Shift/Ctrl/Alt بخط 11.5 وحشوة 10×5، تُبرز الوضع النشط وتُبدّل العجلة أثناء السحب دون لوحة مفاتيح |
| S-107 | الإعداد والاستعادة | مراجعة `SettingsWindow`/`Settings.cs` | ✅ خيار «Show upload and download speeds inside the taskbar» في Network، ويشمله Restore Defaults، ويشغّل العيّنات السريعة ويوقفها |
| S-108 | البناء | `dotnet build -c Release` | ✅ ناجح في 2026-12-12 (بقيت `NU1900` وتحذير `Hud.Style` السابقان فقط) |
| S-109 | دمج أيقونة الصينية | مراجعة `Tray.SetMonitorMode`/`TaskbarMonitor.Refresh`/`Stop` + اختبار `H.NotifyIcon` منفصل | ✅ تُزال أيقونة `TaskbarIcon` بـ`TryRemove` وتُعاد بـ`ForceCreate`، لا بتغيير `Visibility`. الاختبار المنفصل: `start created=True`، `hide remove=True created=False`، `show created=True`، `hide2 remove=True` بلا استثناء. تُفرض الحالة في كل تحديث فتعود الإخفاء بعد إعادة تشغيل Explorer، وفشل الأيقونة لا يقطع المراقب |
| S-110 | حجز حيز في شريط المهام | `--snapshot-taskbar-live` + قياس `MSTaskSwWClass` كل 400ms أثناء 9 ثوانٍ | ✅ المراقب عند 549–679، والأزرار تقلّصت من 551–1328 إلى 687–1328 وثبتت طوال الاختبار، وبعد الإخفاء عادت 551–1328. يُعاد الحجز كل ثانية إن أعاد Explorer التخطيط |
| S-111 | اكتمال نصوص القائمة | `--snapshot-menu monitor` + `--snapshot-menu plain` | ✅ القائمة المشتركة تُرسم كاملة: Network Usage، Quick Wheel، New Float، Close All Floats، Welcome Guide، Settings، Hide/Show Taskbar Monitor، Exit Adawat؛ لا نقاط حذف ولا قصّ، مع أيقونة لكل عنصر |
| S-112 | سرعة التبديل بين الوضعين | مراجعة مسار `Settings`/`Hide Taskbar Monitor`/`Show Taskbar Monitor` | ✅ لم يبقَ هدم/بناء `HwndSource` في التبديل: النافذة تُخفى وتُظهر، والأيقونة تُزال/تُعاد وحدها. أُزيل سبب Hud والاستثناء، ولا يُحفظ إلا الإعداد مرة واحدة |
| S-113 | دقة العيّنات وسرعتها | تشغيل `NetworkMonitor` بعيّنة 500ms أثناء حركة شبكة + مقارنة | ✅ 10 قراءات متتابعة كل ~500ms: 11.0، 8.2، 8.9، 8.3، 10.1، 9.0، 8.3، 8.7، 8.2، 4.7 KB/s. تغيّرت مع الحركة بدل الثبات 3 ثوانٍ، واستُعيد `network.json` الأصلي بعد الاختبار (تطابق SHA-256) |

**ملاحظة:** المراقب نافذة طفل وليس Deskband COM؛ يحجز حيزه بضبط عرض `MSTaskSwWClass` لا بحجز شريط رسمي، ويدعم الشريط الأساسي فقط. إذا أعاد Explorer تخطيط الشريط فقد يعيد العرض مؤقتاً حتى دورة التحديث التالية (ثانية واحدة). هذه حدود مقصودة لتفادي تسجيل COM وإعادة تشغيل Explorer.

---

## 1.8 شريط الوحدات ومشغّل الموسيقى — تحقق ساكن (2026-12-13)

> تحققات قراءة كود ولقطات آلية، لا تُعد دليلاً على نجاح تشغيلي. السلوك الصوتي والسحب والإفلات ينتظران T-35.

| # | التحقق | الطريقة | النتيجة |
|---|---|---|---|
| S-114 | حذف أيقونة صينية النظام | بحث `TaskbarIcon`/`H.NotifyIcon`/`ShowTaskbarMonitor` في `windows/src` | ✅ لا نتائج؛ حُذف `TaskbarIcon` و`TryRemove`/`ForceCreate` وأُخرجت `H.NotifyIcon.Wpf` من المشروع |
| S-115 | المدخل الوحيد | قراءة `AdawatApp.OnStartup`/`Tray.AppMenu`/`TaskbarMonitorView` | ✅ لا إنشاء `Tray`؛ النقطة تعرض القائمة، وتسحب للأعلى للعجلة، وتقبل الإفلات، ولكل كبسولة نافذتها |
| S-116 | النقطة وحدها والطي | قراءة `TaskbarMonitor.Refresh`/`Fit`/`MaxWidthDip` | ✅ العرض لا يقل عن `DotWidth` (30)؛ الإخفاء الكامل يترك النقطة، والطي يبدأ من FPS وينتهي بالشبكة ولا يهبط تحت 120 نقطة لأزرار المهام |
| S-117 | مفاتيح الوحدات | قراءة `SettingsWindow`/`Tray`/`Settings` | ✅ ستة مفاتيح في الإعدادات والقائمة، كلها تحفظ وتستدعي `RefreshDeferred()`، ويشملها Restore Defaults |
| S-118 | الموسيقى والحفظ | قراءة `MusicLibrary`/`MusicPlayer`/`MusicWindow` + برنامج اختبار مؤقت على `MusicLibrary` | ✅ `music.json` ذري، قوائم متعددة، إضافة/إدراج/حذف/نقل/إعادة تسمية، عشوائي وتكرار وصوت محفوظ. تحقق فعلي: الإضافة إلى قائمة فارغة تختار أول ملف، ونقل المقطع يتبع الاختيار، ونقل القائمة يبقيها نشطة، والملف يحفظ القائمتين والاسم الجديد. أُغلق الاختبار وحُذف `music.json` التجريبي |
| S-119 | حدود الحساسات | قراءة `SystemMetrics` + برنامج اختبار مؤقت يقرأ العيّنة 4 مرات | ✅ تحقق فعلي: CPU 4.8–11.3%، GPU 0.1–0.2% مع `GpuAvailable=True` (بعد قبول حالة PDH `NEW_DATA`)، RAM 64.6% من 16264MB. الحرارة وFPS `null` فتعرض الوحدات `—` وتلميحاً، بلا استثناء |
| S-120 | البناء واللقطات | `dotnet build -c Release` + `--snapshot-window taskbar/music/menu/settings-network` | ✅ بناء ناجح 2026-12-13 (بقيت `NU1900` و`Hud.Style` فقط)، واللقطات تُظهر النقطة والكبسولات الست وأزرار النقل وخط التقدّم ونافذة الموسيقى كاملة |
| S-121 | إصلاح حذف القائمة وسحب النقطة | برنامج اختبار فعلي: WAV صامت، تشغيل، ثم `Stop`+`DeleteQueue` مع إعادة تشغيل في القائمة الباقية؛ وقراءة مسارات النقطة | ✅ الصوت يتوقف (`IsPlaying=False`)، ويُفرغ المسار المفتوح، وتُحذف القائمة ويُضبط النشط، ويعمل التشغيل مجدداً بلا تعليق. مسار السحب يلتقط النقطة نفسها ويقيس إحداثيات الشاشة مع احتياط الإفلات؛ يبقى الفحص اليدوي في T-35 |
| S-122 | الأغلفة والفيديو وإعادة التسمية | برنامج اختبار فعلي على `MusicArt` و`MusicLibrary` بملفات MP3/FLAC/M4A وصورة مجلد | ✅ استُخرج الغلاف من APIC وPICTURE و`covr` ومن `cover.png` (192×192 بعد الفك)، والملف بلا غلاف أعاد `null`، وقُبل `.mp4` في القائمة، ونجحت إعادة التسمية مع الحفظ وتجاهل الاسم الفارغ. حُذفت ملفات الاختبار وأُعيد `music.json` |
| S-123 | النافذة المصغّرة والغلاف بصرياً | `--snapshot-window music` بعد تهيئة مؤقتة لمقطع بغلاف مجلد حقيقي | ✅ اللقطة 620×524 بدل 880×690، الغلاف 76 مستدير، والعنوان والقائمة والتقدّم والنقل والصوت و«New queue» ظاهرة بلا قص |
| S-124 | تلوين شريط المهام فور تبديل الثيم | تركيب الشريط الحقيقي عبر `TaskbarMonitor.Refresh` ثم `Theme.Apply(GraphitePro, Dark)` و`UI.InstallThemeResources` أثناء عمله | ✅ تحوّلت الكبسولات والأيقونات والنقطة إلى لوحة Graphite Pro الداكنة فوراً على شريط المهام الفعلي، بلا إعادة تشغيل Explorer، ثم أُوقف الشريط وأُعيدت مساحة الأزرار |
| S-125 | أوضاع قراءة الذاكرة | `dotnet build -c Release` ثم `--snapshot-window taskbar` بثلاث قيم مؤقتة لـ`TaskbarRamMode` (`UsedGb`، `FreeGb`، `Percent`) مع نسخة احتياطية من `settings.json` | ✅ «Used» و«Free» ظهرا بالغيغابايت بمنزلة عشرية واحدة واتسعت كبسولتهما إلى 68 dip، و«Percent» عادت بالنسبة والكبسولة 54، ثم أُعيدت الإعدادات الأصلية |
| S-126 | أنبوب المساعد والرسائل | مساعد فعلي (`Adawat.exe --sensor-helper`) مع عميل اختبار مؤقت يرسل `fps:on` ويقرأ 5 أسطر ثم `shutdown` | ✅ 5 رسائل JSON متتالية خلال 5.8 ثوانٍ: `gpuTemp` 39–41، `pawnio=true`، `status="helper is not elevated"`، ثم خروج المساعد بعد 0.5 ثانية من `shutdown` مع إيقاف PresentMon. سبق ذلك إثبات سبب توقف الأنبوب المتزامن ببرنامج `PipePatternTest` (مقبض متزامن + قراءة معلّقة = كتابة معلّقة) وإصلاحه بمقبض متداخل |
| S-127 | FPS للنافذة الأمامية | نافذة WPF متحركة في المقدمة (`AnimatedWindow`) مع المساعد والعميل | ✅ `fpsSource=true` بعد بدء PresentMon، ثم `fps` = 40، 57، 57، 65 (تارة 43، 64، 65، 58) مطابقة لحركة النافذة الأمامية، و`null` حين لا إطارات. صُحّح أثناء الفحص أن `StartPresentMon` كان يصفّر `_fpsOn` عبر `StopPresentMon` |
| S-128 | قسم الحرارة وFPS في الإعدادات | `--snapshot-window settings-network` ولقطة أسفل الصفحة بعد التمرير ببرنامج اختبار | ✅ القسم يظهر بعنوانه وسطر الحالة وزر Enable الشرحين، بلا قصّ، ويُحدَّث كل ثانية دون إعادة بناء الزر إلا عند تغيّر حالة الاتصال |
| S-129 | مسار المدير ومهمة الدخول | Enable من Settings (UAC مرة واحدة) ثم فحص `Adawat Sensors` وقراءة حرارة CPU ثم Disable | ⚠️ بانتظار المستخدم: طلب `-Verb RunAs` أُلغي في محاولة آلية سابقة، ولم يُختبر بعد إنشاء المهمة من مساعد مرتفع ولا مرور الأنبوب من عملية عادية إلى خادم مرتفع (الواصف الأمني يضع تسمية إلزامية متوسطة) |
| S-130 | FPS بمطابقة اسم التطبيق | تشغيل `bin\Release\net10.0-windows10.0.22621.0\Adawat.exe --sensor-helper` (نسخة 02:06) مع نافذة Edge أمامية، والاتصال بالأنبوب وإرسال `fps:on` ثم قراءة 8 أسطر و`shutdown` | ✅ `fps` = 60–61 في كل قراءة مع `fpsSource=true` و`gpuTemp` 36–37°، والسجل أظهر `appColumn=0 pidColumn=1 timeColumn=8`، والمساعد خرج بالرمز 0 بعد `shutdown` وأُوقفت جلسات ETW وحُذفت ملفات الاختبار. (كان سبب الفراغ سابقاً أن PresentMon يسجّل الإطارات تحت عملية GPU/تصيير مختلفة عن PID النافذة الأمامية) |
| S-131 | صفحة Taskbar في Settings | `--snapshot-window settings-taskbar` و`--snapshot-window settings-network` بعد إعادة التنظيم | ✅ لقطة Taskbar (150KB) تعرض مفاتيح الوحدات و`RAM readout` وقسم «Temperature and FPS (administrator)» بلا قصّ، ولقطة Network (102KB) تعرض المحوّل والسجل فقط، و`Restore Defaults` يعيد `TaskbarRamMode` أيضاً |
| S-132 | موضع الشريط مع إخفاء NetBalancer | تركيب شريط حقيقي (`--snapshot-taskbar-live`) وقياس `Shell_TrayWnd`/`ReBarWindow32`/`MSTaskSwWClass`/Deskband ثم `ShowWindow(deskband, SW_HIDE)` والاستعادة | ✅ NetBalancer ظاهر: الشريط 343–474 والأزرار 481–1047؛ مخفي: الشريط 262–393 والأزرار 399–1047؛ مستعاد: 343–474 و481–1047؛ بعد خروج الاختبار: الأزرار 346–1047. الشريط يلتصق بجهة الصينية دائماً بلا تراكب ولا فراغ زائد |
| S-133 | `TaskbarLayout` والمنتقي والافتراضي | قراءة `Settings.cs` (التعداد والخيار والفحص في `Migrate`)، ولقطة `--snapshot-window settings-taskbar` | ✅ التعداد `UnifiedDock` (0) و`GlyphPills` و`SmartFocus`، الخاصية افتراضية UnifiedDock، وأي قيمة غير معرّفة تُعاد إلى UnifiedDock. صفحة Taskbar تعرض قسم Layout بمنتقي ثلاثي (Unified Dock / Glyph Pills / Smart Focus Slot) وشرحاً تحته، و`Restore Defaults` يعيد `TaskbarLayout` أيضاً |
| S-134 | Unified Dock (الافتراضي) | لقطات `taskbar-dock` بـGraphite Pro وPaper & Ink (Light/Dark) وبوضعي FreeGb وPercent وخطوط 8/12/13 مع نسخة احتياطية واستعادة لـ`settings.json` | ✅ النقطة ثم الشبكة المضغوطة بسطرين ثم الموسيقى بثلاثة أزرار وخط تقدّم ثم كبسولة واحدة فيها CPU/RAM/GPU/FPS بأربعة مقاطع وخطوط فاصلة رفيعة؛ العرض 380 dip في FreeGb بخط 12 وكل الوحدات، و352 في Percent بخط 12، و380 هو السقف فلا يتجاوز الشريط `MaxStripDip`. التلميح مستقل لكل مقطع عبر `Element.ToolTip` |
| S-135 | Glyph Pills | لقطات `taskbar-glyph` بالثيمين وبوضعي FreeGb/Percent وخطوط 12/13/8 | ✅ أيقونات متجهية 12px بلون Accent لكل حساس، قيمة فقط (اسم الحساس في التلميح)، ذاكرة مختصرة `X.XG`، وكبسولة موسيقى 54 عرضاً بزر تشغيل وخط تقدّم مع إظهار السابق/التالي عند التحويم. العرض 369 dip بخط 12 (FreeGb)، و380 بخط 13، و368 بخط 12 (Percent)، و334 بخط 8؛ لا قصّ للنصوص |
| S-136 | Smart Focus Slot واللوحة العائمة | لقطتا `taskbar-focus` و`taskbar-focus-panel` بالوضعين الفاتح والداكن + قراءة كود المؤقّت والنقر والتحويم | ✅ كبسولة واحدة (266 dip بخط 12) تعرض الاسم والقيمة ونقاط ترقيم النشطة منها ممطولة بلون Accent؛ لوحة 2×2 بعرض 216 تعرض قيم CPU/RAM/GPU/FPS وتُبرز الساخن بلون Accent. منطق الكود: تدوير كل 4 ثوانٍ، تثبيت بالنقر، عودة بالنقر الأيمن، تفضيل الحساس الأكثر خطورة عند العتبات، وإيقاف/إخفاء الكبسولة عن تعطيل كل الحساسات. التفاعل الحي (التحويم/النقر/التثبيت) بانتظار T-36 |
| S-137 | الطي و`MoreWidth` | لقطة `taskbar-dock` بخط 13 وFreeGb وكل الوحدات | ✅ طُويت GPU وFPS فظهرت كبسولة `⋯` وبقي CPU وRAM، وعرض الشريط 338 dip دون تجاوز 380؛ `MoreWidth` (38) يُحسب داخل `TotalFor` قبل قرار الطي. بقية التخطيطات بقيت ضمن 380 (Glyph 380، Focus 269) |
| S-138 | البناء والثيمات واللقطات | `dotnet build src\Adawat.App\Adawat.App.csproj -c Release` ثم تشغيل `Adawat.exe --snapshot-window` للقطات من مخرجات Release | ✅ بناء ناجح 2026-12-15 بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). اللقطات استخدمت `SystemMonitor.Start` فأظهرت ذاكرة فعلية (6.1–6.3 GB) وعروضاً مطابقة للقياس. لم يُشغَّل `--snapshot-taskbar-live` لأن نسخة Adawat للمستخدم كانت مفتوحة، ولم يُوقَف/يُعد تشغيل شيء؛ منطق الموضع/الحجز نفسه لم يتغيّر منذ S-132 |
| S-139 | حفظ التخطيط وافتراضية الملف القديم | إدخال `TaskbarLayout` مؤقتاً في `settings.json` بقيم GlyphPills ثم SmartFocus ثم UnifiedDock وتشغيل `--snapshot-window taskbar`، ثم استعادة الملف الأصلي والتحقق من التطابق | ✅ العروض 369 ثم 266 ثم 380 dip على التوالي، وغياب المفتاح من الإعدادات الأصلية يُحمَّل Unified Dock؛ أُعيد الملف الأصلي حرفياً (`restored=True`) ولم تُحفظ أي قيمة اختبارية |
| S-140 | نافذة الحساسات العائمة والاختيار الجزئي والثيمات | `--snapshot-window sensor-overlay` بالإعدادات الأصلية (Graphite Pro Light، بلا مفاتيح نافذة) ثم بـPaper & Ink Dark مع تعطيل GPU مؤقتاً وPercent، ثم استعادة `settings.json` | ✅ اللوحة الداكنة شبه الشفافة بحافة مستديرة وشريط Accent ظهرت بأقسام CPU/RAM/GPU/FPS كاملة افتراضياً (إثبات أن الحساسات الأربعة `true` عند غياب المفاتيح)، ثم ظهرت CPU/RAM/FPS فقط مع إخفاء GPU وبقيمة RAM بالنسبة؛ أُعيد الملف الأصلي حرفياً (`restored=True`) |
| S-141 | مفاتيح النافذة وRestore Defaults ووصف الإعدادات | قراءة `Settings.cs` (الخصائص والافتراضيات وفحص `Migrate`) و`SettingsWindow.cs` (قسم Sensor overlay وRestore Defaults)، ولقطة `--snapshot-window settings-taskbar` | ✅ `SensorOverlayEnabled=false` و`SensorOverlayCpu/Ram/Gpu/Fps=true` و`SensorOverlayLeft/Top=null`، وRestore Defaults يعيد الحقول الستة ويزامن FPS والنافذة، والقسم يظهر في صفحة Taskbar مع المفاتيح الفرعية والشرح |
| S-142 | إصلاح إخفاء الشبكة/الموسيقى في Unified Dock | تعطيل `TaskbarNetwork` و`TaskbarMusic` مؤقتاً في `settings.json` ثم `--snapshot-window taskbar-dock` ثم استعادة الملف | ✅ ظهرت النقطة وكبسولة Unified Dock فقط بلا بقايا للشبكة أو الموسيقى وبلا قصّ، والعرض مطابق للمحتوى الظاهر؛ أُعيد الملف الأصلي مطابقاً |
| S-143 | بناء ودورة حياة النافذة | `dotnet build src\Adawat.App\Adawat.App.csproj -c Release` وقراءة `Program.cs`/`SensorOverlay.cs`/`SensorBridge.cs` | ✅ بناء 0 أخطاء (تحذيرا `NU1900` و`Hud.Style` فقط)، `SensorOverlay.Refresh` بعد الشريط عند الإقلاع و`Stop` عند الخروج، إغلاق المستخدم يطفئ الإعداد بينما الإغلاق المدار لا يغيّره، و`SyncFps` يرسل `fps:on` إن احتاجته الوحدات أو النافذة. التفاعل الحي بانتظار T-37 |
| S-144 | تسريع زر مساعد الحساسات | قراءة `SensorHelper.cs`/`SensorBridge.cs`/`SensorHelperRuntime.cs` وفحص البناء | ✅ `Enable`/`Disable` يعيدان فوراً ويشغّلان `schtasks`/الانتظار/UAC في `Task.Run` مع حالتي `Starting/Stopping`؛ الجسر يستقصي الأنبوب كل 200ms مع عدّاد جيل، والمساعد يفتح الأنبوب قبل تهيئة PawnIO/LHM في خيط خلفي ويعلن `starting sensors`؛ مهمة `Adawat Sensors` تُنشأ عبر XML بلا قيود بطارية. التحقق الحي للسرعة مع UAC في T-37 |
| S-145 | الشبكة والموسيقى في النافذة العائمة والسجل التوسعي | قراءة `OverlayWidgets.cs`/`SensorOverlay.cs`/`Settings.cs`/`SettingsWindow.cs`، ولقطة `--snapshot-window sensor-overlay` بالإعدادات الأصلية (بلا مفاتيح نافذة) | ✅ ظهرت الخلايا الست CPU/RAM/GPU/FPS/NET/MUSIC وأزرار السابق/التشغيل/التالي، ما يثبت تفعيل `SensorOverlayNetwork/Music=true` افتراضياً وبناء الخلايا والمفاتيح من `OverlayWidgets.All`؛ النقر على NET يفتح Network Usage وعلى MUSIC يفتح Music Window والأزرار لا تبدأ السحب |
| S-146 | الاختيار الجزئي للخلايا الست | إيقاف `SensorOverlayGpu` و`SensorOverlayNetwork` مؤقتاً في `settings.json` ثم `--snapshot-window sensor-overlay` ثم استعادة الملف | ✅ ظهر CPU/RAM/FPS/MUSIC فقط مع فواصل صحيحة وبلا فراغ، وأُعيد `settings.json` الأصلي حرفياً (`restored=True`) |
| S-147 | حارس البقاء فوق الألعاب والبناء النهائي | قراءة `SensorOverlayWindow.ForceTopmost/WndProc` و`Native.HWND_TOPMOST`، ثم `dotnet build -c Release` | ✅ مؤقّت 500ms يعيد `SetWindowPos(HWND_TOPMOST)` بلا تفعيل ويحافظ على أسلوب النافذة ويتوقف فوق قائمة السياق، وخطّاف يعالج `WM_DISPLAYCHANGE/WM_DPICHANGED`؛ البناء 0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). التحقق الحي فوق GTA 5 (Borderless/Windowed) في T-37 |
| S-148 | تنظيف كامل عند الخروج | قراءة `Program.cs` (`OnExit`/`Step`) و`SensorHelper.ShutdownForAppExit` و`SensorBridge.WaitForLinkClosed` و`Floats.CloseAll`/`QuickWheel.Shutdown` | ✅ كل خطوة معزولة بـ`Step` (فشل واحدة لا يمنع البقية): Floats والعجلة السريعة وشريط المهام والنافذة العائمة والموسيقى ونافذة العجلة والمفاتيح العامة والمراقبات، ثم `quit` للمساعد وانتظار إغلاق الأنبوب 3s وإيقاف الجسر وإنهاء المهمة عند الحاجة، ثم خطّاف السحب |
| S-149 | حراسة المساعد بعد اختفاء الواجهة | قراءة `SensorHelperRuntime.WatchMainApp`/`StopAndEnsureExit` و`_idleTimer` | ✅ المساعد يراقب PID الأب (مسار UAC) أو كائن `Local\Adawat.SingleInstance` (مسار المهمة) ويتوقف عند خروج/انهيار الواجهة، ويوقف نفسه بعد دقيقتين بلا واجهة، ومؤقّت خروج قسري بعد 8s إن علقت مكتبة الحساسات |
| S-150 | منع بقاء PresentMon/المثبّت | قراءة `EnsureJob`/`Track` و`Native.CloseHandle` في `SensorHelperRuntime` | ✅ Job Object بـ`JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE` يُسند إلى PresentMon ومثبّت PawnIO؛ إغلاق المقبض في `finally` أو موت المساعد يقتل الأبناء تلقائياً |
| S-151 | GTA V Borderless الآمن | قراءة `GameOverlayCompat.cs` ومفتاح Settings وملف `GTA V\\settings.xml` الحالي | ✅ يستبدل قيمة `Windowed` 0 أو 1 بـ`2` بعد نسخة `.adawat-backup` لمرة واحدة، ويحافظ على ترميز الملف/BOM، ولا يكتب أثناء تشغيل اللعبة، ويعيد التطبيق كل 5s بعد إغلاقها؛ الملف الحالي `<Windowed value="0" />` وسيتحول عند أول تفعيل للنافذة (لم يُعدَّل في هذه الجلسة) |
| S-152 | حساس قراءة/كتابة القرص في الشريط واللوحة | قراءة `StorageMetrics.cs` و`Settings.cs` و`TaskbarMonitorView.cs` و`SensorOverlay.cs` و`OverlayWidgets.cs`، ثم برنامج تحقق حي مرجع `Adawat.Core.dll` يكتب ملف 16MB ويقارن `StorageMonitor.Live(ALL)` بمجموع `Live` لكل قرص، ثم لقطات `taskbar-dock`/`taskbar-glyph`/`taskbar-focus-panel`/`sensor-overlay`/`settings-taskbar` | ✅ سرد الأقراص C:…I: بنسب استخدام صحيحة مع الطراز الفعلي لكل وحدة (Samsung للأقسام C:/D: وWDC للباقي) وسعتها الكاملة والمتاحة، و`Volumes()` يقبل Fixed وRemovable (تُختبر الفلاشة حياً في T-40)، وظهر `Disk Write Bytes/sec ≈ 7.8MB/s` بعد الكتابة مع `Available=true`، وطابق `ALL` مجموع الأقراص في العيّنة نفسها، وأعاد `Selected()` عند `ALL` سعة 1.01 TB واستخدام 97.1%. اللقطات أظهرت خمسة حساسات: مقطع DISK في الشريط بسطرَي `R`/`W` مكدّسين وأيقونة قرص، وطيّه أولاً عند ضيق المساحة، ولوحة 2×3 يتسع فيها DISK للعمودين بسطرين، وخلية النافذة العائمة `ALL` ثم `R 0.0M` فوق `W 0.0M` بالألوان الساخنة، ومفتاح Storage وشرح Layout الخمسة في Settings. وبعد إصلاح الزحام صار لكل مقطع عرضه المستقل وضاقت النافذة العائمة 1248→1184 وSmart Focus 444→364 بكسل بلا سطر أفقي عريض. الوحدة ميجابايت ثابتة رغم أن وحدة شبكة المستخدم `Bytes`. لم يُعدَّل `settings.json` |
| S-153 | دعم ملء الشاشة الشامل وإزالته الآمنة | قراءة `GameOverlayCompat.cs` الجديد و`SettingsWindow.cs` و`SensorOverlay.cs` و`Settings.cs`، والبحث عن `SensorOverlayGtaBorderless`/«Keep GTA V borderless» في الكود، و`dotnet build -c Release` | ✅ حُذف الخيار وحقله من الإعدادات وRestore Defaults والقائمة؛ `ApplyIfWanted` يعمل عند `SensorOverlay.Refresh` وكل 5s، ويطبّق GTA Borderless تلقائياً، ويضيف `DXMAXIMIZEDWINDOWEDMODE` فقط عند `QUNS_RUNNING_D3D_FULL_SCREEN` لملف العملية الأمامية عبر `QueryFullProcessImageNameW`، ويسجّل المسارات في `overlay-compat.json`؛ `Undo` يزيل الرمز الذي أضافه Adawat فقط ويحفظ بقية رموز نفس الملف. لا حقن أو خطّافات، والبناء 0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). التطبيق الفعلي لأول لعبة حصرية بانتظار T-41 |
| S-154 | Smart Focus: الحساس الأساسي والتدوير الاختياري | قراءة `Settings.cs` (`SmartFocusSensor`/`TaskbarFocusRotate`)، `TaskbarMonitorView.cs` (`PrimaryFocusIndex`/`FocusOrder`/`Configure`/`CycleFocusAndPin`/`ResumeFocusAuto`/`UpdateFocusRotation`)، ولقطة `settings-taskbar` (1640×1196) ولقطة `taskbar-focus` (532×80) | ✅ الأساسي المختار (CPU/Memory/GPU/FPS/Storage) يظهر أولاً عند التدوير؛ `FocusOrder` يبدأ به ثم بقية المفعّلة، و`PrimaryFocusIndex` يرجع لأول مفعّل إذا عُطّل الأساسي. عند إيقاف Auto-rotate يُثبَّت الموضع على الأساسي في `Configure` و`UpdateFocusRotation`، والنقر يفتح اللوحة فقط بلا تبديل، ويمين الفأرة يعيد التلقائي من الأساسي. لقطة Settings أظهرت القسم الجديد بالمفتاح والمنتقي، ولقطة Smart Focus بقيت سليمة |
| S-155 | تمرير مستطيل الحساسات أفقياً في Unified Dock وGlyph Pills | قراءة `TaskbarMonitorView.cs` (`CreateSensorViewport`/`FitSensors`/`ApplyVisibility`/`UpdateSensorViewport`/`ApplySensorOffset` ومعالجات العجلة والسحب والمقبض)، ولقطتا `taskbar-dock` (760×80) و`taskbar-glyph` (760×80) مع قصّ الحافة السفلية | ✅ مستطيل الحساسات وحده داخل `_sensorHost` بعرض منفذ محسوب، والشبكة والموسيقى والنقطة خارجه. `FitSensors` يقلّص المنفذ قبل أي طي، ويطوي الموسيقى ثم الشبكة فقط إذا نزل المتاح تحت 56dip، ويعيد العرض الكلي بلا توسيع الحجز. عند الفائض يظهر شريط رفيع 3px ومقبض بنسبة المنفذ/المحتوى، ويختفي عند عدم الحاجة؛ العجلة والسحب والمقبض يحرّكون الإزاحة داخل الحدود. اللقطتان أظهرتا الشريط الرفيع أسفل مستطيل الحساسات والمحتوى مقصوصاً داخل الحدود بلا تجاوز، وبقيت Smart Focus بلا تغيير. اختبار التفاعل الحي في T-42 |
| S-156 | تنبيهات العتبات وبطاقة الإشعار العلوية | قراءة `AlertMonitor.cs` و`AlertNotifier.cs` الجديدين و`Program.cs` (`OnStartup`/`OnExit`) و`SettingsWindow.cs` (صفحة Alerts وRestore Defaults) و`Snapshots.cs`، ثم `dotnet build -c Release --no-restore` ولقطتا `settings-alerts` (1640×1196) و`alert-toast` | ✅ المراقب يفحص كل ثانية ويشترط تجاوزاً مستمراً ثانيتين ثم تهدئة 5 دقائق لكل مقياس، ولا يعيد التسليح إلا بعد التعافي بهامش، ويتجاهل القراءات الفاقدة/غير المنتهية. تغطي المقاييس التسعة: حرارة CPU/GPU، حمل CPU/GPU، ذاكرة مستخدمة/حرة، تخزين مستخدم/حر (يتبع القرص المختار أو ALL)، وFPS منخفض. البطاقة تطابق لغة Hud، `Topmost` وبلا تفعيل (`WS_EX_NOACTIVATE|WS_EX_TOOLWINDOW`)، بطابور وبقاء 6s وإيقاف عند المرور ونقر للإخفاء و`Test alert` و`Shutdown` عند الخروج. صفحة Alerts تظهر في التنقل وتُحفظ حدودها وتُستعاد في Restore Defaults. البناء 0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). التحقق الحي في T-43 |
| S-157 | عقود الترجمة والكتالوج والـmanifest | قراءة `TranslationContracts.cs` و`TranslationCatalog.cs` و`TranslationPackData.cs` و`TranslationService.cs` وتشغيل برنامج تحقق مرجع `Adawat.Core.dll` | ✅ `ITranslationProvider`/`TranslationService` يفصلان الواجهة عن ONNX ويقدمان `TranslateAsync`/`TranslateBatchAsync` وذاكرة مؤقتة و`Shutdown`؛ `TranslationRuntime` نقطة وصول واحدة؛ الكتالوج 7 لغات مع RTL للعربية و11 حزمة اتجاهية مع روابط `Xenova/opus-mt-*` وأحجام وبصمات وتراخيص (en-de وru-en CC-BY-4.0 والبقية Apache-2.0)؛ لا مزود Online في الكود؛ حزمة غير مثبتة ترفع `TranslationPackMissingException` |
| S-158 | مدير الحزم: تنزيل/إلغاء/استئناف/تحقق/حذف فعلياً | خادم HTTP محلي يدعم Range يخدم ملفات en-ar الحقيقية + برنامج تحقق مرجع `TranslationPackStore` | ✅ الإلغاء عند ~20MB يترك حالة NotInstalled وجزئياً 20,001,625 بايت؛ الاستئناف يكمل إلى 117,229,234 بايت ويتحقق من SHA-256 لـencoder/decoder/config وgit-blob-SHA1 لـtokenizer.json (طابقت manifest) ثم يكتب `installed.json` ويحذف مجلد التنزيل المؤقت؛ `IsInstalled=True` و`InstalledBytes=117,229,234`؛ الحذف يزيل المجلد والحالة NotInstalled؛ بصمة خاطئة → حالة Failed ورسالة Checksum mismatch وحذف الملف الجزئي |
| S-159 | المحرك المحلي ONNX وTokenizer: ترجمة en→ar فعلية دون إنترنت | تشغيل برنامج تحقق مرجع مع ملفات نموذج en-ar الحقيقية المنزَّلة مؤقتاً (encoder/decoder/tokenizer/config) | ✅ "Hello world"→"العالم"، "The weather is nice today."→"الطقس لطيف اليوم"، "Where is the nearest hospital?"→"أين هو أقرب مستشفى؟"، "Please turn off the lights and open the window."→"من فضلك أطفئ الأنوار وافتح النافذة"؛ أول تحميل ~3.4s ثم ~0.3–0.7s للسطر؛ إصابة الذاكرة المؤقتة ~1ms؛ الإلغاء يرفع `OperationCanceledException`؛ `Shutdown` نظيف؛ خرج tokenizer يطابق الحقيقي؛ إصلاح كاش الانتباه المتصالب وكاش فك التشفير الوهمي أعاد النتائج الصحيحة |
| S-160 | نافذة الترجمة وصفحة Settings ← Translation والربط واللقطات | قراءة `TranslationWindow.cs` و`SettingsWindow.cs` و`Settings.cs` و`QuickWheelWindow.cs` و`Tray.cs` و`Program.cs` و`Snapshots.cs`، ثم `dotnet build -c Release --no-restore` ولقطتا `translation` و`settings-translation` (بـAPPDATA مؤقت) | ✅ النافذة تضم المنتقيين والتبديل ومربعي RTL/LTR وأزرار Translate/Copy/Clear/Cancel ومسار تنزيل/استئناف الحزمة والرسائل وManage languages؛ صفحة 9 تضم الزوج الافتراضي وقائمة 11 حزمة بأزرار Download/Resume/Cancel/Delete وحالات وتقدّم ومساحة ومسار تخزين وشرح عدم الاتصال ومنع الحذف أثناء التنزيل؛ الهجرة تضيف الأداتين دون إعادة تفعيل المطفأ؛ Tray والعجلة و`OnExit` واللقطات موصولة؛ البناء 0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)؛ اللقطتان أظهرتا العناوين والأزرار صحيحة بعد إصلاح آخر `TextBlock`، مع رسالة عدم تثبيت الحزمة وزر Download English to Arabic وملخص 0 of 11 |
| S-161 | ترجمة الشاشة فوق OCR | قراءة `ScreenTranslateOverlayWindow.cs` و`ScreenTextExtractor.cs` وربطها في `QuickWheelWindow.cs`/`Tray.cs` | ✅ تلتقط الشاشة ثم OCR مع `CancellationToken` ولغة مصدر/auto، وتحوّل صناديق الأسطر إلى DIP وترجمتها دفعة واحدة عبر `TranslateBatchAsync`، وتعرض الترجمات فوق/قرب مواضعها باتجاه RTL/LTR حسب لغة الهدف، مع شريط أدوات (منتقيا الزوج/تبديل/نسخ الكل/إغلاق/إعادة ترجمة)، ونقر السطر ينسخه، وEscape/الإغلاق/النقر الأيمن يغلق دون تغيير الشاشة، ودعوة تنزيل الحزمة تفتح Settings ← Translation؛ التحقق الحي للـOCR/العرض في T-46 |
| S-162 | توافق ONNX Runtime المضمّن وملفات الترخيص | فحص `windows\lib\OnnxRuntime` و`Adawat.Core.csproj` ومخرجات Release | ✅ `Microsoft.ML.OnnxRuntime.dll` (210,488 بايت) و`win-x64\onnxruntime.dll` (11,569,696) و`win-arm64\onnxruntime.dll` (11,793,960) و`LICENSE.txt` و`ThirdPartyNotices.txt` مضمّنة، والمشروع ينسخ الأصلية حسب `RuntimeIdentifier` وملفَّي الترخيص إلى `Licenses\ONNX-Runtime-*.txt`؛ وُجدت الملفات في مخرجات Release وعملت الترجمة الفعلية بها |
| S-163 | تبسيط العجلة السريعة: أيقونات فقط بحشوة متوازنة | قراءة `Wheel/QuickWheelWindow.cs` و`Snapshots.cs`، ثم `dotnet build -c Release --no-restore` ولقطتا `quick-wheel` و`quick-wheel-hover` (600×600، بـAPPDATA مؤقت) | ✅ حُذفت تسمية العنوان تحت الأيقونة عبر `RenderIcon`، وبقيت الأيقونة وحدها داخل بلاطة `36×36` بحشوة `8` وحجم متكيّف (`16.5`/<9 أدوات `18`/≤6 `20`) متمركزة في البتلة، واسم الأداة يظهر في كبسولة المنتصف عند التأشير بحشوة `(10,7,10,7)`؛ اللقطتان مع 12 أداة أظهرتا أيقونات كاملة بلا قصّ ولا التصاق بالحواف، وتأشير «Translate Screen» عرض الاسم في سطرين داخل المنتصف؛ البناء 0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). التحقق الحي في T-47 |
| S-164 | تبسيط نافذة الترجمة واتجاه الناتج واللغات المشتقة وتحسين المحرك | قراءة `TranslationWindow.cs` و`TranslationCatalog.cs` و`SettingsWindow.cs` و`ScreenTranslateOverlayWindow.cs` و`OfflineTranslationProvider.cs` و`TranslationService.cs` و`UI.cs`، ثم `dotnet build -c Release --no-restore`، وبرنامج تحقق مرجع مع ملفات en-ar الحقيقية، ولقطتا `translation` و`settings-translation` (بـAPPDATA مؤقت) | ✅ النافذة 480px بلا شرح طويل ولا زر Manage languages، وعنوانا From/To عائمان على الحافة بلا مساحة إضافية؛ `outputBox` RTL تلقائياً حسب الهدف وزر RTL/LTR يقلبه ويُصفَّر عند تغيير الزوج/التبديل بينما `sourceBox` يتبع لغة المصدر ولا يتأثر بالزر؛ الكتالوج مشتق من manifest (7 لغات مع RTL للعربية، والاتجاهات حسب المصدر) وتستخدمه الإعدادات وترجمة الشاشة مع تعطيل التبديل غير المتاح؛ المحرك يعيد استخدام كاش الانتباه المتصالب ويستخدم حتى 8 خيوط ويحمّل الجلسات في `Task.Run` مع تسخين مسبق؛ النتائج en→ar الأربع مطابقة والتسخين ~2.2s ثم 262–641ms للسطر والنص متعدد الأسطر ناجح والذاكرة المؤقتة 0ms؛ البناء 0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). التحقق الحي في T-46 |
| S-165 | صندوق الترجمة الحي، قلب اتجاه الناتج كاملاً، أيقونات العجلة المتمايزة، نقر الحساسات وقائمتها الجديدة | قراءة `LiveTranslateBoxWindow.cs` و`ScreenTranslateOverlayWindow.cs` و`Native.cs` و`ScreenCapture.cs` و`TranslationWindow.cs` و`Catalog.cs` و`Wheel/QuickWheelWindow.cs` و`TaskbarMonitorView.cs` و`SensorPopup.cs` و`Snapshots.cs`، ثم `dotnet build -c Release --no-restore`، ولقطات `quick-wheel` و`quick-wheel-hover` و`sensor-popup` و`live-box` و`translation` و`settings-translation` (بـAPPDATA مؤقت)، واختبار WPF لانعكاس `TextAlignment.Left` مع RTL | ✅ زر Live Box يدخل وضع اختيار منطقة بالسحب ويستثني الصندوق الحي نفسه من الالتقاط (عُدِّلت آلية الالتقاط والتحديث وتجميع الفقرات في S-166)، ويحدث التقاط منطقه ومقارنة بصمته الشبكية فلا يعيد OCR/الترجمة بلا تغيّر فعلي؛ الصندوق شبه شفاف وفوق النوافذ وغير مفعِّل وقابل للسحب من الشريط وتغيير الحجم من المقبض مع Copy/Close واتجاه تلقائي حسب الهدف؛ `outputFrame` مع `outputBox` يقلبان مربع الناتج كاملاً بين RTL/LTR دون مس مربع المصدر؛ Extract Text صار إطار مسح `EE6F` وTranslate `A字` وFix Layout لوحة مفاتيح؛ النقر الأيسر بلا سحب على مستطيل الحساسات أو Smart Focus يفتح `SensorPopup.Show()` مع بقاء السحب والتمرير الأفقي ومقبض الشريط وعجلة Smart Focus وتدويرها ويمين الفأرة للعودة للتلقائي؛ القائمة بلا عنوان «Sensors» وببطاقات أيقونة/تسمية/قيمة وتحديث كل ثانية وإغلاق خارجي/Escape؛ اللقطات أظهرت الأيقونات المتمايزة والبطاقات الست والصندوق الشبه الشفاف بنص عربي RTL؛ البناء 0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). التحقق الحي في T-48 |
| S-166 | إصلاح الصندوق الحي (الرعشة/الالتقاط الذاتي/الحد الأدنى للصندوق/البياض والتعليق/الفقرات/التحديث عند الحركة أو تغيّر المحتوى) وشاشة Translate باختيار الوضع وترجمة المنطقة المحددة | قراءة `LiveTranslateBoxWindow.cs` و`ScreenTranslateOverlayWindow.cs` و`RegionTranslateWindow.cs` و`ScreenTextExtractor.cs` و`Native.cs` و`Snapshots.cs`، واختبارات WPF/WinForms مستقلة لـ`SetWindowDisplayAffinity` مع نافذة غير طبقية و`BitBlt` و`ShowWindow` ولاختبار Acrylic/`SetWindowRgn`، ثم `dotnet build -c Release --no-restore`، ولقطات `screen-translate-modes` و`region-translation` و`live-box` (بـAPPDATA مؤقت) | ✅ `SetWindowDisplayAffinity` يفشل على نافذة WPF شفافة (False/err 8)، وينجح على نافذة غير طبقية، و`BitBlt` يرى ما تحتها (الأزرق `#0078FF`) رغم ظهورها؛ أظهر اختبار Acrylic (`SetWindowCompositionAttribute`) مع `SetWindowRgn` على Windows 10 أن المحتوى شبه الشفاف يُسوَّى إلى لون فاتح معتم وأن المسار عُلِّق (المربع صار أبيض ويعلّق)، فأُزيل Acrylic و`SetWindowRgn` من `Native.cs` و`LiveTranslateBoxWindow.cs`؛ الصندوق الآن نافذة غير طبقية معتمة (`Background=Theme.Surface`) تُرسم فيها لقطة سطح المكتب الملتقطة تحته كخلفية داخلية (`ImageBrush`) تحت تظليل `Surface` شبه الشفاف (`0xD2`) فيبدو شبه شفاف بتركيب ألفا داخلي دون شفافية نافذة طبقية، وتُفرَّغ الخلفية أثناء السحب/التحجيم وتُحدَّث من الالتقاط التالي؛ لا إخفاء/إظهار دوري ولا رعشة ولا التقاط ذاتي (الإخفاء المتزامن `SW_HIDE`/`SW_SHOWNOACTIVATE` بديل فقط عند فشل WDA)؛ الحد الأدنى للصندوق 220×96 DIP مفروض في `PlaceWindow` داخل الشاشة الافتراضية فلا يختفي النص عند تحديد مستطيل صغير؛ حلقة الصندوق 700ms تقارن بصمة فقط، ويعاد OCR/الترجمة عند تغيّر فعلي أو بعد انتهاء السحب/التحجيم (`_lastGrid=null`)، وتُجمع أسطر OCR في فقرات عبر `GroupIntoParagraphs` (محاذاة RTL/LTR) قبل `TranslateBatchAsync`، ويُقارن النص المطبَّع قبل إعادة الترجمة؛ شاشة Translate تفتح في مرحلة `Choose` ببطاقة Full Screen / Live Box / Select Region دون OCR تلقائي، وخيار Select Region يسحب مستطيلاً (30×20 حداً أدنى) ويقصّ `CroppedBitmap` من لقطة ما قبل الفتح ويترجم المنطقة وحدها ثم يغلق ويعرض `RegionTranslateWindow` قرب التحديد باتجاه تلقائي RTL/LTR مع Copy/Close/Esc وسحب؛ غياب النص/فشل الحزمة يعرض رسالة ويعيد التحديد؛ إلغاء عمل Full Screen الجاري عند بدء التحديد واستئنافه عند إلغاء التحديد دون نتائج؛ اللقطة `screen-translate-modes` أظهرت الخيارات الثلاثة و`region-translation` أظهرت بطاقة النتيجة العربية RTL، و`live-box` بقيت سليمة؛ البناء 0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). التحقق الحي في T-49 |
| S-167 | فحص الإملاء دون إنترنت في العجلة السريعة: المحرك المستورد، القاموسان المضمّنان، مدير القواميس والتنزيل والاستيراد، وربط العجلة وSettings واللقطات | قراءة `windows/lib/WeCantSpell.Hunspell` و`windows/lib/Dictionaries` و`Adawat.Core/SpellCheck/*` و`Adawat.Core.csproj` و`Settings.cs` و`SpellCheckWindow.cs` و`SpellCheckDictionariesWindow.cs` و`Wheel/QuickWheelWindow.cs` و`SettingsWindow.cs` و`Snapshots.cs`، ثم اختبار نواة مستقل (مرجع مشروع للمحرك مع ملفات `SpellCheck\\*.cs`) واختبار WPF آلي لنافذة الفحص ومدير القواميس بملف تعريف مؤقت، و`dotnet build -c Release`، ولقطات `spellcheck` و`spellcheck-dictionaries` و`settings-tools` و`quick-wheel` و`quick-wheel-hover-spell` (بـ`ADAWAT_PROFILE_DIR` وAPPDATA مؤقتين) | ✅ المحرك النقي C# يبني ويحمّل `en` (65,202 جذراً) و`ar` (290,032 جذراً)؛ التوكنة تتجاهل الروابط والبريد والمسارات و`snake_case`/`version2`/`getValue` والشفرة داخل `` ` `` وتُبقي `don't` والعربية؛ `Helo wrld, teh adress` يعطي 4 كلمات مشبوهة واقتراحات Hello/the/address؛ `ReplaceAt`/`ReplaceAll` يحفظان التنسيق وحالة الأحرف ويتخطيان الشفرة والروابط؛ `Helo الكتااب hello` يفحص العربية بقاموس ar ويعطي `الكتاب`؛ قاموس المستخدم (إضافة/منع تكرار/قبول/اقتراح) وقائمة تجاهل غير حساسة للحالة؛ استيراد en-GB الحقيقي (50,001 جذر) وفحصه وحذفه ورفض حذف المضمّن؛ تنزيل حزمة `fa` فعلياً (2.58MB في ~3.4s) بتحقق SHA-256 والحجم والترخيص ثم `سلاام → سلام` ثم الحذف، ورفض معرف غير معروف؛ اختبار WPF: تفعيل العربية والإنجليزية افتراضياً بلا حفظ إعدادات عند الفتح، نص فارغ يعرض الإرشاد، فحص 4 أخطاء في 18 كلمة بـ4 بطاقات، استبدال Helo→Hello وحده مع حفظ التنسيق (3 متبقية)، Replace All يستبدل wrld→weld ويُعيد الفحص صامتاً ليُبقي خطأين ويترك `wrld` داخل الشفرة و`world` الصحيحة، Ignore يخفي الكلمة للجلسة دون تغيير النص، وجود Add to User Dictionary، Copy Result يضع النص المعدَّل في الحافظة، النص المختلط يستبدل الاقتراح العربي، تعطيل اللغتين يعرض رسالة تفعيل ويحفظ `SpellCheckLanguages`/`spellcheck` في الملف المؤقت فقط، Clear يعيد الضبط، `speling → spelling`؛ مدير القواميس يعرض 23 زر Download والمضمّنين وتراخيصهم وأزرار الاستيراد والتحديث؛ اللقطات أظهرت النافذتين وقسم Spell check وخيار الأداة والعجلة بـ13 بتلة وتأشير الأداة يظهر اسمها ✓؛ البناء 0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، وبقيت بصمة `%APPDATA%\\Adawat\\settings.json` الحي ووقت تعديله دون تغيير. التحقق الحي في T-50 |
| S-168 | النسخ الاحتياطي الشامل والاستعادة المتحقِّقة والنسخ التلقائي | قراءة `Adawat.Core/Backup/BackupService.cs` و`BackupRuntime.cs` و`Settings.cs` و`AutoBackup.cs` و`AppRestart.cs` و`Program.cs` و`SettingsWindow.cs` و`Snapshots.cs`، ثم اختبار نواة مستقل (مشروع مؤقت يربط ملفَّي Backup فقط) بجذور مؤقتة، و`dotnet build -c Release --no-restore`، ولقطة `settings-backup` بـ`ADAWAT_PROFILE_DIR` مؤقت | ✅ أُنشئ أرشيف ZIP واحد فيه `manifest.json` (format `adawat-backup` v1 مع الإصدار والتاريخ والفئات والأحجام وSHA-256 لكل ملف) و`data/appdata` (الإعدادات والملاحظات والحافظة بصورها والموسيقى والشبكة والاختصارات والمعاينة والعربة وملف عربي الاسم) و`data/spellcheck` (القواميس وكلمات المستخدم) و`data/translation-models` عند التضمين؛ استُبعدت السجلات و`WebView2` و`debug-drag` و`Backups` و`*.tmp` و`.downloads` و`*.part`؛ طابق `Describe` أحجام/أعداد الفئات (26 ملفاً كاملة و16 بلا نماذج)، ونجح `Inspect` ورفض الأرشيف غير الصالح (تلاعب بنفس الحجم → Checksum mismatch، مدخل غير مدرج، ملف ناقص، ملف ليس ZIP، بلا manifest، مسار traversal أو مطلق، إصدار أحدث، صيغة خاطئة، ملخص غير مطابق) دون تغيير البيانات أو كتابة نسخة أمان؛ بعد تغيير الملفات وإضافة/حذف ملفات استعاد الأرشيف الكامل البيانات بايت-ببايت وأزال الزائد وأبقى السجلات و`WebView2` و`debug-drag` و`Backups` و`.downloads`، وكُتبت نسخة أمان قبل الاستعادة تحمل الحالة السابقة؛ استعادة نسخة بلا نماذج أبقت النماذج الحالية، وفئة بصفر ملفات نظّفت فئتها وحدها؛ تحققت دوال الاستحقاق (يومي/أسبوعي/شهري مع تردد غير صالح يرجع أسبوعياً) وأسماء `Adawat-auto-YYYYMMDD-HHMMSS.zip` و`pre-restore-...zip` وتقليم الأقدم مع إبقاء الأحدث؛ اختبار البناء 0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، ولقطة `settings-backup` أظهرت صفحة Backup بعنوانها وملخص الفئات ومربع تضمين النماذج وزرَّي Create/Open Folder وقسم Restore وقسم Automatic backups، وبقيت `settings.json` الحية دون تغيير من أدوات الاختبار. اختبار إعدادات مستقل بملف تعريف مؤقت أكد تطبيع حقول Backup الافتراضية/غير الصالحة وحفظ القيم وتجاهل `Settings.Save()` أثناء الاستعادة. التحقق الحي في T-51 |
| S-169 | إصلاح قراءة رفع الشبكة وإضافة قائمة البرامج المتصلة وحجبها | قراءة `Adawat.Core/NetworkUsage.cs` و`NetworkPrograms.cs` و`FirewallManager.cs` و`Adawat.App/FirewallClient.cs` و`NetworkProgramsWindow.cs` و`Program.cs` و`Tray.cs` و`NetworkWindow.cs` و`TaskbarMonitorView.cs` و`SensorOverlay.cs` و`Snapshots.cs` ومقارنة بنية `MIB_IF_ROW2` مع `netioapi.h`، ثم اختبار نواة مؤقت يربط `Adawat.Core.dll` مع ملف تعريف `ADAWAT_PROFILE_DIR` مؤقت وحركة UDP/DNS فعلية على Wi-Fi، وتشغيل `--firewall-helper` من سطر الأوامر، و`dotnet build -c Release --no-restore`، ولقطة `network-programs` | ✅ كان `MibIfRow2` يضع `OutOctets` بعد `InOctets` فيقرأ `InUcastPkts` (147195 حزمة) بدل بايتات الإرسال (≈27.2MB) وحجمه 1360؛ بعد إعادة الترتيب الصحيح (1352 بايت) تطابق `OutOctets=28661734` مع `NetworkInterface` tx؛ إرسال 200 حزمة UDP بحجم 1000 بايت أعطى `native tx=208490` و`usage up=208490` و`live up≈139982 B/s`؛ اختبار أصغر: `rx=1806`/`down=1806` و`tx=1553`/`up=1498`؛ الاتجاه بلا انعكاس: `LiveRate` يعيد `(Down, Up)`، وشريط المهام يضع الرفع في `_netUp` والتنزيل في `_netDown`، وتسميات النافذة العائمة صحيحة. فاحص البرامج أعاد 28–30 برنامجاً و193–199 اتصالاً بلا loopback مع PID ومسارات وتجميع حسب المسار؛ قراءة جدار الحماية أعادت 659 قاعدة و0 قاعدة Adawat دون صلاحيات مدير؛ تسمية القاعدة حتمية (SHA-256 للمسار) وطولها 40؛ محاولة الحجب بلا صلاحية أعادت رسالة صلاحيات المدير دون تعديل بعد إصلاح `InterfaceTypes="All"` (كان `"Any"` يُرفض)؛ `--firewall-helper` أعاد `Success=true` لطلب list والوسائط الناقصة أعادت 2؛ لقطة `network-programs` أظهرت 28 برنامجاً و193 اتصالاً و0 محجوب والصفوف والتصفية وأزرار Block Internet؛ البناء 0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). لم يُنفَّذ إضافة/إزالة قاعدة فعلية عبر UAC ولا مُسَّت `settings.json` الحية أو `network.json` الحية أو نسخ Adawat الحية. التحقق الحي في T-52 |
| S-170 | المساعد المرتفع الدائم، مفتاح الحجب العام، حجب كل الاتصالات، تصحيح اتجاه COM، وأيقونات البرامج | قراءة `Adawat.Core/Firewall/FirewallManager.cs` و`TcpConnectionCloser.cs` و`Adawat.App/FirewallClient.cs` و`Program.cs` و`NetworkProgramsWindow.cs` و`ProgramIcon.cs` و`ShellThumbnail.cs` و`UI.cs` ومقارنة `NET_FW_RULE_DIRECTION`/`NET_FW_IP_PROTOCOL_ANY`/`NET_FW_PROFILE2_ALL`/`NET_FW_ACTION_BLOCK` بـ`icftypes.h`، وتعداد COM الحي، وتشغيل `--firewall-helper-server` مع عميل أنبوب يفحص SDDL والتصنيف والبروتوكول (list/block-all/resume/block/إجراء غير معروف/JSON تالف/shutdown)، وتشغيل `--firewall-helper` القديم، و`dotnet build -c Release --no-restore`، ولقطة `network-programs` بملف تعريف مؤقت | ✅ البناء 0 أخطاء (4 تحذيرات: `NU1900` و`Hud.Style` فقط)؛ تعداد 659 قاعدة COM أظهر `Direction=1` لقواعد `-In` مؤكداً IN=1/OUT=2؛ SDDL الأنبوب `O:<SID>D:(A;;0x1f019f;;;<SID>)S:(ML;;NW;;;ME)` واتصال Medium نجح؛ `list` سطر واحد 179 حرفاً `Success=true` و`Rules=[]`؛ `block-all`/`resume`/`block` أعادت `Success=false` و`NeedsElevation=true` ورسالة صلاحيات المدير؛ JSON تالف أعاد «The firewall request could not be read.»؛ `shutdown` خرج 0؛ `--firewall-helper` القديم `Success=true` لـlist والرمز 1 لـblock-all؛ لقطة `network-programs-final.png` (196,608 بايت) أظهرت 28 برنامجاً و193 اتصالاً و0 محجوب مع أيقونات التنفيذيات وشريط Grant access ومفتاح Blocking وزر Block all connections. لم تُجرَ إضافة/إزالة قواعد فعلية عبر UAC بشرية (T-53) ولم تُمس البيانات/النسخ الحية. التحقق الحي في T-53 |
| S-171 | تثبيت حجم نافذة Network Programs، إزالة البحث، وإصلاح التشغيل كمسؤول | قراءة `Adawat.App/NetworkProgramsWindow.cs` و`Program.cs` و`FirewallClient.cs` و`AppRestart.cs` و`Tray.cs`، و`dotnet build -c Release --no-restore`، ولقطة `network-programs` بملف تعريف مؤقت، واختبار خادم الأنبوب مع فحص سطر السجل | ✅ `SizeToContent=Manual` وارتفاع/حدود من `SystemParameters.WorkArea` و`Grid` بصف نجمي و`ScrollViewer` داخلي، ومربع البحث وكود `filter`/`Matches` محذوفان؛ اللقطة الجديدة أظهرت النافذة بلا مربع بحث مع القائمة قابلة للتمرير؛ حدث `Local\Adawat.ElevationRequest` يطلب من النسخة الجارية الخروج ثم تنتظر النسخة المرتفعة تحرير `Local\Adawat.SingleInstance` حتى 20 ثانية وتعرض رسالة عند الفشل، وخيار **Restart as administrator** ظاهر في Tray لغير المرتفع؛ البناء 0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)؛ خادم الأنبوب سجّل `server starting (elevated=False)` و`UI connected` و`server stopped` وأعاد `list` بنجاح و`exit=0` بعد `shutdown`. لم يُختبر تسليم النسخة المرتفعة فعلياً (يتطلب UAC بشرية). التحقق الحي في T-54 |

---

## 2. التحققات الساكنة المنفذة

| # | التحقق | الطريقة | النتيجة |
|---|---|---|---|
| S-01 | جرد ملفات المشروع | قائمة `*.cs` باستثناء `bin/obj` | 3 مشاريع، ~60 ملف C# |
| S-02 | وجود ترجمة | بحث `Translate`/`Translation` | لا نتائج → A-01/A-03 غير منفذين |
| S-03 | وجود مراقبة شبكة | بحث `NetworkInterface`/`NetworkInformation`/عدادات | لا نتائج → B-01/B-02 غير منفذين |
| S-04 | وجود ثيمات | بحث `Dark`/`ThemeMode` | ✅ نُفِّذ Light/Dark لثيمي Paper & Ink وGraphite Pro (المرحلة 3) |
| S-05 | استخدام WebView2/Markdig (حالة المرحلة 0) | بحث `WebView2`/`Markdig` | آنذاك: WebView2 في CLI فقط، Markdig غير مستخدم — انظر S-45 |
| S-06 | أحداث الإغلاق | بحث `Deactivated`/`Close` | 6 معالجات `Deactivated`: 5 تستدعي `Close` وواحدة تستدعي `Hide` |
| S-07 | سلوك نقر الحافظة | قراءة `CreateEntryCard` | `card.MouseLeftButtonUp → onCopy` مؤكد |
| S-08 | مربع عنوان المفكرة | قراءة `OpenEditor` + `UI.FieldRow` | ✅ أُصلح: الحقل يمتد بعرض الصفحة؛ قائمة السياق ما زالت مطلوبة (C-02) |
| S-09 | بنية الإعدادات | قراءة `SettingsWindow` | ✅ أُصلح: تقسيم أفقي بستة تبويبات + `ScrollViewer` 360–468 |
| S-10 | فتح مستند من العجلة | قراءة `Catalog.Tools` | لا عملية فتح مستند |
| S-11 | إمكانات Markdown (حالة المرحلة 0) | قراءة `MarkdownViewer` | آنذاك: عناوين/قوائم/اقتباسات/كود فقط — انظر S-46 |
| S-12 | دورة حياة العجلة | قراءة `WheelWindow.Show` | `Show` مكرر و`Draw` بعد العرض |
| S-13 | حالة Git | `git status`/`git log` | HEAD `6e9749d`، نقل Docs غير ملتزم |
| S-14 | الاعتماديات | قراءة ملفات `.csproj` | آنذاك: Markdig/WebView2 غير مستخدمين، لا اختبارات |

---

## 3. نتائج المراجعة الساكنة

| الشدة | العدد | البنود |
|---|---|---|
| حرجة | 1 | D-01 (خطأ إغلاق مؤكد من البنية) |
| عالية | 4 | A-04، C-01، C-02، H-01 |
| متوسطة | 3 | D-02، E-01، H-02 |
| غير قابلة للتأكيد ساكنًا | 0 | C-03 مؤجل بقرار المستخدم |
| ميزات غائبة | 20 | A-01/A-03، B، F-04/F-05/F-07/F-08/F-10/F-11/F-12، G، I، … |

> التفاصيل الكاملة في `PROJECT_AUDIT.md`.
> **ملاحظة:** هذا الجدول يصف نتائج التدقيق قبل إصلاحات المرحلة 1؛ D-01 وA-04 أُصلحا ساكنًا وبانتظار T-01/T-02.

---

## 4. بيانات تاريخية (ليست دليلاً على الحالة الحالية)

قبل بدء العمل بالوثيقة، سُجّل نجاح بناء سابق:

- الأمر: `dotnet build windows/Adawat.slnx -c Release --no-restore`
- النتيجة التاريخية: 0 أخطاء.
- التحذيرات: `NU1900` (تعذر الوصول إلى NuGet دون شبكة) و`CS0108` سابق في `Hud.Style`.

**هذا لا يُستخدم كتحقق للمرحلة صفر، ولا يثبت أن الكود الحالي يُبنى.** البناء مسؤولية المستخدم بعد كل مرحلة.

---

## 5. اختبارات مطلوبة من المستخدم (Baseline)

> نفّذ هذه الاختبارات على النسخة الحالية قبل بدء المرحلة 1 لتأكيد الأعراض. سجّل لكل اختبار: نجاح/فشل، لقطة شاشة، نسخة Windows، ومقياس DPI.

### T-01 — خطأ Window Is Closing (D-01)

**الخطوات:**

1. افتح الحافظة من العجلة السريعة أو شريط النظام.
2. أغلقها بالنقر خارجها.
3. أعد فتحها وأغلقها بزر X.
4. كرر بسرعة 5 مرات.
5. كرر نفس الشيء مع المفكرة وQuick Launcher ونتيجة QR ومعاينة لقطة الشاشة.

**النتيجة المتوقعة:** لا تظهر رسالة خطأ، وتُغلق النافذة مرة واحدة، وتُعاد فتحها طبيعياً.

**الفشل:** ظهور `Cannot set Visibility to Visible or call Show, ShowDialog, Close, or WindowInteropHelper.EnsureHandle while a Window is closing.` أو نافذة عالقة أو تكرار نوافذ.

---

### T-02 — وميض العجلة (A-04)

**الخطوات:**

1. اسحب ملفاً واحداً.
2. أثناء السحب اضغط مفتاح التحويل، ثم أغلق العجلة، وكرر 10 مرات.
3. جرّب العجلة السريعة (`Ctrl+Space`) 10 مرات.
4. راقب أول إطار يظهر.

**النتيجة المتوقعة:** تظهر العجلة كاملة مع أنيميشن ناعم، بلا إطار فارغ أو وميض.

**الفشل:** ومضة بيضاء/شفافة، ظهور المحتوى بعد النافذة، وميض عند إعادة الفتح، ظهور في موضع خاطئ.

---

### T-03 — سلوك الحافظة الحالي (C-01)

**الخطوات:**

1. انسخ نصاً، افتح الحافظة.
2. انقر على البطاقة النصية مرة واحدة.
3. انسخ صورة، افتح الحافظة، انقر على بطاقة الصورة.

**النتيجة المتوقعة حالياً (إثبات العيب):** النقر ينسخ العنصر مباشرة، ولا يفتح معاينة.

**الفشل (بالمعنى المطلوب):** إذا فتح النقر معاينة بالفعل، فالعيب غير موجود ويجب تحديث التدقيق.

---

### T-04 — مربع عنوان المفكرة (C-02)

**الخطوات:**

1. افتح المفكرة.
2. اضغط «New Note».
3. اكتب عنواناً طويلاً.
4. لاحظ عرض حقل العنوان مقارنةً بحقل المحتوى.
5. لاحظ وجود أزرار Copy/Preview/Export/Delete داخل البطاقة.

**النتيجة المتوقعة حالياً (إثبات العيب):** حقل العنوان ضيق، والخيارات داخل البطاقة.

**الفشل (بالمعنى المطلوب):** إذا كان الحقل ممتداً والخيارات في قائمة سياق، فالعيب غير موجود.

---

### T-05 — طول الإعدادات (H-01)

**الخطوات:**

1. افتح Settings على شاشة 1920×1080 أو أقل.
2. مرّر للأسفل وحاول الوصول إلى آخر إعداد.
3. جرّب على شاشة 1366×768 إن توفرت.

**النتيجة المتوقعة حالياً (إثبات العيب):** الجزء السفلي خارج الشاشة ولا يوجد تمرير.

**الفشل (بالمعنى المطلوب):** كل الإعدادات ظاهرة أو قابلة للتمرير.

---

### T-06 — التحميل الكامل (E-01)

**الخطوات:**

1. أنشئ أكثر من 30 عنصراً في الحافظة (انسخ نصوصاً مختلفة).
2. أنشئ أكثر من 20 ملاحظة.
3. افتح النافذتين وسجّل زمن الفتح وعدد العناصر الظاهرة.

**النتيجة المتوقعة حالياً (إثبات العيب):** كل العناصر تُبنى دفعة واحدة، بلا Load More.

**الفشل (بالمعنى المطلوب):** وجود تحميل تدريجي بالفعل.

---

### T-07 — إرسال Bluetooth (C-03) — **مؤجل**

> **قرار المستخدم (2026-11-16):** أُخرج C-03 من الخطة الحالية بالكامل. لا يُطلب هذا الاختبار الآن، ولا يُعدَّل كود الإرسال.

**المتطلبات:** جهاز Bluetooth متاح ومقترن، وملف صغير للاختبار.

**الخطوات:**

1. افتح Float وأضف ملفاً.
2. اختر «Send to Bluetooth device» من قائمة السياق.
3. لاحظ: هل يظهر معالج اختيار جهاز؟ هل يبدأ الإرسال؟ هل تظهر رسالة نجاح؟
4. تحقق من وصول الملف على الجهاز.
5. كرر مع «Send All».

**النتيجة المتوقعة:** يظهر اختيار الجهاز، يبدأ النقل، ويصل الملف، وتظهر رسالة نجاح مطابقة.

**الفشل:** لا شيء يحدث، أو رسالة نجاح بلا نقل، أو خطأ، أو توقف بعد اختيار الجهاز.

**مطلوب إضافي:** اسم اختصار SendTo الفعلي ولغة Windows.

---

### T-08 — OCR واتجاه النص (عدم الانحدار)

**الخطوات:**

1. افتح «Extract Text» من العجلة السريعة.
2. حدد منطقة تحتوي نصاً عربياً وأخرى إنجليزياً.
3. انقر على المناطق واختبر النسخ.

**النتيجة المتوقعة:** استخراج النص، ترتيب عربي صحيح، نسخ سليم.

**الفشل:** نص معكوس، مناطق خاطئة، تعطل.

---

### T-09 — توفر WebView2 (متطلب مسبق للمرحلة 4)

**الخطوات:**

1. شغّل `adawat-cli doctor` أو افحص وجود WebView2 Runtime في النظام.
2. سجّل الإصدار.

**النتيجة المتوقعة:** WebView2 موجود.

**الفشل:** غير موجود → يجب قرار بشأن تثبيت Evergreen Runtime أو تضمينه.

---

### T-10 — الثيمان وLight/Dark (المرحلة 3)

**الخطوات:**

1. افتح Settings وتأكد أن الافتراضي **Paper & Ink + Light**.
2. بدّل Theme إلى **Graphite Pro** ثم Mode إلى **Dark** ثم **Light** دون إغلاق التطبيق.
3. افتح العجلة والسرعة والحافظة والمفكرة وFloat وQR ومعاينة اللقطة وSettings.
4. أعد التبديل إلى **Paper & Ink** وتأكد أن الشكل مطابق للعرض الأصلي.
5. أغلق التطبيق وأعد فتحه للتأكد من حفظ الاختيار.

**النتيجة المتوقعة:** كل الأسطح تتلون فوراً دون إعادة تشغيل، النصوص مقروءة، Paper & Ink بزواياه الضيقة، Graphite Pro بزواياه الأكبر، والاختيار يبقى بعد إعادة التشغيل.

**الفشل:** بقاء ألوان بيضاء/سوداء ثابتة، نص غير مقروء، عدم حفظ الاختيار، تغيّر شكل Paper & Ink، أو الحاجة لإعادة التشغيل ليظهر الثيم.

---

### T-11 — إصلاحات ما بعد البناء (المرحلة 3)

**الخطوات:**

1. افتح Settings وبدّل Theme/Mode وراقب التغيّر **دون إعادة تشغيل**: الألوان، حدود الحقول، خلفية القوائم، شريط العنوان.
2. افتح قائمة سياق (سطح Float أو شريط النظام) وتحقق من عدم وجود خطوط بيضاء، ومن أن الفاصل بلون الثيم.
3. مرّر داخل Settings والحافظة والمفكرة وPDF وتأكد أن السكرول بار نحيف وموحّد ويتلوّن عند hover/drag، وأنه يعمل أفقياً في شريط الصور/الفيديو.
4. افتح Quick Launcher ← Add Shortcut: اكتب اسماً وهدفاً طويلاً؛ يجب أن يبقى العرض ثابتاً، والنص متوسط رأسياً، والأزرار أسفل الحقل.
5. افتح Settings على 1366×768: يجب أن تظهر كاملة مع تبويبات يسار وتمرير يمين.
6. افتح العجلة السريعة والعجلة المدمجة: يجب ألا تلامس الكلمات حواف البتلات، مع حشوة وتقليص للكلمات الطويلة.

**النتيجة المتوقعة:** كل ما سبق يعمل فوراً بعد البناء، مع بقاء Paper & Ink مطابقاً للعرض.

**الفشل:** استمرار الحاجة لإعادة التشغيل، ظهور خط أبيض، سكرول بار قديم، نص ملتصق بالأسفل، تمدد الحقل أثناء الكتابة، خروج الإعدادات عن الشاشة، أو ملامسة كلمات العجلة للحواف.

---

### T-12 — قوائم داكنة، تحديد شفاف، وزوايا حيّة (المرحلة 3)

**الخطوات:**

1. بدّل إلى **Graphite Pro + Dark** ثم انقر بالزر الأيمن على أيقونة الشريط (وباليسر أيضاً)، وتأكد من ظهور نص كل العناصر والأيقونات بلون فاتح.
2. بدّل الثيم إلى **Paper & Ink + Light** ثم عد إلى الداكن دون إعادة تشغيل، وافتح القائمة مرة أخرى.
3. افتح قائمة سياق داخل Float (سطح فارغ وبطاقة ملف) وقائمة صفحة PDF في الوضع الداكن.
4. ابدأ لقطة شاشة واسحب تحديداً: يجب أن تظهر الشاشة الحقيقية داخل التحديد بلا صبغة، مع إطار أكسنت رفيع.
5. بدّل Theme/Mode مع فتح الحافظة والمفكرة وSettings وFloat ومعاينة اللقطة وQR: يجب أن تتغير أنصاف أقطار الحواف والأزرار والقوائم فوراً، لا بعد إعادة الفتح.
6. راقب إطار النافذة الخارجي: Paper زوايا صغيرة (~4px) وGraphite أكبر (~8px).

**النتيجة المتوقعة:** نص القوائم مقروء في الوضعين، التحديد شفاف، وكل الزوايا تتبع الثيم حيّاً.

**الفشل:** اختفاء نص أي عنصر قائمة، بقاء صبغة داخل التحديد، أو بقاء زوايا الثيم السابق في نافذة/زر مفتوح.

---

### T-13 — عارض النصوص المنسّق وسحب الملفات (المرحلة 4)

**الغرض:** التحقق من أن Markdown وLaTeX يظهران منسّقين، وأن الملفات المدعومة تُفتح وتُسحب، بلا محرك ويب.

**الخطوات:**

1. انسخ نصاً Markdown غنياً (عنوان `#`، `**غامق**`، جدول، قائمة مهام، اقتباس، كتلة كود) والصقه في المفكرة ثم افتح المعاينة: يجب أن يظهر منسّقاً لا رموزاً خام.
2. جرّب نصاً عادياً بلا Markdown (عدة أسطر): يجب أن يبقى كما هو مع احترام الأسطر.
3. اكتب معادلة `$E = mc^2$` وأخرى `$$\frac{a}{b} + \sqrt{x}$$`: يجب أن تظهر الأس والكسر والجذر بأشكال مقروءة.
4. جرّب `\alpha` و`\sum` و`\int_0^1` وأمراً غير معروف مثل `\foobar`: الأولان يظهران رمزين، والمجهول يبقى باسمه.
5. افتح المعاينة من الحافظة (بطاقة نص Markdown) ثم من المفكرة، وتأكد أن الزر «Open...» يعمل.
6. اسحب ملف `.md` وملف `.docx` وملف `.txt` على نافذة المعاينة: يجب أن يُفتح كل منها في مكانه، مع مسار الملف في الأعلى.
7. اسحب ملفاً غير مدعوم (مثل `.exe`): يجب أن يُرفض بلا فتح.
8. اسحب صورتين أو أكثر: تُفتح نافذة لكل ملف.
9. بدّل الثيم والوضع أثناء العرض: يجب أن تتغير الألوان والزوايا فوراً.
10. جرّب التكبير/التصغير وRTL/LTR ثم النسخ والتصدير، وتأكد أن الأصل لم يتغيّر.

**النتيجة المتوقعة:** نصوص منسّقة مقروءة، معادلات مبسّطة واضحة، ملفات مدعومة تُفتح بالسحب، وغير المدعوم يُرفض، والثيم يتبع حيّاً.

**الفشل:** ظهور رموز Markdown/LaTeX خام، انهيار على ملف تالف، فتح ملف خارج مجلد المستند عبر صورة، أو تجمّد الواجهة أثناء تحميل ملف كبير.

---

### T-14 — تجميد الشاشة أثناء اللقطة (الدفعة A)

**الغرض:** التأكد أن أداة القص تعرض صورة اللحظة التي ضُغط فيها الاختصار، لا شاشة حيّة.

**الخطوات:**

1. افتح فيديو أو حركة واضحة على الشاشة، ثم ابدأ لقطة الشاشة.
2. انتظر 3–5 ثوانٍ قبل السحب، وراقب المنطقة خارج التحديد وداخله.
3. اسحب تحديداً فوق الحركة، ثم ألغِ (Esc) وأعد المحاولة.
4. أكّد اللقطة وتأكد أن الصورة المحفوظة هي اللحظة نفسها التي ظهرت داخل التحديد.

**النتيجة المتوقعة:** الصورة مجمّدة بالكامل خلف القناع وحدود التحديد طوال الوقت.

**الفشل:** تحديث الصورة أو الفيديو تحت المؤشر أثناء التحديد، أو اختلاف الصورة المحفوظة عن المعروضة.

---

### T-15 — استعادة النوافذ المصغّرة (الدفعة B)

**الغرض:** إصلاح سلوك التصغير إلى شريط المهام ثم الاستعادة.

**الخطوات:**

1. افتح الحافظة من العجلة، صغّرها إلى شريط المهام، ثم استعدها بالنقر على زرها.
2. كرر مع المفكرة (المحرر)، معاينة نص، الإعدادات، وعارض المستندات.
3. صغّر نافذة ثم اضغط اختصار فتحها نفسه (مثل Ctrl+Space ثم Clipboard) بدل النقر على شريط المهام.
4. أغلق النافذة بالنقر خارجها، ثم أعد فتحها.

**النتيجة المتوقعة:** تعود النافذة بحجمها الطبيعي وتركيزها، بلا نسخة ثانية، وبلا إغلاق تلقائي مفاجئ.

**الفشل:** بقاء النافذة مصغّرة/مخفية، فتح نسخة مكررة، أو خطأ إغلاق.

---

### T-16 — العارض بتبويبات من العجلتين (الدفعة C)

**الغرض:** التحقق من الفصل بين المعاينة البسيطة والعارض متعدد التبويبات.

**الخطوات:**

1. افتح معاينة نص من الحافظة أو المفكرة: يجب ألا يظهر زر Open أو استقبال ملفات مسحوبة.
2. اسحب ملفات `.md` و`.pdf` و`.tex` إلى عجلة Alt واختر Open.
3. تأكد من ظهور تبويب لكل ملف، وتبديل التبويبات، وإغلاق أحدها.
4. استخدم Open لإضافة ملف، واسحب ملفاً آخر، وجرّب إسقاط الملف نفسه مرتين (لا تبويب مكرر).
5. مرّر وكبّر في تبويبين، أغلق النافذة، ثم أعد فتحها من Ctrl+Space.
6. جرّب `Ctrl+W` و`Ctrl+Tab` و`Ctrl+O`، ثم أغلق كل التبويبات.

**النتيجة المتوقعة:** تبويبات مستقلة، الترتيب والنشط والتمرير والتكبير تعود كما كانت، والملفات المفقودة تُتجاهل، وعند إغلاق الكل تظهر شاشة «No documents open» مع Open.

**الفشل:** فتح المعاينة البسيطة لملفات جديدة، فقدان التبويبات بعد الإغلاق، تكرار التبويب، أو خطأ عند إغلاق تبويب نشط.

---

### T-17 — PDF وحد الذاكرة 256MB (الدفعة D)

**الغرض:** التحقق من عرض الصفحات عند الطلب ومن سياسة الذاكرة.

**الخطوات:**

1. افتح PDF كبيراً (30+ صفحة) من العارض.
2. مرّر بسرعة إلى منتصف الملف: تظهر أماكن الصفحات ثم تُرسم تدريجياً.
3. اقفز إلى صفحة بعيدة، أغلق العارض، ثم أعد فتحه: يجب العودة إلى الموضع نفسه بسرعة.
4. كبّر إلى 200% و200% مرة أخرى ومرّر عبر عشرات الصفحات، وراقب استهلاك الذاكرة في Task Manager.
5. افتح ثلاثة PDFات في ثلاثة تبويبات وبدّل بينها.
6. جرّب Copy وExport على تبويب PDF.

**النتيجة المتوقعة:** لا تراكم ذاكرة غير محدود (سقف الصفحات 256MB)، التبويبات غير النشطة تُفرَّغ، والنسخ/التصدير معطّلان.

**الفشل:** استهلاك يتجاوز الحد باستمرار، صفحات تبقى فارغة بعد التكبير، أو تجمّد أثناء التمرير السريع.

---

### T-18 — قارئ LaTeX الموسّع (الدفعة E)

**الغرض:** التحقق من أن ملف `.tex` حقيقياً يُقرأ كنص منسّق لا كأوامر خام.

**الخطوات:**

1. افتح ملف `.tex` يحوي preamble و`\title/\author/\date` وأقساماً وقوائم وجدولاً وصورة وحاشية ومرجعاً ونظرية ومعادلات.
2. تأكد من إخفاء التعليقات وpreamble، وظهور العنوان والمؤلف والتاريخ أعلى الصفحة.
3. تحقق من الجدول و`\multicolumn`، ومن صورة بمسار نسبي داخل مجلد الملف.
4. جرّب `\verb|$x$|` وكتلة `verbatim` فيها `%` و`$`: يجب أن تبقى حرفية.
5. جرّب `\\[2mm]` داخل جدول أو نص: فاصل سطر لا رياضيات عرض.
6. جرّب أمراً مجهولاً مثل `\foobar{نص}`: يجب أن يظهر «نص» بدل اختفاء الفقرة.
7. بدّل الثيم والوضع أثناء العرض.

**النتيجة المتوقعة:** مستند مقروء قريب من بنية LaTeX، والرياضيات عبر `MathText`، والأمر المجهول يحتفظ بوسيطه.

**الفشل:** ظهور `\begin{...}` أو `\section{...}` كنص خام، اختفاء فقرات كاملة، أو انهيار على ملف تالف.

---

### T-19 — تحسينات PDF: الصفحات والملاءمة والتنقل (بعد الدفعة E)

**الغرض:** التحقق من شريط الصفحة والملاءمة والتنقل وفتح الملف خارجياً.

**الخطوات:**

1. افتح PDF متعدد الصفحات وتأكد من ظهور «Page [1] / N» في التذييل.
2. مرّر حتى الصفحة 4: يجب أن يتحدث رقم الصفحة تلقائياً.
3. اضغط `Ctrl+G`، اكتب `7` واضغط Enter: يجب الانتقال إلى الصفحة السابعة.
4. جرّب `PageUp/PageDown/Home/End` دون النقر داخل الصفحة.
5. اضغط **Fit**: تمتلئ الصفحة عرضاً. ثم **Page**: تظهر الصفحة كاملة داخل النافذة.
6. كبّر إلى 250% ثم إلى 40%: تُعاد الصفحات واضحة ولا تبقى فارغة.
7. اضغط **Open in app**: يُفتح الملف في القارئ الافتراضي.
8. افتح PDF محمياً بكلمة مرور: تظهر رسالة واضحة مع زر Open in app.
9. أغلق العارض وأعد فتحه: يُستعاد التبويب وموضعه وتكبيره.

**النتيجة المتوقعة:** تنقل سلس، ورقم صفحة صحيح، وملاءمة تعمل، ولا صفحات بيضاء.

**الفشل:** رقم صفحة لا يتحدث، انتقال خاطئ، صفحة بيضاء بعد التكبير، أو تعطل عند ملف محمي.

---

### T-20 — سلاسة تمرير PDF، زر Open واحد، طبقة النص والبحث (2026-11-26)

**الغرض:** التحقق من الطلب الجديد: تمرير PDF أسرع، عدم تكرار أزرار فتح الملف، وتحديد/نسخ/بحث نص PDF.

**الخطوات:**

1. افتح PDF نصي متعدد الصفحات ومرّر بعجلة الفأرة وبشريط التمرير: يجب أن يكون التمرير أكثر سلاسة، وقد تظهر الصفحات البعيدة فارغة لحظياً ثم تُرسم.
2. في العارض الفارغ: تأكد من وجود زر فتح واحد فقط في المنتصف. افتح تبويباً واحداً: يجب أن يظهر زر `+` في شريط التبويبات دون زر Open مكرر في التذييل.
3. على تبويب PDF نصي، اسحب فوق نص لتحديده ثم اضغط `Ctrl+C` أو استخدم قائمة السياق Copy: يجب نسخ النص المحدد.
4. اضغط `Ctrl+F`، اكتب كلمة موجودة، اضغط Enter ثم `F3`/Shift+Enter: يجب تمييز النتائج والانتقال بينها مع حالة مثل `Page N · i/count`.
5. ابحث عن كلمة غير موجودة: يجب إظهار `No matches`. جرّب PDF ممسوحاً ضوئياً بلا نص: يجب ألا ينهار العارض، وقد لا توجد نتائج/تحديد.
6. بدّل إلى تبويب غير PDF: شريط البحث يبقى متاحاً ويجب أن يبحث داخل محتوى FlowDocument.

**النتيجة المتوقعة:** تمرير أسرع، زر فتح واحد حسب السياق، وتحديد/نسخ/بحث يعملان لملفات PDF النصية.

**الفشل:** تكرار زر الفتح، تجمد واضح أثناء التمرير، تعطل عند البحث، أو فشل نسخ النص المحدد من PDF نصي.

### T-21 — الحافظة/المفكرة: تفاعل موحّد ومعاينة مؤقتة وبحث غير PDF (2026-11-26)

**الغرض:** التحقق من توحيد سلوك الحافظة/المفكرة، وإزالة الإجراءات المكررة، والمعاينة المؤقتة، والبحث في تبويبات FlowDocument.

**الخطوات:**

1. في الحافظة، انقر نقرة مفردة على عنصر نص: يجب أن يُحدد بصرياً فقط ولا يفتح التعديل.
2. انقر نقرتين مزدوجتين على عنصر نص: يجب أن تفتح نافذة التعديل/التفاصيل.
3. انقر بالزر الأيمن على عنصر نص: يجب أن تظهر قائمة سياق تحتوي نسخ، تثبيت/إلغاء تثبيت، فتح في العارض، تعديل التفاصيل، حذف.
4. اختر «فتح في العارض» من الحافظة أو المفكرة: يجب أن تفتح معاينة مؤقتة (`Preview`) ولا يُضاف تبويب دائم إلى `DocumentViewer`.
5. في المفكرة، تحقق نفس السلوك: نقرة مفردة تحديد بصري، نقرة مزدوجة تعديل، قائمة يمنى فيها نسخ/تثبيت/فتح في العارض/تعديل/تصدير/حذف.
6. افتح ملف Markdown/TXT/DOCX في `DocumentViewer` واضغط `Ctrl+F`: يجب أن يعمل البحث ويحدد المطابقة التالية/السابقة.
7. مرّر بعجلة الماوس في تبويب FlowDocument طويل: يجب أن يكون التمرير أكثر سلاسة من السابق.

**النتيجة المتوقعة:** سلوك موحّد، لا أزرار معاينة مكررة، معاينة مؤقتة من القائمة اليمنى، بحث FlowDocument، وتمرير غير PDF أكثر سلاسة.

**الفشل:** نقرة مفردة تفتح التعديل، القائمة اليمنى ناقصة، «فتح في العارض» ينشئ تبويباً دائماً، أو البحث/التمرير في FlowDocument لا يعملان كما المتوقع.

### T-22 — تكافؤ المعاينة المبسطة وإزالة أزرار البطاقات (2026-11-26)

**الغرض:** التحقق من أن معاينة الحافظة/المفكرة تملك بحثاً وتمريراً كالعارض، وأن البطاقات خالية من أزرار الوظائف مع إضاءة عند النقر الأيمن.

**الخطوات:**

1. من الحافظة أو المفكرة اختر «فتح في العارض»: يجب أن تفتح نافذة Preview مؤقتة.
2. اضغط `Ctrl+F` أو زر Find، ابحث عن كلمة موجودة، ثم Enter/Shift+Enter/F3/Shift+F3: يجب تمييز المطابقة والانتقال بينها، وEscape يغلق الشريط.
3. مرّر بعجلة الماوس داخل المعاينة: يجب أن يكون التمرير أكثر سلاسة، مع بقاء التكبير وRTL والنسخ.
4. تحقق من بطاقات الحافظة والمفكرة: لا أزرار نسخ/تثبيت/حذف/معاينة/حفظ ظاهرة عليها.
5. انقر بالزر الأيمن على بطاقة: يجب أن تُضاء البطاقة نفسها (خلفية/حد) وتظهر قائمة السياق التابعة لها.
6. جرّب نقرة مفردة (تحديد بصري فقط) ونقرة مزدوجة (تعديل/تفاصيل) بعد إزالة الأزرار.

**النتيجة المتوقعة:** معاينة بخصائص قريبة من العارض، بطاقات نظيفة، وإضاءة واضحة للبطاقة صاحبة قائمة السياق.

**الفشل:** غياب البحث أو التمرير في المعاينة، بقاء أزرار على البطاقات، أو عدم إضاءة البطاقة عند النقر الأيمن.

### T-23 — دعم LaTeX/HTML في المعاينة المبسطة (2026-11-26)

**الغرض:** التحقق من أن النص المعروض في معاينة الحافظة/المفكرة يُكشف كـLaTeX أو HTML ويُرسم بنفس جودة عارض الملفات.

**الخطوات:**

1. انسخ نص LaTeX كاملاً يبدأ بـ`\documentclass` ويحوي `\begin{document}` و`\section`، ثم افتحه من «فتح في العارض» في الحافظة: يجب أن يظهر كعنوان/فقرات لا كنص خام.
2. جرّب مقطع LaTeX مثل `\section{Intro}\n\bf{...}` أو `\begin{itemize}\item ...\end{itemize}`: يجب أن يُرسم كـLaTeX.
3. جرّب Markdown يحوي رياضيات مثل `# عنوان` مع `$\frac{1}{2}$`: يجب أن يبقى Markdown ويُرسم كما قبل، لا أن يتحول إلى LaTeX.
4. جرّب HTML مثل `<!doctype html><html><body><h1>...</h1><p>...</p></body></html>`: يجب أن يظهر كعنوان/فقرات.
5. جرّب نصاً عادياً فيه مسار Windows مثل `C:\Users\Name`: يجب أن يبقى نصاً عادياً.

**النتيجة المتوقعة:** كشف صحيح لـLaTeX/HTML في المعاينة، مع عدم إفساد Markdown أو النص العادي.

**الفشل:** ظهور LaTeX خاماً، تحول Markdown إلى LaTeX، أو تفسير مسار Windows كأوامر LaTeX.

### T-24 — عدم تصغير القائمة وإزالة تضليل البطاقة السابقة (2026-11-26)

**الغرض:** التحقق من أن إغلاق نافذة تابعة لا يصغّر قائمة المفكرة/الحافظة، وأن تحديد بطاقة جديدة يزيل تضليل البطاقة السابقة فوراً.

**الخطوات:**

1. افتح المفكرة، ثم افتح ملاحظة، ثم «Open in viewer»، ثم أغلق المعاينة وأغلق الملاحظة: يجب أن تبقى قائمة الملاحظات كما هي (غير مصغّرة وغير مغلقة).
2. كرر الخطوات في الحافظة (عنصر نصي ثم عنصر صورة): يجب ألا تُصغَّر قائمة الحافظة.
3. افتح المفكرة، ثم ملاحظة، ثم أغلق المعاينة وحدها واترك الملاحظة مفتوحة: يجب ألا تُصغَّر القائمة ولا الملاحظة.
4. افتح المفكرة، انقر نقرتين على ملاحظة ثم أغلق نافذتها، ثم انقر نقرتين على ملاحظة أخرى: يجب أن يختفي تضليل الملاحظة الأولى في اللحظة نفسها، ويبقى تضليل الثانية وحدها.
5. كرر الخطوة 4 في الحافظة مع عنصرين نصيين.
6. تحقق من أن البطاقات المثبّتة تحتفظ بمؤشر التثبيت (خلفية AccentSoft) لكن بلا حد `LineStrong` إلا للمحددة.

**النتيجة المتوقعة:** القوائم تبقى في مكانها بعد إغلاق التوابع بلا وميض زر في شريط المهام، وبطاقة واحدة فقط تبدو محددة في أي لحظة. محرر الملاحظة الآن يظهر في شريط المهام مثل حوار تعديل الحافظة (هذا مقصود).

**إن تكرر التصغير:** افحص `%APPDATA%\Adawat\adawat.log`؛ سطور `Side-effect minimize undone` أو `Owner restored after close` تعني أن الحارس عمل، وغيابها يعني أن النافذة المصغَّرة ليست قائمة المفكرة المسجّلة.

**الفشل:** تصغير القائمة إلى شريط المهام، أو بقاء تضليل بطاقتين معاً بعد التحديد الجديد.

---

### T-25 — التصدير من قائمة السياق وأزرار حوار الحافظة (2026-11-26)

**الغرض:** التحقق من أن حوار حفظ الملف لا يغلق القائمة التي أُطلق منها، وأن حوار تعديل الحافظة يطابق حوار المفكرة في النسخ والتصدير.

**الخطوات:**

1. الحافظة: انقر بالزر الأيمن على عنصر **نصي** ثم «Export...»، واحفظ الملف `.md`: يجب أن يبقى حوار الحفظ ظاهراً حتى تنتهي، وأن تبقى قائمة الحافظة مفتوحة، وأن يُكتب الملف.
2. المفكرة: انقر بالزر الأيمن على ملاحظة ثم «Export...»، واحفظ الملف: يجب ألا تُغلق قائمة الملاحظات أثناء الحوار.
3. الحافظة: انقر بالزر الأيمن على عنصر **صورة** ثم «Save image as...»، واحفظ الصورة: يجب ألا تُغلق القائمة.
4. الحافظة: افتح «Edit details» لعنصر نصي: يجب أن ترى `Cancel, RTL / LTR, Copy, Export..., Preview..., Save`؛ جرّب Copy وExport (يصدّر النص المعدّل في المربع) وPreview.
5. أغلق حوار الحفظ بـ`Cancel` ثم انقر خارج القائمة: يجب أن تُغلق القائمة كالمعتاد (سلوك الإغلاق عند فقدان التركيز لم يتغير).
6. كرر الخطوة 5 في المفكرة.

**النتيجة المتوقعة:** لا تختفي القوائم عند فتح حوار الحفظ، ويُكتب الملف المصدَّر، ويبقى الإغلاق التلقائي عند النقر خارج القائمة فعّالاً في الأوقات العادية. حوار الحافظة يعرض الآن نفس أزرار حوار المفكرة.

**الفشل:** اختفاء القائمة فور فتح حوار الحفظ، أو عدم كتابة الملف، أو بقاء القائمة مفتوحة بعد النقر خارجها في الخطوة 5.

---

### T-26 — تأكيد الحذف وخيارا الإعدادات (2026-11-26)

**الغرض:** التحقق من ظهور حوار التأكيد قبل حذف الملاحظات وعناصر الحافظة، ومن أن خياري الإعدادات يسمحان بالحذف المباشر.

**الخطوات:**

1. افتح الإعدادات ← **General** ← قسم **Deleting**: يجب أن يكون الخياران مفعّلين افتراضياً.
2. المفكرة: زر أيمن على ملاحظة ← **Delete**: يجب أن يظهر حوار تأكيد. جرّب `Cancel` و`Escape`: تبقى الملاحظة. ثم `Delete`: تُحذف.
3. الحافظة: زر أيمن على عنصر نصي ← **Delete**، وكرر مع عنصر صورة: يجب أن يظهر الحوار، والإلغاء يبقي العنصر. وعند **Delete** يختفي العنصر من القائمة فوراً، ولا تبقى بطاقة فارغة للصورة.
4. الحافظة: **Clear History**: يجب أن يظهر حوار تأكيد قبل حذف غير المثبّت؛ الإلغاء لا يحذف شيئاً.
5. ألغِ تحديد **Confirm before deleting clipboard entries** ثم احذف عنصراً من الحافظة: يجب أن يُحذف مباشرة بلا حوار. أعد التحديد وتأكد من عودة الحوار.
6. ألغِ تحديد **Confirm before deleting notes** ثم احذف ملاحظة: يجب أن تُحذف مباشرة بلا حوار.
7. **Restore Defaults**: يجب أن يعود الخياران مفعّلين.

**النتيجة المتوقعة:** الحوار يظهر فقط عندما يكون الخيار المقابل مفعّلاً، ولا يحذف `Cancel` أو `Escape` شيئاً. الحذف التلقائي القديم للملاحظات/العناصر الزائدة لا يسأل لأنه ليس إجراءً من المستخدم.

**الفشل:** حذف بلا سؤال رغم تفعيل الخيار، أو بقاء الحوار بعد `Delete`، أو عدم حفظ الإعداد بين فتح الإعدادات وإغلاقها.

---

### T-27 — أزرار حوارات الإضافة والتنقل بالأسهم (2026-11-27)

**الغرض:** التحقق من أن حوارَي الإضافة يعرضان الأزرار المطلوبة فقط، ومن التنقل بين البطاقات بالأسهم وفتحها بـ`Enter`، ومن فاصل سهم القوائم المنسدلة.

**الخطوات:**

1. الإعدادات: افتح أي قائمة منسدلة (مثل `Open Float shelf` أو `OCR Language`): يجب أن يظهر فاصل واضح بين النص والسهم.
2. المفكرة ← **New Note**: يجب أن يعرض `Cancel` و`RTL / LTR` و`Import...` و`Preview...` فقط، وزراً أساسياً باسم `Add`؛ لا يظهر `Copy` ولا `Export`.
3. في `New Note` اضغط **Import...** واختر ملف `.txt` أو `.md`: يجب أن يُستبدل المحتوى، ويُملأ العنوان من اسم الملف إن كان فارغاً، ولا تُغلق القائمة خلف الحوار.
4. الحافظة ← **Add**: يجب أن يعرض `Cancel` و`RTL / LTR` و`Import...` و`Preview...` و`Add`، وأن تكون الأزرار كاملة بلا قص.
5. في الحافظة: بدون تحديد، `Down` يحدد أول بطاقة و`Up` يحدد الأخيرة. كرر `Up` عند الأولى و`Down` عند الأخيرة: يتوقف التحديد ولا يلتف.
6. اكتب نصاً في البحث ثم تنقّل بالأسهم: ينتقل التحديد بين النتائج الظاهرة فقط، وتُمرَّر البطاقة المحددة إلى مجال الرؤية.
7. `Enter` على ملاحظة محددة يفتح حوار التعديل، وعلى نص حافظة يفتح تفاصيل التعديل، وعلى صورة يفتح معاينة الصورة.
8. `Tab` إلى زر `Close` ثم `Enter`: يُغلق الزر النافذة ولا يفتح البطاقة المحددة.

**النتيجة المتوقعة:** الأزرار المذكورة فقط في حوارَي الإضافة، والاستيراد يستبدل المحتوى، والتنقل يحترم البحث والفلتر ويتوقف عند الطرفين، و`Enter` يفتح المحدد دون تعطيل الأزرار.

**الفشل:** ظهور `Copy`/`Export` في حوار الإضافة، أو قص الأزرار، أو التفاف التحديد، أو انتقال التحديد إلى بطاقة مخفية بالبحث، أو فتح بطاقة عند الضغط على `Enter` وزر آخر في التركيز.

---

### T-30 — تحميل النصوص الطويلة على دفعات (2026-11-27)

**الغرض:** التأكد من أن فتح ملاحظة أو عنصر حافظة طويل لا يُجمّد المؤشر، وأن النص الكامل يبقى محفوظاً ويُبحث فيه.

**الخطوات:**

1. أنشئ ملاحظة يزيد طولها عن 5000 حرف (أو الصق نصاً طويلاً في ملاحظة موجودة) واحفظها.
2. افتح الملاحظة للتعديل: يجب أن تظهر أول دفعة بسرعة دون تجميد المؤشر، ويظهر شريط التقدم لحظة الفتح فقط.
3. مرّر إلى أسفل مربع النص: تُضاف الدفعة التالية، ويبقى موضع التمرير قريباً من مكانه، بلا تجميد ملحوظ.
4. كرر التمرير حتى نهاية النص، ثم اضغط **Save** وأعد فتح الملاحظة: يجب أن يظهر النص كاملاً.
5. قبل الوصول إلى الأسفل، اضغط **Copy** أو **Preview...** أو **Export...**: يجب أن تتضمن النتيجة النص كاملاً لا الجزء الظاهر.
6. قبل الوصول إلى الأسفل، اكتب حرفاً في بداية النص: يجب أن تُلحق بقية النص تلقائياً ثم يُحفظ كاملاً.
7. كرر الخطوات نفسها على عنصر نصي طويل في الحافظة من **Edit details**، وتأكد من **Save** ثم إعادة الفتح.
8. ابحث في قائمة الملاحظات أو الحافظة عن كلمة موجودة فقط في الجزء الأخير من نص طويل: يجب أن تظهر البطاقة.

**النتيجة المتوقعة:** فتح سريع بلا تجميد، وتحميل تدريجي عند التمرير، ونص كامل عند الحفظ/النسخ/التصدير/المعاينة، وبحث يشمل النص كاملاً.

**الفشل:** تجميد واضح عند الفتح، أو حفظ/نسخ/تصدير جزء ناقص، أو ضياع الذيل بعد التحرير، أو عدم العثور على كلمة في الجزء غير المعروض.

---

### T-31 — نافذة استهلاك الشبكة (2026-12-03)

**الغرض:** التحقق من الإجماليات والفترات واختيار المحول واستمرارية السجل.

**الخطوات:**

1. افتح **Network Usage…** من قائمة أيقونة التطبيق، وتأكد من ظهور نافذة الإجماليات بلا تجميد.
2. اترك التطبيق يعمل دقائق ثم أعد فتح النافذة: يجب أن يزداد الرفع/التنزيل في «Today».
3. تحقق من «Yesterday» و«This week» (يبدأ الاثنين) و«This month» و«Last month» وفترة **From/To** مخصصة.
4. من قائمة المحول داخل النافذة اختر محولاً غير Automatic، ثم أعد الفتح وتأكد من بقاء الاختيار، ثم أعد Automatic.
5. كرر الاختيار من **Settings ← Network**: يجب أن يتطابق مع النافذة.
6. أغلق التطبيق وأعد تشغيله: يجب أن تبقى إجماليات الأيام السابقة (لا تُصفَّر).
7. بدّل الثيم بين Paper & Ink وGraphite Pro وLight/Dark: يجب أن تتبع النافذة الثيم بلا إعادة تشغيل.

**النتيجة المتوقعة:** نافذة سلسة، أرقام متزايدة، فترات صحيحة، اختيار محول محفوظ في الاتجاهين، وسجل يبقى بعد إعادة التشغيل.

**الفشل:** تجميد عند الفتح أو التحديث، أرقام لا تتغير، بداية أسبوع خاطئة، اختيار لا يُحفظ، أو تصفير السجل عند إعادة التشغيل.

---

### T-32 — النصوص الكبيرة في العارض والمعاينة (2026-12-03)

**الغرض:** التأكد من زوال التجميد عند فتح النصوص المتوسطة/الكبيرة والتنقل والبحث والتكبير.

**الخطوات:**

1. افتح ملف Markdown متوسطاً (نحو 130KB) وآخر كبيراً (عدة MB) في العارض: يجب أن تظهر بداية المستند بسرعة وبلا تجميد.
2. مرّر إلى المنتصف والنهاية: يجب أن تظهر الشرائح بسلاسة، وأن يكون النص صحيحاً لا مقطوعاً في منتصف السطر.
3. افتح ملف نصي عادي كبيراً (سجل عدة MB بسطر واحد طويل): يجب ألا يتجمد الفتح، ويظهر منتصفه سليماً.
4. استخدم البحث (`Ctrl+F`) عن كلمة في نهاية ملف كبير: يجب أن ينتقل إليها بسرعة ويُميّزها.
5. طبّق تكبيراً (مثلاً 150%) وبدّل RTL ثم LTR: يجب أن يُعاد رسم الشرائح بشكل صحيح.
6. ابحث عن مصطلح يظهر في عدة شرائح ثم `F3`/`Shift+F3`: يجب أن ينتقل بين النتائج دون قياس الشرائح السابقة.
7. كرر الفتح نفسه من **Preview** في الحافظة أو المفكرة: يجب أن تظهر المعاينة بلا تجميد أيضاً.
8. افتح PDF كبيراً للتأكد من عدم تأثر مساره: يبقى كما كان.

**النتيجة المتوقعة:** فتح وتمرير وبحث وتكبير سلسة في العارض والمعاينة، ونص كامل ودقيق، ومسار PDF بلا تغيير.

**الفشل:** تجميد عند الفتح أو التبديل أو التكبير، شرائح فارغة/مكررة، بحث لا يجد نتيجة موجودة، نص مقطوع، أو تأثر PDF.

---

### T-33 — تسمية Float وقوائم السياق (2026-12-04)

**الغرض:** التحقق من تسمية نافذة Float، ومن عرض قوائم السياق كاملة وإغلاقها عند النقر خارجها.

**الخطوات:**

1. اضغط `Ctrl+Shift+Space` لفتح Float (أو المفتاح المخصص لديك).
2. اضغط زر القلم بجانب الاسم أعلى النافذة، اكتب اسماً مثل «Downloads»، واضغط `Enter`: يجب أن يتغير الاسم في الأعلى ويبقى بعد إضافة ملفات أو تغيير الحجم.
3. أعد التسمية واضغط `Escape`: يجب أن يعود الاسم السابق. امسح الاسم واضغط `Enter`: يجب أن يعود «Float».
4. أعد التسمية ثم انقر داخل النافذة خارج الحقل: يجب أن يُحفظ الاسم.
5. انقر يميناً على ملف داخل Float (أو على مساحة فارغة): يجب أن تظهر القائمة كاملة، بعرض مريح، وبلا قصّ لأي نص حتى لو كانت قريبة من حافة الشاشة.
6. مرّر داخل القائمة إن كانت أطول من الشاشة: يجب أن يظهر شريط تمرير رأسي بدل قصّ آخر العناصر.
7. انقر داخل النافذة خارج القائمة: يجب أن تُغلق القائمة. أعد الفتح وانقر على تطبيق آخر خارج Float: يجب أن تُغلق أيضاً.
8. كرر الخطوة 5–7 على قائمة شريط النظام بجانب الساعة: يجب أن تظهر كاملة وتُغلق عند النقر خارجها.

**النتيجة المتوقعة:** اسم مخصص يظهر في رأس Float ويُحفظ أثناء فتح النافذة، وقوائم سياق مريحة وكاملة تُغلق بالنقر خارجها.

**الفشل:** عدم ظهور حقل الاسم أو عدم حفظه، بقاء الاسم القديم بعد `Escape` أو المسح، قصّ عناصر القائمة، أو بقاء القائمة مفتوحة بعد النقر خارجها.

---

### T-34 — مراقب السرعة داخل شريط المهام (2026-12-04، محدَّث 2026-12-12)

> **مُستبدل جزئياً بـT-35 (2026-12-13):** أُزيلت أيقونة الصينية وHide/Show Taskbar Monitor نهائياً، وصار المراقب شريط وحدات. استخدم خطوات T-35 للنسخة الحالية؛ تبقى خطوات هذا الاختبار مرجعاً للسلوك السابق.

**الغرض:** التحقق من ظهور مراقب الرفع/التنزيل داخل شريط المهام نفسه، ومن الإيماءات والقائمة وتبديل العجلات بعجلة الفأرة.

**الخطوات:**

1. افتح Settings ← Network، فعّل «Show upload and download speeds inside the taskbar»، وأغلق الإعدادات: يجب أن يظهر سطران داخل الشريط بعد NetBalancer، وأن تختفي أيقونة Adawat من صينية النظام. يجب أن تبدأ أزرار المهام بعد المراقب لا تحته، وأن تكون النقطة أكبر مع فراغ واضح قبل المعدل.
2. نزّل ملفاً كبيراً أو افتح فيديو: يجب أن يتغير سطر التنزيل كل نصف ثانية تقريباً (لا كل ثلاث ثوانٍ)، وارفع ملفاً: يتغير سطر الرفع. مرّر مؤشر الفأرة فوق المراقب: تظهر تفاصيل اليوم في تلميح.
3. انقر زر الفأرة الأيسر على المراقب: تُفتح نافذة Network Usage.
4. انقر بالزر الأيمن: تظهر القائمة كاملة بلا قصّ أو نقاط زائدة، ومنها Network Usage وQuick Wheel وSettings وHide Taskbar Monitor. اختر Hide: يختفي المراقب فوراً وتعود أيقونة الصينية بلا رسالة خطأ.
5. انقر بالزر الأيمن على أيقونة الصينية واختر «Show Taskbar Monitor»: يعود المراقب فوراً (أقل من ثانية) بلا تجمّد ولا Hud، ويعود حجز الأزرار. كرر Hide/Show عدة مرات سريعة: يجب ألا يتجمد التطبيق ولا تبقى أزرار تحت المراقب.
6. اسحب النقطة/المراقب للأعلى 18 نقطة وأفلت: تظهر عجلة Ctrl+Space السريعة عند المؤشر، واختر أداة منها.
7. اسحب ملفاً وأفلته على المراقب: تظهر عجلة الملفات بالوضع الأخير (Convert/Tools/Actions)، وانقر زهرة لتنفيذ العملية.
8. أثناء سحب ملف فوق العجلة، مرّر المؤشر فوق كبسولة Shift أو Ctrl أو Alt أعلى العجلة: يجب أن تتبدل العجلة فوراً ويُبرز الوضع النشط، دون الحاجة إلى لوحة المفاتيح. الكبسولات الآن أكبر وأوضح.
9. مرّر عجلة الفأرة فوق العجلة في وضع النقر، وأثناء سحب ملف أيضاً: تنتقل بين الأوضاع بنقرة واحدة لكل درجة، ويتغير مركزها إلى `TOOLS 2/3` مثلاً. أغلق العجلة بالنقر خارجها أو `Escape`، ثم أعد إفلات ملف: يجب أن يبدأ بالوضع الذي اخترته.
10. بدّل الثيم Light/Dark من Settings: يجب أن تتبع ألوان المراقب والعجلة والكبسولات الثيم فوراً.
11. أعد تشغيل Explorer (أو أغلق العملية وأعد تشغيلها): يجب أن يعود المراقب خلال ثانية تقريباً، وأن يعود حجز الحيز بعد أن يعيد Explorer تخطيط الشريط، وأن تبقى أيقونة الصينية مخفية ما دام المراقب ظاهراً.

**النتيجة المتوقعة:** مراقب مدمج داخل الشريط يحجز حيزاً فعلياً، ويحل محل أيقونة الصينية بقائمة كاملة أثناء ظهوره، ويتحدث كل نصف ثانية، ويعمل التبديل بين الوضعين فوراً بلا تجمّد ولا رسالة، وتعمل كل إيماءاته وقائمته وتبديل عجلاته بعجلة الفأرة (حتى أثناء سحب Shell) أو كبسولات المفاتيح دون لوحة مفاتيح.

**الفشل:** ظهوره كنافذة عائمة أو فوق الشريط، بقاء أزرار المهام تحته، اختفاء أيقونة الصينية دون عودتها عند الإخفاء، بقاء رسالة `UpdateState failed.` أو Hud عند التبديل، جمود التطبيق عند Hide/Show، قصّ نصوص القائمة، ثبات الأرقام ثلاث ثوانٍ أو عدم تحديثها، عدم فتح النافذة/القائمة، إغلاق Quick Wheel فور الإفلات، عدم ظهور عجلة الملفات أو بدؤها بوضع خاطئ، عدم بقائها بعد الإفلات أو عدم تنفيذ الزهرة بالنقر، عدم استجابة دوران العجلة (خصوصاً أثناء سحب ملف) أو كبسولات المفاتيح، عدم اتباع الثيم، أو عدم عودته بعد إعادة تشغيل Explorer.

---

### T-35 — شريط الوحدات ومشغّل الموسيقى (2026-12-13، محدَّث 2026-12-15)

> **ملاحظة (2026-12-15):** استُبدل تخطيط الكبسولات المستقلة بالتخطيطات الثلاثة (Unified Dock الافتراضي، Glyph Pills، Smart Focus Slot) وصارت مفاتيح الوحدات في Settings ← Taskbar. تبقى خطوات الموسيقى والسحب والإفلات والنقطة والطي صالحة، وتُفحص التخطيطات الجديدة في T-36.

**الغرض:** التحقق من شريط الوحدات الجديد، والنقطة وحدها، ومفاتيح الإظهار، والطي التلقائي، ومشغّل الموسيقى وقوائمه وسحبه وإفلاته، وحذف أيقونة الصينية.

**الخطوات:**

1. شغّل النسخة الجديدة: يجب ألا تظهر أيقونة Adawat في صينية النظام، ويظهر الشريط بعد NetBalancer بالتخطيط الافتراضي Unified Dock: النقطة ثم الشبكة ثم الموسيقى ثم الكبسولة الموحّدة CPU/RAM/GPU/FPS بحسب ما هو مفعّل.
2. Settings ← Taskbar ← Widgets: ألغِ CPU وRAM ثم Music ثم Network واحدة تلو الأخرى. عند إلغاء الكل يجب أن تبقى كبسولة النقطة وحدها (نحو 30 نقطة)، وتعود أزرار المهام إلى التوسع.
3. أعد تفعيل الكل ثم فعّل GPU وFPS: يجب أن يظهر ما يتسع له الشريط فقط، وتظهر كبسولة `⋯` لقيم الوحدات المطوية، والنقر عليها يعرض القيم ووصلة Settings.
4. من قائمة النقطة: انقر يميناً/يساراً، وتحقق من Network Usage وMusic وQuick Wheel وFloat وWelcome وSettings وExit، وقسم Taskbar widgets بتأشير `✓` يطابق الإعدادات.
5. اسحب النقطة للأعلى وأفلت: تفتح Quick Wheel. أفلت ملفاً على النقطة: تفتح عجلة الملفات. أعد تشغيل Explorer: يعود الشريط خلال ثانية.
6. انقر كبسولة الشبكة: تفتح Network Usage. انقر كبسولة CPU/GPU/RAM: يظهر تلميح بالنسبة (وللذاكرة المستخدم/الإجمالي)، وGPU يعمل إن توفرت عدادات PDH.
7. الموسيقى: اسحب ملفات MP3/WAV إلى كبسولة الموسيقى أو إلى نافذة الموسيقى: تُضاف وتُشغّل. استخدم السابق/التشغيل/التالي في الكبسولة وفي النافذة، وعدّاد المقطع/الكل وخط التقدّم، ثم جرّب المدة والصوت.
8. افتح نافذة Music: أنشئ قائمة ثانية، أضف مقاطع، اسحب صفاً لإعادة ترتيب المقاطع، واسحب قائمة لإعادة ترتيب القوائم، وأفلت ملفات على قائمة لإضافتها إليها، ثم انقر مقطعاً للتشغيل، وجرّب شريط التقدّم والصوت والعشوائي والتكرار.
9. أغلق Adawat وأعد تشغيله ثم افتح Music: يجب أن تعود القوائم وترتيب المقاطع والمقطع النشط ومستوى الصوت من `%APPDATA%\Adawat\music.json`.
10. بدّل الثيم Light/Dark وPaper/Graphite، وجرّب 100% و125% DPI: يتبع الشريط والنافذة الثيم، وتبقى الكبسولات مقروءة وغير مقصوصة.
11. تحقق من الحرارة وFPS: تظهر `—` مع تلميح يشرح الحاجة إلى مصدر مرتفع الصلاحية؛ لا يتوقف الشريط ولا يرمي استثناء.
12. أثناء تشغيل مقطع، احذف القائمة التي تحتوي الملف المفتوح (ولو بدّلت القائمة النشطة قبل الحذف): يجب أن يتوقف الصوت فوراً، وتُغلق قائمة السياق بلا تعليق، ولا يبقى ملف مفتوح، ويعمل Play على القائمة الباقية. ثم احذف المقطع الحالي أثناء التشغيل: ينتقل إلى التالي إن وُجد، وإلا يتوقف بلا صوت عالق.
13. اسحب النقطة 18 نقطة للأعلى وأفلت داخل الشريط أو خارجه: تظهر عجلة Ctrl+Space عند المؤشر، ولا تُفتح القائمة بدلها.
14. أعد تسمية قائمة من قائمة سياقها («Rename queue...») أو بنقرة مزدوجة على صفها: اكتب اسماً واضغط `Enter`، ثم أعد التشغيل وتحقق من بقاء الاسم. اتركه فارغاً أو اضغط `Escape`: لا يتغير الاسم.
15. جرّب أغلفة: MP3 بوسم APIC، وFLAC بـPICTURE، وM4A/MP4 بـ`covr`، ومجلد فيه `cover.jpg` أو `folder.png`، وملف بلا غلاف: يظهر الغلاف في مربع 76 بمقاس مستدير، ويعود رمز النوتة عند غيابه.
16. أضف فيديو MP4 (أو WMV/AVI حسب أكواد النظام): يُضاف إلى القائمة مثل الأغنية، ويُشغَّل صوته فقط بلا نافذة فيديو، وتعمل له المدة والتقديم والسابق/التالي والتكرار والعشوائي والغلاف إن وُجد. تحقق أن نافذة Music صارت أصغر (نحو 620×524) وبقيت كل عناصرها ظاهرة.

**النتيجة المتوقعة:** شريط وحدات مستقل لكل وحدة، نقطة وحدها عند الحاجة، طي تلقائي بلا سحق أزرار المهام، مشغل موسيقى مدمج بقوائم محفوظة قابلة لإعادة التسمية وأغلفة وصوت فيديو، ولا أيقونة في صينية النظام.

**الفشل:** بقاء أيقونة في الصينية، ازدحام الشريط وسحق أزرار المهام، عدم عودة أزرار المهام عند إخفاء الوحدات، عدم حفظ القوائم/المقطع/الصوت/الاسم الجديد، ظهور رمز بدل غلاف موجود، فشل تشغيل فيديو مدعوم أو ظهور سطح فيديو، تعطل الشريط أو ظهور استثناء عند تفعيل GPU/FPS، أو تجمّد عند تبديل الوحدات/إعادة تشغيل Explorer.

---

### T-36 — تخطيطات شريط المهام الثلاثة وSmart Focus Slot (2026-12-15)

**الغرض:** التحقق من التخطيط الافتراضي Unified Dock، وتخطيطي Glyph Pills وSmart Focus Slot، ومنتقي التخطيط في Settings، ولوحة التركيز العائمة، والطي بعرض `⋯`، والثيمات وDPI.

**الخطوات:**

1. Settings ← Taskbar ← Layout: يجب أن يظهر منتقي ثلاثي (Unified Dock / Glyph Pills / Smart Focus Slot) وUnified Dock محدّداً افتراضياً. بدّل بينها: يتغير الشريط خلال نحو 0.2 ثانية، وتبقى أزرار المهام بلا تراكب أو فراغ. أعد تشغيل Adawat: يبقى آخر تخطيط. اضغط Restore Defaults: يعود Unified Dock.
2. Unified Dock: لاحظ النقطة، والشبكة بسطرين مضغوطين (مثل `2.4K` و`0.0K`)، والموسيقى بثلاثة أزرار وخط تقدّم، ثم الكبسولة الموحّدة بأربعة مقاطع CPU/RAM/GPU/FPS وخطوط فاصلة رفيعة وتلميح مستقل لكل مقطع. بدّل Memory readout بين Percent وUsed GB وFree GB: يتغير المقطع ويتسع للنص الجديد دون قصّ، والتلميح يعرض المستخدم/المتبقي/الكل/النسبة دائماً.
3. Glyph Pills: تظهر كبسولات أيقونة + قيمة للحساسات (CPU/ذاكرة/GPU/FPS) بأيقونات متجهية بلون Accent، وذاكرة الغيغابايت بصيغة `15.9G`، وتلميح كل كبسولة يحمل الاسم الكامل والقيمة. كبسولة الموسيقى تعرض زر التشغيل/الإيقاف وخط التقدّم فقط، وعند التحويم يظهر السابق/التالي دون أن يقفز زر التشغيل. تأكد من عدم قصّ القيم عند 10.5 و12 نقطة.
4. Smart Focus Slot: تظهر كبسولة واحدة فيها اسم الحساس وقيمته وأربع نقاط (النشطة ممطولة بلون Accent). اتركها دون لمس: يجب أن تتبدل القيمة كل 4 ثوانٍ بين الحساسات المفعّلة. انقر الكبسولة: تتقدم وتُثبَّت (لا تتبدل تلقائياً بعدها)، وانقر يميناً: تعود للتدوير التلقائي. عند تحميل CPU/GPU ≥90% أو حرارة ≥80° أو RAM ≥90% أو FPS <30 ينبغي أن يفضّل الحساس الأكثر خطورة ويُبرز قيمته.
5. لوحة التركيز: مرّر المؤشر فوق كبسولة Smart Focus أو انقرها: تظهر لوحة عائمة 2×2 فوق الشريط تعرض CPU/RAM/GPU/FPS، وتبقى مفتوحة عند نقل المؤشر إليها ثم تُغلق بعد نحو 0.2 ثانية من مغادرتها، ودون أن يتغير عرض الشريط أو تتزحزح الكبسولات. القيم الساخنة تظهر بلون Accent.
6. عند تعطيل الحساس المثبّت أو الحساس الحالي من Settings: ينتقل التركيز إلى حساس مفعّل ويعود التدوير التلقائي؛ وعند تعطيل الحساسات كلها تختفي كبسولة التركيز ولا تُفتح اللوحة.
7. الطي: اضبط Text size على 13 مع FreeGb وتفعيل كل الوحدات. في Unified Dock يجب أن تُطوى الوحدات الأقل أولوية وتظهر `⋯` بلا تجاوز 380 نقطة ولا سحق أزرار المهام؛ النقر على `⋯` يعرض قيم الوحدات المطوية ووصلة Settings. في Glyph Pills يجب أن تبقى الكبسولات ضمن السقف بلا قصّ. أعد حجم الخط إلى 12: تعود الوحدات.
8. بدّل الثيم Light/Dark وPaper & Ink/Graphite Pro وجرّب DPI 100% و125%: تتلون كل العناصر فوراً (الأيقونات واللوحة العائمة والنقاط) وتبقى النصوص والكبسولات غير مقصوصة.
9. أعد اختبار الموسيقى عبر التخطيطات: التشغيل/الإيقاف/السابق/التالي وخط التقدّم يعملان في Unified Dock وSmart Focus، وفي Glyph Pills يعمل زر التشغيل على الكبسولة وأزرار النقل عند التحويم، مع بقاء السحب والإفلات إلى كبسولة الموسيقى.
10. مع NetBalancer ظاهراً ثم مخفياً: ابقَ على Unified Dock (أعرض تخطيط) وتأكد أن الشريط يبقى ملاصقاً لجهة الصينية وأن أزرار المهام تتسع وتتقلص بلا تراكب.

**النتيجة المتوقعة:** ثلاثة تخطيطات قابلة للاختيار والحفظ تعمل على شريط المهام الحي، Unified Dock افتراضي متوازن وواضح، Glyph Pills مضغوط بلا قصّ، Smart Focus Slot يتدور ويثبّت ويفتح لوحته العائمة دون التأثير على التخطيط، والطي يحترم السقف ويعيد المساحة.

**الفشل:** عدم ظهور المنتقي أو عدم حفظ الاختيار، تجاوز 380 نقطة أو قصّ القيم أو تراكب مع الصينية/الأزرار، كسر شكل أي تخطيط عند تبديل الثيم أو DPI، عدم ظهور اللوحة أو بقاؤها عالقة أو تحريكها الشريط، عدم استجابة التثبيت/النقر الأيمن/التدوير، أو أي استثناء في سجل التطبيق.

---

### T-37 — نافذة الحساسات العائمة (2026-12-15)

**الغرض:** التحقق من نافذة الحساسات العائمة الشفافة دائمة البقاء فوق النوافذ، ومن تفعيلها واختيار حساساتها من Settings، وسحبها وحفظ موضعها وقائمة سياقها، ومن ظهورها فوق الألعاب بلا إزعاج، ومن إصلاح إخفاء وحدات Unified Dock.

**الخطوات:**

1. افتح Settings ← Taskbar وانزل إلى قسم «Sensor overlay»: يجب أن يكون مفتاح «Show always-on-top sensor overlay» غير مفعّل، والمفاتيح الفرعية CPU وMemory وGPU وFPS وNetwork وMusic مفعّلة كلها. فعّل المفتاح الرئيسي: تظهر نافذة HUD صغيرة شفافة داكنة في أعلى يمين الشاشة فوق كل النوافذ، بلا إطار وبلا زر في شريط المهام، ولا تسرق التركيز من النافذة التي تعمل عليها. اضغط زر «Enable temperature & FPS…» إن كان المساعد متوقفاً: يجب أن يظهر «Helper: starting…» فوراً ويتحول الزر إلى «Starting…» بلا تجميد الإعدادات، ثم يعمل خلال ثوانٍ؛ وإن ظهر UAC فوافق عليه.
2. اترك الأدوات الست: يظهر CPU وRAM وGPU وFPS وNET وMUSIC بفواصل رفيعة وشريط Accent. تعرض NET سرعتي التنزيل/الرفع المضغوطتين (النقر يفتح Network Usage، والتلميح يعرض القيم الكاملة واليوم)، وتعرض MUSIC أزرار السابق/التشغيل-الإيقاف/التالي واسم المقطع الحالي (النقر على الخلية يفتح Music Window). عند عمل مساعد الحساسات تظهر حرارة CPU/GPU بدل النسبة، وFPS رقماً؛ دونه تظهر النسب و`—` لـFPS. بدّل Memory readout بين Percent وUsed GB وFree GB: تتغير قيمة RAM في النافذة فوراً، والتلميح يعرض المستخدم/المتبقي/الكل/النسبة.
3. ألغِ GPU ثم Network ثم FPS ثم CPU ثم الذاكرة ثم Music واحدة تلو الأخرى: يختفي القسم المقابل فوراً وتتقلص النافذة بلا فراغ. عند إلغاء الكل تختفي النافذة وتبقى إمكانية إعادة أي أداة لإظهارها بلا إعادة تفعيل المفتاح الرئيسي. جرّب أزرار الموسيقى (السابق/التشغيل/التالي): يجب أن تتحكم بالتشغيل دون أن تسحب النافذة.
4. اسحب النافذة بالزر الأيسر من أي مكان إلى منتصف الشاشة ثم إلى حافة الشاشة: تتبع المؤشر بسلاسة وتُثبَّت داخل حدود الشاشة. أغلق Adawat وأعد تشغيله: تعود النافذة إلى آخر موضع محفوظ ما دام داخل شاشة متاحة.
5. انقر عليها بالزر الأيمن: تظهر قائمة فيها «Sensor overlay settings…» (تفتح Settings على صفحة Taskbar)، و«Reset position» (تعيدها إلى أعلى اليمين)، و«Hide sensor overlay» (تخفيها وتطفئ المفتاح الرئيسي). أعد تفعيلها من Settings: تعمل من جديد. أغلقها بـAlt+F4 إن أمكن: يُطفأ المفتاح الرئيسي ولا تعود وحدها عند التشغيل التالي.
6. بدّل الثيم بين Paper & Ink وGraphite Pro وبين Light وDark وجرّب DPI 125%: تتلون خلفية اللوحة وحدودها وشريطها وقيمها فوراً، وتبقى القيم غير مقصوصة.
7. شغّل GTA 5 أو أي لعبة ملء الشاشة بوضع نافذة بلا حدود (Borderless) أو Windowed: تبقى النافذة ظاهرة فوقه بلا وميض ولا سرقة تركيز حتى بعد تفعيل اللعبة أو تبديل دقتها (حارس `ForceTopmost` يعيد رفعها كل 500ms)؛ جرّب اختيار CPU/FPS فقط لتصغيرها. ملاحظة: وضع Fullscreen الحصري (exclusive) في Windows يتجاوز أي نافذة عائمة عادية — استخدم Borderless/Windowed في إعدادات اللعبة.
8. تأكد من إصلاح الإخفاء: في Unified Dock ألغِ Network speeds وMusic player: يجب أن يبقى الشريط نقطة + الكبسولة الموحّدة فقط بلا كبسولات شبكة/موسيقى عالقة وبلا قصّ، وتعود أزرار المهام للاتساع. ثم أعد تفعيلهما.
9. مع فتح النافذة وفعّل FPS فيها بينما FPS في الشريط مغلق: يجب أن يطلب التطبيق `fps:on` من المساعد وتظهر القراءة. أغلق النافذة وأطفئ FPS في الشريط: يرسل التطبيق `fps:off`.
10. اضغط Restore Defaults في Settings: تُطفأ النافذة وتُعاد الأدوات الست مفعّلة والموضع إلى الافتراضي.

**النتيجة المتوقعة:** نافذة حساسات عائمة شفافة داكنة صغيرة تُفعَّل من Settings وتُخصَّص حساساتها، تُسحب ويُحفظ موضعها، قائمة سياق كاملة، تتبع الثيم والذاكرة، ولا تظهر عالقة عند إلغاء الشبكة/الموسيقى في Unified Dock.

**الفشل:** نافذة معتمة أو بإطار أو في شريط المهام أو تسرق التركيز، قصّ القيم أو بقاء فراغ بعد إلغاء أداة، عدم حفظ الموضع أو خروج النافذة عن الشاشة، عدم عمل السحب أو النقر الأيمن، عدم تحديث الثيم/قراءة الذاكرة، إطفاء المفتاح الرئيسي عند إلغاء آخر أداة، بقاء الشبكة/الموسيقى بعد إلغائهما في Unified Dock، تجميد Settings عند Enable/Disable أو بقاء الزر على «Starting…» بلا نهاية، عدم عمل أزرار الموسيقى أو فتح نافذتي الشبكة/الموسيقى من اللوحة، عدم بقاء اللوحة فوق لعبة Borderless/Windowed، أو أي استثناء في السجل.

---

### T-38 — إغلاق Adawat يغلق كل المهام والعمليات (2026-12-16)

**الغرض:** التحقق من أن إغلاق Adawat لا يترك أي عملية أو مهمة أو خطّاف أو نافذة تعمل في الخلفية، سواء أُغلق من القائمة أم أُنهي من مدير المهام.

**الخطوات:**

1. فعّل مساعد الحساسات (Settings ← Taskbar ← Enable) واتركه متصلاً حتى تظهر الحرارة وFPS. افتح Float واحداً أو اثنين، ونافذة أداة (مثل Network Usage أو Music)، وأظهر النافذة العائمة، وشغّل مقطعاً.
2. افتح Task Manager ← Details: سجّل وجود `Adawat.exe` واحد للواجهة وآخر بالوسيط `--sensor-helper`، و`PresentMon.exe` إن كان FPS مفعّلاً، وتأكد في Task Scheduler من وجود مهمة `Adawat Sensors` بحالة Running.
3. أغلق Adawat من «Exit Adawat» في قائمة النقطة: يجب أن تختفي كل النوافذ فوراً، ويختفي `PresentMon.exe` خلال ثانية، ويختفي `Adawat.exe --sensor-helper` خلال ثوانٍ، وتصبح مهمة `Adawat Sensors` Ready (لا Running) مع بقاء تعريفها لتسجيل الدخول التالي.
4. أعد تشغيل Adawat ثم أنهِ عملية الواجهة من Task Manager (End task) بدل الإغلاق النظيف: يجب أن يختفي مساعد الحساسات و`PresentMon.exe` تلقائياً خلال ثوانٍ (حراسة كائن `Local\Adawat.SingleInstance`/PID الأب).
5. اترك المساعد يعمل بلا واجهة (أغلق Adawat نهائياً) وانتظر دقيقتين: يجب أن يتوقف المساعد وحده ولا يبقى في الذاكرة.
6. أعد الفحص بعد كل حالة: لا `Adawat.exe` ولا `PresentMon.exe` ولا `Adawat Sensors` بحالة Running، ولا شريط مهام محجوز أو نافذة عائمة عالقة، ولا استثناء «operation canceled» في `%LOCALAPPDATA%\Adawat\adawat.log`.

**النتيجة المتوقعة:** إغلاق التطبيق ينهي الواجهة والمساعد وPresentMon والمهمة الجارية وكل النوافذ والخطّافات، ويبقى تعريف المهمة فقط للدخول التالي.

**الفشل:** بقاء `PresentMon.exe` أو المساعد بعد الإغلاق أو بعد إنهاء الواجهة، بقاء المهمة Running، بقاء شريط محجوز أو نافذة/Float ظاهرة، استثناء عند الخروج، أو عدم خروج Adawat خلال ثوانٍ.

---

### T-39 — ظهور النافذة العائمة فوق GTA 5 (Borderless) (2026-12-16)

**الغرض:** التحقق من أن Adawat يحوّل GTA V من Fullscreen الحصري إلى Borderless تلقائياً عند تفعيل النافذة العائمة، فتبقى اللوحة ظاهرة فوق اللعبة بلا سرقة تركيز.

**الخطوات:**

1. أغلق GTA V تماماً. تأكد من وجود `%USERPROFILE%\Documents\Rockstar Games\GTA V\settings.xml` وفيه `<Windowed value="0" />`.
2. افتح Adawat وفعّل «Show always-on-top sensor overlay» مع ترك «Keep GTA V borderless for the overlay» مفعّلاً (الافتراضي): خلال ثوانٍ يجب أن يصبح في `settings.xml` السطر `<Windowed value="2" />`، ويظهر بجانبه `settings.xml.adawat-backup` أول مرة فقط، مع رسالة نجاح أو سطر في السجل (`overlay: GTA V switched to borderless`).
3. شغّل GTA V: يجب أن يبدأ بوضع Borderless (لا يملك الشاشة حصرياً)، وتظهر لوحة الحساسات فوقه أثناء اللعب، ويبقى التركيز في اللعبة (الماوس والكيبورد يتحكمان باللعبة لا بالنافذة).
4. بدّل دقة اللعبة أو نافذة/ملء الشاشة ثم عد إلى Borderless؛ تبقى اللوحة ظاهرة ويعيد `ForceTopmost` رفعها بعد أي تبديل.
5. غيّر الوضع داخل اللعبة إلى Fullscreen ثم أغلقها: خلال 5 ثوانٍ يعيد Adawat كتابة `<Windowed value="2" />` تلقائياً ما دامت النافذة العائمة مفعّلة، بلا أي خيار إضافي خاص باللعبة.
6. جرّب لعبة أخرى بوضع Borderless/Windowed: تبقى اللوحة ظاهرة أيضاً. أما ملء الشاشة الحصري في أي لعبة فيغطيه T-41 عبر طبقة التوافق التلقائية.

**النتيجة المتوقعة:** GTA V يعمل Borderless تلقائياً عند تفعيل النافذة، واللوحة ظاهرة فوقه دون سرقة تركيز، مع نسخة احتياطية واحدة ودون أي مفتاح تفعيل/تعطيل خاص باللعبة.

**الفشل:** بقاء `<Windowed value="0" />`، تلف ملف الإعدادات أو فقدان إعدادات اللعبة، الكتابة أثناء تشغيل اللعبة، عدم ظهور اللوحة فوق Borderless، اختفاء اللوحة أو سرقة التركيز، أو بقاء أي خيار GTA في Settings.

---

### T-40 — حساس قراءة/كتابة القرص في الشريط والنافذة العائمة (2026-12-16)

**الغرض:** التحقق من أن القرص المختار أو مجموع كل الأقراص يظهر في الشريط والنافذة العائمة بسرعتي قراءة/كتابة حقيقيتين بوحدة الميجابايت، ويتكيّف مع ضيق المساحة، ويتبع اختيار المستخدم.

**الخطوات:**

1. افتح Settings ← Taskbar. تأكد أن «Storage read/write» مفعّل افتراضياً، وافتح منتقي «Storage drive»: يجب أن يسرد كل وحدة تخزين جاهزة — القرص الداخلي (مثل Samsung)، الأقسام E:/F:/G:/I:، والفلاشة أو الهارد الخارجي المتصل — بحرفها وسعتها الكاملة والمتاحة وتسميتها وطرازها الفعلي (مثل `C:  176 GB total  ·  2.2 GB free  ·  PM981 NVMe SED Samsung…`)، ووسم `removable` للفلاشات، ثم خيار «All drives (combined, …)» في آخر القائمة. صِل فلاشة USB وتأكد أنها تظهر خلال 5 ثوانٍ، وافصل أخرى وتأكد أنها تختفي بلا تعطّل.
2. اختر قرصاً غير قرص النظام إن وُجد، ثم افتح الشريط والنافذة العائمة: يجب أن يظهر حرف القرص نفسه في الاثنين، والسرعتان **مكدّستان فوق بعضهما** بالميجا (`R 12.3M` ثم `W 3.2M`) في Unified Dock وGlyph Pills وSmart Focus Slot والنافذة العائمة، بلا سطر أفقي عريض.
3. انسخ ملفاً كبيراً (مثلاً 1GB) إلى القرص المختار وراقب: ترتفع سرعة الكتابة (السطر `W`) بالميجا في الشريط واللوحة خلال نصف ثانية، ثم تهبط بعد انتهاء النسخ. حوّم على المقطع/الخلية: يعرض التلميح السرعتين الدقيقتين بـ`MB/s` والمستخدم/المتاح/الكل ونسبة الاستخدام.
4. اختر «All drives (combined)»: يجب أن يعرض الشريط واللوحة `ALL` بدل حرف القرص، وأن تساوي السرعة مجموع سرعات كل وحدات التخزين المتصلة بما فيها الفلاشة (قارنها سريعاً باختيار كل وحدة على حدة أثناء نسخ متوازٍ)، وأن يكون المستخدم/المتاح/الكل في التلميح مجموع كل الوحدات مع عددها.
5. بدّل «Unit» و«Kilobyte» من صفحة Network أو Taskbar: تتغيّر قراءة الشبكة فقط، ويبقى سطرا القرص بالميجا في الشريط واللوحة (`R 12.3M`/`W 3.2M`) بلا تغيير.
6. املأ القرص حتى يتجاوز 90% مستخدم (أو اختر قرصاً كذلك، أو ALL على أقراص معظمها ممتلئ): يتحول سطرا القراءة/الكتابة إلى لون Accent في الشريط واللوحة.
7. أطفئ «Storage read/write»: يختفي المقطع من الشريط والخلية من النافذة بلا فراغ أو قصّ. ثم جرّب التخطيطات الثلاثة: يظهر DISK في Unified Dock وGlyph Pills وSmart Focus Slot، وعند ضيق الشريط يُطوى أولاً إلى `⋯`، ولوحة Smart Focus تعرضه بصف كامل، وتأكد أن عمود DISK أقرب لعرض بقية المقاطع وأن عنوان DISK أُسقط في Dock فقط ليتّسع السطران.
8. اضغط Restore Defaults: يعود المفتاح مفعّلاً والقرص إلى «أول وحدة تخزين» (قيمة فارغة).

**النتيجة المتوقعة:** قراءة/كتابة حقيقية بالميجابايت للقرص المختار أو لمجموع كل الأقراص، معروضة في سطرين مكدّسين في الشريط واللوحة، مع تلميح كامل، وتنبيه لوني عند الامتلاء، وطي أول عند الضيق، وعرض مضغوط لا يوسّع الشريط، واختيار محفوظ واحد يقود العرضين.

**الفشل:** بقاء السطرين `0.0M` أثناء نسخ فعلي، اختلاف القرص بين الشريط واللوحة، خطأ في مجموع ALL مقارنة بجمع الأقراص، ظهور وحدة غير الميجا، اختلاف شكل الوحدة عند تغيير إعدادات الشبكة، رجوع القراءة والكتابة إلى سطر أفقي واحد أو قصّ السطرين، بقاء فراغ أو قصّ عند الإطفاء، عدم ظهور DISK في أحد التخطيطات، عدم الطي أولاً أو تجاوز عرض الشريط، أو عدم عودة القرص الافتراضي في Restore Defaults.

---

### T-41 — دعم ملء الشاشة الحصري لكل الألعاب والبرامج تلقائياً (2026-12-16)

**الغرض:** التحقق من أن Adawat يضيف طبقة التوافق `DXMAXIMIZEDWINDOWEDMODE` لأي برنامج Direct3D يعمل بملء شاشة حصري عندما تكون النافذة العائمة مفعّلة، فتُطبَّق عند تشغيله التالي، وأن الإزالة من القائمة تحذف ما أضافه Adawat فقط.

**الخطوات:**

1. فعّل النافذة العائمة، وشغّل لعبة Direct3D تضبط ملء شاشة حصري (Exclusive Fullscreen) وليست Borderless.
2. أثناء اللعب، تحقق في `%APPDATA%\Adawat\overlay-compat.json` من تسجيل مسار اللعبة، وفي `regedit` ← `HKCU\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers` من وجود قيمة باسم مسار اللعبة تحمل `DXMAXIMIZEDWINDOWEDMODE` (مع أي رموز سابقة). وإن كانت اللعبة لا تزال في ملء الشاشة فلن تظهر اللوحة فوقها في هذه الجلسة، وهذا متوقع.
3. أغلق اللعبة وأعد تشغيلها: يجب أن تبدأ كنافذة بلا حدود ممتدة على الشاشة (Borderless Windowed)، وتظهر لوحة الحساسات فوقها، ويبقى التركيز للعبة.
4. أضف يدوياً رمز توافق آخر لنفس الملف (مثلاً `HIGHDPIAWARE`) ثم من قائمة النافذة العائمة بزر أيمن اختر «Undo fullscreen compatibility fixes»: يجب أن يزول `DXMAXIMIZEDWINDOWEDMODE` فقط ويبقى `HIGHDPIAWARE`، ويُحذف `overlay-compat.json`، وتعود اللعبة لسلوكها الأصلي عند التشغيل التالي.
5. جرّب برنامج Direct3D آخر بملء شاشة حصري (مشغّل فيديو أو لعبة أخرى): تتكرر الإضافة لمساره، ولا يُضاف أي شيء إذا كان البرنامج بوضع نافذة أو Borderless.
6. عطّل النافذة العائمة وأعد الخطوة 1: لا تُضاف طبقات جديدة ولا تُعدَّل مفاتيح GTA، ويبقى ما سبق تسجيله حتى تختار الإزالة.

**النتيجة المتوقعة:** طبقة توافق تُضاف تلقائياً لملف اللعبة الحصرية عند تفعيل النافذة العائمة وتُطبَّق عند تشغيلها التالي بلا حقن أو خطّافات، مع إزالة دقيقة لما أضافه Adawat فقط.

**الفشل:** عدم إضافة الطبقة أو إضافتها أثناء تشغيل اللعبة بلا أثر، عدم بدء اللعبة كنافذة بلا حدود بعد إعادة التشغيل، إزالة رموز توافق أخرى مع رموز Adawat، إضافة الطبقة لبرنامج بنافذة عادية، نقص في التركيز، أو أي حقن/خطّاف لعملية اللعبة.

---

### T-42 — Smart Focus بالحساس الأساسي والتدوير الاختياري وتمرير الحساسات (2026-12-16)

**الغرض:** التحقق من أن الحساس الأساسي يظهر أولاً ويثبت عند تعطيل التدوير، وأن التمرير الأفقي يمنع قصّ الحساسات في الشريط الضيق دون المساس بالشبكة أو الموسيقى أو طي `⋯`.

**الخطوات:**

1. من Settings ← Taskbar ← Smart Focus Slot اختر Strip layout = Smart Focus Slot، واختر Primary sensor = GPU مثلاً مع إبقاء Auto-rotate مفعّلاً: يجب أن يظهر GPU أولاً في الكبسولة ثم يتنقل بين الحساسات المفعّلة (ويقفز إلى الأسخن عند وجوده). التلميح يذكر الحساس الأساسي وحالة التدوير.
2. انقر الكبسولة: تدور وتُثبَّت وتفتح لوحة التفاصيل؛ انقر بزر أيمن: تعود للتلقائي من الأساسي.
3. أطفئ Auto-rotate: يجب أن يبقى الحساس الأساسي ظاهراً باستمرار، والنقر يفتح لوحة التفاصيل فقط بلا تبديل حتى بعد الانتظار. أعد تشغيل Auto-rotate ثم عطّل الأساسي من قائمة Widgets: يحل محله أول حساس مفعّل بلا فراغ.
4. بدّل إلى Unified Dock ثم Glyph Pills، وضيّق عرض شريط المهام (أو صغّر الدقة/كبّر المهام) حتى لا تتسع الحساسات والشبكة والموسيقى معاً: يجب أن ينكمش مستطيل الحساسات وحده ويظهر شريط رفيع أسفله مع مقبض بمقاس يتناسب مع الفائض، وتبقى الشبكة والموسيقى كاملتين خارجه.
5. مرّر عجلة الفأرة فوق مستطيل الحساسات، ثم اسحب داخل المستطيل، ثم اسحب المقبض: يتحرك محتوى الحساسات أفقياً وتظهر الحساسات المخفية تدريجياً، بلا تجاوز خارج حدود المستطيل وبلا قفزات. وسّع المساحة مرة أخرى: يختفي الشريط الرفيع ويعود المحتوى طبيعياً.
6. عندما تضيق المساحة كثيراً حتى يصبح المنفذ أصغر من 56dip، تُطوى الموسيقى ثم الشبكة إلى `⋯`، ويبقى الحساس قابلاً للتمرير. تحقق أن عرض الشريط المحجوز من شريط المهام لم يزد وأن النقر على النقطة وفتح القوائم ما زال يعمل. كرّر الخطوات 4–6 في الثيمين وفي RTL إن أمكن.

**النتيجة المتوقعة:** أساسي واضح وثابت عند تعطيل التدوير، وتدوير يبدأ به عند تفعيله، ومنفذ تمرير أفقي أنيق للحساسات فقط يمنع قصّها ويُبقي الشبكة والموسيقى و`⋯` كما هي.

**الفشل:** ظهور حساس غير الأساسي أولاً، تبديل الحساس بالنقر عند تعطيل التدوير، تعطّل الكبسولة عند تعطيل الأساسي، قصّ حساس بلا شريط تمرير أو شريط ظاهر دائماً بلا فائض، تحرك/اختفاء الشبكة أو الموسيقى أو النقطة مع التمرير، خروج المحتوى عن حدود المستطيل، أو زيادة عرض الشريط المحجوز.

---

### T-43 — تنبيهات عتبات الحساسات أعلى الشاشة (2026-12-16)

**الغرض:** التحقق من ظهور بطاقة التنبيه أعلى الشاشة بلا سرقة تركيز عند تجاوز العتبة، من الطابور والإيقاف المؤقت والنقر، ومن الدقة في التفعيل والتهدئة وتجاهل القراءات المفقودة.

**الخطوات:**

1. افتح Settings ← Alerts واضغط Test alert: تظهر بطاقة أعلى منتصف الشاشة التي بها المؤشر، بنفس أسلوب Hud، دون أن تفقد النافذة النشطة تركيزها. حوّم المؤشر فوقها: تبقى مفتوحة أكثر من 6 ثوانٍ، ثم أبعده وأعد النقر عليها: تختفي.
2. اضغط Test alert مرتين بسرعة (أو اجعل اختبارين متتاليين): تظهر البطاقات واحدة بعد الأخرى لا متراكبة. أغلق Adawat أثناء ظهور بطاقة: لا تظهر أخطاء إغلاق.
3. اضبط «CPU load» على حد منخفض مؤقتاً (مثلاً 5%) وفعّله، ثم شغّل عملية تُحمّل المعالج: يجب ألا يظهر التنبيه قبل مرور ثانيتين متصلتين فوق الحد، ثم يظهر مرة واحدة؛ أعد التحميل خلال 5 دقائق: لا يتكرر، وبعده يتكرر. أوقف التحميل حتى يهبط دون الحد بهامش ثم أعد التحميل: يتسلح من جديد.
4. اضبط «Memory free» على حد أعلى من المتاح الحالي مؤقتاً وتأكد من ظهور التنبيه؛ جرّب «Storage used» أو «Storage free» مع اختيار قرص ممتلئ أو «All drives» وتأكد أن نص التنبيه يذكر القرص أو «all drives». جرّب «Low frame rate» أثناء لعبة/فيديو: يظهر عند هبوط FPS تحت الحد فقط إذا كان هناك قراءة FPS فعلية.
5. عطّل مساعد الحساسات أو أوقف PresentMon: لا تظهر تنبيهات حرارة/FPS كاذبة ولا تتجمد التنبيهات الأخرى. أطفئ «Show Adawat alerts»: تتوقف كل التنبيهات فوراً ويبقى زر Test alert صالحاً لمعاينة الشكل.
6. اضغط Restore Defaults: تعود التنبيهات مفعّلة بحدودها الافتراضية (حرارة 85°، ذاكرة مستخدمة 90%، وحدود بقية المقاييس المذكورة في صفحة Alerts).

**النتيجة المتوقعة:** تنبيهات موثوقة غير مزعجة ولا مفعِّلة تظهر أعلى الشاشة بلغة Adawat، تحترم مدة التجاوز والتهدئة والهامش والطابور، وتتيح اختباراً فورياً وتحكماً كاملاً في كل عتبة.

**الفشل:** بطاقة تسرق التركيز أو تظهر في Alt+Tab، تراكب بطاقتين، تكرار التنبيه كل ثانية بدل التهدئة، تنبيه كاذب عند غياب القراءة أو بعد تجاوز لحظي، بقاء البطاقة عالقة عند المرور أو عدم اختفائها بالنقر، أو عدم حفظ/استعادة الحدود.

---

### T-44 — إخفاء الخيارات التابعة، تنعيم حواف تمرير الحساسات، ووحدة التخزين الفيزيائية كاملة (2026-12-16)

**الغرض:** التحقق من أن الخيارات المعتمدة على مفتاح/وضع لا تظهر قبل تفعيله، وأن الحساسات المقطوعة جزئياً أثناء التمرير تتلاشى بلطف بدل القطع الحاد، وأن القرص الفيزيائي متعدد الوحدات يمكن مراقبته كوحدة واحدة.

**الخطوات:**

1. افتح Settings ← Tools وأوقف Extract Text (OCR): يجب أن يختفي خيار OCR Language وخيارات الاستخراج التابعة فوراً، وتعود عند تفعيل الأداة. وفي Taskbar بدّل التخطيط من Smart Focus Slot: يختفي قسم Smart Focus Slot (Auto-rotate + Primary sensor) ويعود عند اختياره. أطفئ Memory فيختفي Memory readout، وأطفئ Storage read/write فيختفي Storage drive وشرحه، وأطفئ النافذة العائمة فيختفي قائمة وحداتها، وأطفئ Show Adawat alerts فيختفي جسم صفحة Alerts وأقسامها ويبقى المفتاح وزر Test alert.
2. في Unified Dock ثم Glyph Pills وضيّق شريط المهام حتى يظهر شريط التمرير، ثم مرّر بالمقبض/العجلة إلى منتصف الطريق: يجب أن تتلاشى الحافة التي خلفها محتوى مخفي (يسار عند وجود محتوى سابق ويمين قبل نهاية المحتوى) عبر ~10dip بدل القطع الحاد، وألا يظهر تلاشٍ على حافة لا يوجد خلفها شيء (بداية/نهاية المحتوى). عند عدم وجود فائض لا يظهر أي تلاشٍ ولا شريط تمرير.
3. من Settings ← Taskbar ← Storage drive (مع تفعيل Storage read/write) اختر خيار Whole disk لقرص فيه أكثر من وحدة (مثل NVMe يحوي C: وD: أو قرص آخر يحوي وحدات متعددة): يجب أن يظهر في الشريط والنافذة العائمة اسم مختصر (`NVMe`/`SSD`/`DISK`) بدل حرف القرص، وأن يساوي معدل القراءة/الكتابة مجموع الوحدات (تحقّق بكتابة ملف على إحدى وحدات ذلك القرص)، وأن تعرض التلميحات والتنبيهات مجموع السعة والمتاح وأسماء الوحدات (`C:, D:`). أعد تشغيل الإعدادات وتأكد من بقاء الاختيار بعد `Migrate`.

**النتيجة المتوقعة:** لا تظهر خيارات بلا مفتاحها، وتتلاشى الحواف المقطوعة أثناء التمرير فقط حيث يوجد محتوى مخفي، ويمكن اختيار القرص الفيزيائي كاملاً ورؤية شارة نوعه وسرعاته وسعته المجمّعة.

**الفشل:** بقاء خيار تابع ظاهراً بعد إيقاف مفتاحه أو اختفاء خيار دائم، عودة القطع الحاد أو تلاشٍ في حافة بلا محتوى أو ظهور التلاشي بلا فائض، أو عدم ظهور خيار Whole disk أو خطأ في جمع السرعات/السعات أو رفض `PHYS<n>` بعد إعادة التحميل.

---

### T-45 — قائمة قيم الحساسات السريعة من قائمة Tray (2026-12-17)

**الغرض:** التحقق من فتح قائمة صغيرة حية لقيم الحساسات من قائمة Tray، وتحديثها أثناء الفتح، واختفائها بمجرد النقر خارجها.

**الخطوات:**

1. افتح قائمة Tray (زر النقطة أو النقر الأيمن عليها) واضغط **Sensor values** بجوار Settings: تظهر قائمة صغيرة ببطاقات أنيقة بلا عنوان «Sensors»: لكل صف شارة أيقونة وتسمية وقيمة (CPU وMemory وGPU وFPS وStorage وNetwork) بقيمها الحالية.
2. اترك القائمة مفتوحة ثانيتين أو ثلاثاً والمؤشر فوقها أو بعيداً عنها: تتغير القيم الحية (حمل CPU/الذاكرة/الشبكة) كل ثانية دون إغلاق القائمة.
3. انقر في أي مكان خارج القائمة: تختفي فوراً. أعد فتحها واضغط Escape: تختفي أيضاً.
4. جرّب في الثيمين Paper & Ink وGraphite Pro وفي الوضعين الفاتح والداكن، ومع اختيار قرص عادي/Whole disk/All drives: يظهر اسم التخزين الصحيح والسرعتان والنسبة، وتظهر `—` عند غياب قراءة FPS/الحرارة/الشبكة.

**النتيجة المتوقعة:** قائمة صغيرة أنيقة ببطاقات أيقونة/تسمية/قيمة بلا عنوان زائد، تعرض كل قيم الحساسات حية وتختفي ببساطة عند النقر خارجها أو Escape دون التأثير على أي نافذة أخرى.

**الفشل:** عدم فتح القائمة من زر Sensor values، بقاء القائمة مفتوحة عند النقر خارجها، تجمّد القيم، أو قصّ النصوص/عدم وضوحها في أحد الثيمين.

---

### T-46 — الترجمة دون إنترنت: الحزم والنافذة وترجمة الشاشة وأدوات العجلة/Tray (2026-12-17)

**الغرض:** التحقق الحي من الخيار A: تنزيل حزمة لغة عند الطلب من داخل الواجهة، ثم ترجمة النصوص وترجمة الشاشة دون إنترنت، وظهور الأداتين في العجلة السريعة وقائمة Tray.

**الخطوات:**

1. افتح Settings ← Translation: يظهر الزوج الافتراضي English → Arabic وقائمة 11 حزمة (0 of 11 مثبتة) بمسار التخزين `%LOCALAPPDATA%\Adawat\Translation\Models`. اضغط **Download** على English → Arabic (الحزمة ~117MB): يظهر تقدّم بالنسبة والحجم ثم Verifying ثم Installed مع الترخيص والنسبة. جرّب **Cancel** أثناء التنزيل ثم **Resume** للتأكد من الاستكمال، ثم **Delete** مع التأكيد.
2. أعد تنزيل English → Arabic ثم **اقطع الاتصال بالإنترنت** وافتح **Translate** من العجلة السريعة أو Tray: يجب أن تظهر نافذة مضغوطة (480px) بعنوانَي From/To عائمين وبلا شرح طويل أو زر Manage languages. اكتب جملاً إنجليزية متنوعة (تحية، سؤال طبي، جملة طويلة بسطرين) واضغط Translate أو Ctrl+Enter: تظهر الترجمة العربية داخل مربع RTL تلقائياً. اضغط زر **RTL/LTR**: يتغير اتجاه مربع الناتج وحده بينما يبقى مربع المصدر كما هو (LTR للإنجليزية) ولا يتأثر منتقي From. جرّب Swap ثم أعد الترجمة في الاتجاه المعاكس (يصبح مربع المصدر RTL تلقائياً ومربع الناتج LTR) وCopy وClear وCancel أثناء ترجمة نص طويل.
3. بدّل اللغة المصدر بين English وArabic وFrench وTurkish وتأكد أن قائمة To تعرض فقط الاتجاهات الموجودة فعلاً في manifest (English→Arabic/French/German/Spanish/Russian، وكل من Arabic/French/German/Spanish/Russian/Turkish→English، مع تعطيل Swap حيث لا يوجد اتجاه معاكس مثل Turkish→English)؛ واختر زوجاً غير مثبّت (مثل English → French) لترى رسالة غياب الحزمة وزر التنزيل ثم نزّل الحزمة من النافذة نفسها وتابع إعادة الترجمة تلقائياً. تحقق أيضاً من أن اختيار الزوج الافتراضي في Settings ← Translation يتبع الاتجاهات الصالحة.
4. أغلق Translate وافتح أدوات العجلة السريعة وقائمة Tray وتأكد من ظهور Translate وScreen Translation (وفي Settings ← Tools إمكانية إطفائهما وبقاء الإطفاء بعد إعادة التشغيل)، وأن Tools ← Restore Defaults يعيد الزوج الافتراضي.
5. افتح **Screen Translation** على سطح مكتب فيه نص إنجليزي/عربي مع تثبيت حزمة OCR المناسبة: تظهر نافذة الترجمة فوق لقطة الشاشة خلال ثوانٍ، وتظهر الترجمات بجوار الأسطر الأصلية بالاتجاه الصحيح (عربية RTL/غيرها LTR)، وزر تبديل الزوج يعيد الترجمة، والنقر على سطر ينسخه، وزر الإغلاق/Escape/النقر الأيمن يغلق دون تغيير ما تحت النافذة. جرّب أيضاً زوجاً بلا حزمة فتظهر دعوة التنزيل وفتحها Settings ← Translation.
6. أعد تشغيل Adawat وتأكد من بقاء الزوج المختار والحزم المثبتة والأدوات، ومن عدم ظهور أي طلب شبكة أثناء الترجمة العادية بعد تثبيت الحزمة، ومن نظافة الخروج (اختفاء عمليات ONNX دون أخطاء).

**النتيجة المتوقعة:** تنزيل حزمة عند الطلب مع تقدّم وإيقاف/استئناف/حذف وتحقق، ترجمة محلية كاملة دون إنترنت باتجاه RTL/LTR صحيح مع زر يقلب اتجاه مربع الناتج وحده، وقوائم لغات واتجاهات مشتقة من manifest، وترجمة شاشة واضحة فوق مواضع OCR دون المساس بالمحتوى، وأداتان ظاهرتان في العجلة وTray مع حفظ الإعدادات، وزمن أول ترجمة أقل بفضل التسخين المسبق.

**الفشل:** فشل التنزيل/الاستئناف/التحقق أو ظهور ملفات في `Models\<id>` قبل اكتمالها، أي محاولة اتصال أثناء الترجمة، ترجمة مقطوعة/بلا اتجاه أو تجمد الواجهة، تأثر مربع المصدر بزر RTL/LTR أو ظهور أزواج غير موجودة في manifest، عدم إغلاق ترجمة الشاشة أو تعديلها للشاشة، أو عدم ظهور الأداتين/عدم حفظ الإعدادات.

---

### T-47 — العجلة السريعة بأيقونات فقط (2026-12-17)

**الغرض:** التحقق من أن العجلة السريعة تعرض الأيقونات فقط في منتصف البتلات بدون التصاق بالحواف، وأن اسم الأداة يظهر في المنتصف عند التأشير أو التنقل بالأسهم، مع بقاء كل الأدوات قابلة للاختيار.

**الخطوات:**

1. افتح العجلة السريعة (Ctrl+Space أو من النقطة في الشريط) مع تفعيل الأدوات الاثنتي عشرة: يجب أن تظهر أيقونة واحدة في منتصف كل بتلة بلا أي نص تحتها، مع فراغ متوازن بين كل أيقونة وحواف البتلة، وكبسولة المنتصف «TOOLS».
2. مرّر المؤشر على البتلات المختلفة (خاصة «Translate Screen» و«Bluetooth» و«Screenshot») وبـالأسهم: تُبرز البتلة بلون التمييز وتظهر أيقونتها وحدها، ويعرض منتصف العجلة اسم الأداة كاملاً في سطر أو سطرين دون التصاق بحواف الكبسولة، وعند المؤشر على المنتصف يظهر CANCEL بلون الخطر.
3. اضغط أداة للتأكد من فتحها، وجرّب تعطيل عدد من الأدوات من Settings ← Tools (حتى 3–5 أدوات): تبقى الأيقونات متمركزة وبأحجام مناسبة ولا تتكسر العجلة.
4. كرّر في الثيمين Paper & Ink وGraphite Pro وفي الوضعين الفاتح والداكن وعلى DPI مختلف (100% و125%): تظهر الأيقونات واضحة وألوانها مطابقة للثيم.

**النتيجة المتوقعة:** عجلة نظيفة بأيقونات فقط متمركزة بحشوة متوازنة، واسم الأداة واضح في المنتصف عند التأشير، وكل الأداة تعمل.

**الفشل:** بقاء أي نص تحت الأيقونات، التصاق الأيقونات أو الكبسولة بالحواف، قصّ أسماء الأدوات الطويلة في المنتصف، أو اختفاء أيقونة/عدم عمل أداة.

---

### T-48 — صندوق الترجمة الحي، اتجاه الناتج الكامل، أيقونات العجلة وقائمة الحساسات (2026-12-17)

**الغرض:** التحقق الحي من الصندوق الحي العائم فوق الشاشة ومن قلب اتجاه مربع الناتج كاملاً، وتمييز أيقونات العجلة، وفتح قائمة الحساسات بالنقر مع بقاء السحب والتمرير، وتصميم القائمة الجديد.

**الخطوات:**

1. افتح **Translate Screen** (بعد تثبيت حزمة en→ar وحزمة OCR الإنجليزية) واختر **Live Box** من بطاقة الوضع (أو من شريط الأدوات في وضع Full Screen): تتحول الحالة إلى إرشاد السحب ويتحول المؤشر إلى Crosshair. اسحب فوق فقرة إنجليزية؛ تُغلق شاشة الترجمة وتظهر فوق المنطقة نفسها نافذة شبه شفافة فوق كل النوافذ، يمكن رؤية المحتوى تحتها، ويظهر الشريط العلوي (English → Arabic، Live، Copy، Close) والنص العربي داخل الصندوق. جرّب Esc أو النقر الأيمن أثناء السحب للتأكد من الإلغاء دون فتح صندوق.
2. اسحب الصندوق من شريطه العلوي إلى منطقة نص آخر، وغيّر حجمه من المقبض السفلي الأيمن (بحد أدنى مريح)، ثم اضغط Copy للتأكد من نسخ الترجمة، وClose للإغلاق. تأكد أن بقية الشاشة تبقى قابلة للاستخدام أثناء وجود الصندوق (ليست طبقة حجب كاملة) وأن الصندوق لا يسرق التركيز.
3. ضع الصندوق فوق نص ثابت ثم فوق نص متغير (فيديو/تمرير) ثم فوق خلفية فارغة: تتحدث الترجمة خلال ~1–2 ثانية عند الحركة أو تغيّر المحتوى فقط، ولا تعيد الترجمة بلا تغيير، ولا تظهر ترجمة للصندوق نفسه (لا حلقة التقاط ذاتي)، ويختفي النص عند غياب المحتوى، ولا يرتفع استهلاك المعالج بلا داعٍ على نص ثابت. افتح صندوقين مستقلين للتأكد من عملهما معاً، وجرّب زوجاً بلا حزمة مثبتة لرؤية التنبيه/زر الحزمة، وزوجاً هدفه عربي (RTL) وآخر هدفه إنجليزي (LTR).
4. افتح **Translate** وترجم English → Arabic: يظهر الناتج في مربع RTL (النص والمحاذاة والالتفاف إلى اليمين، وشريط التمرير عند الحاجة على الجهة المقابلة). اضغط زر RTL/LTR: ينقلب مربع الناتج كاملاً إلى LTR (النص والمحاذاة والالتفاف وشريط التمرير) بينما لا يتأثر مربع المصدر ولا منتقي From. بدّل إلى Arabic → English وتأكد أن مربع المصدر RTL تلقائياً ومربع الناتج LTR تلقائياً، ثم جرّب نصاً طويلاً متعدد الأسطر لإظهار شريط التمرير والتأكد من انعكاسه مع اتجاه المربع.
5. افتح العجلة السريعة وتأكد أن أيقونة **Extract Text** هي إطار المسح (Scan) وأن **Translate** هي A字 وأن **Fix Layout** لوحة مفاتيح وأن **Translate Screen** كرة أرضية — بلا تكرار بين Extract Text وTranslate — وأن اسم كل أداة يظهر في كبسولة المنتصف عند التأشير وأن كل أداة تفتح نافذتها/وظيفتها. جرّب في الثيمين والوضعين الفاتح والداكن وعلى DPI مختلف.
6. في شريط المهام بتخطيط Unified Dock ثم Glyph Pills: انقر يساراً بلا تحريك على مستطيل الحساسات فتظهر قائمة **Sensor values** كاملة. جرّب النقر مع السحب أفقياً على المستطيل (عند وجود فائض) وسحب مقبض الشريط الرفيع وعجلة الفأرة للتأكد من بقاء التمرير وعدم فتح القائمة عند السحب، وأن النقر القصير وحده يفتحها. كرر مع **Smart Focus**: النقر الأيسر يفتح القائمة، النقر الأيمن يعيد التدوير التلقائي من الحساس الأساسي، التحويم يعرض لوحة التركيز، والعجلة تدوّر وتثبّت.
7. افتح قائمة الحساسات وراقبها: لا يوجد عنوان «Sensors» ولا فاصل، وتظهر البطاقات الست (CPU، Memory، GPU، FPS، Storage، Network) بشارة أيقونة وتسمية وقيمة، تتحدث كل ثانية وتلتف القيم الطويلة (Storage/Network) دون قصّ، وتختفي بالنقر خارجها أو Escape، وتظهر في موضع مناسب قرب المؤشر في الثيمين والوضعين الفاتح والداكن وDPI مختلف.

**النتيجة المتوقعة:** صندوق حي شبه شفاف قابل للسحب وتغيير الحجم يترجم محتوى منطقته باستمرار دون التقاط نفسه أو إثقال المعالج، واتجاه مربع الناتج كامل ينقلب بالزر دون تأثر المصدر، وأيقونات عجلة واضحة ومتمايزة، والنقر على الحساسات يفتح القائمة الجديدة بينما تعمل السحب/التمرير/يمين Smart Focus كما كانت.

**الفشل:** التقاط الصندوق لنفسه أو ظهور ترجمته داخل نفسه، تجمّد ترجمة المحتوى المتغير أو استهلاك مستمر على نص ثابت، بقاء طبقة حجب/سرقة تركيز، انقلاب الاتجاه على النص وحده دون المربع أو شريط التمرير أو تأثر مربع المصدر، تشابه أيقونات Extract Text وTranslate، فتح القائمة أثناء سحب/تمرير الحساسات أو تعطّل يمين Smart Focus/التحويم، بقاء عنوان «Sensors» أو قصّ القيم أو عدم اختفاء القائمة مع Escape/النقر الخارجي.

---

### T-49 — شاشة Translate باختيار الوضع، ترجمة المنطقة المحددة، والصندوق الحي بلا التقاط ذاتي وتحديث عند الحركة/التغيّر فقط (2026-12-17)

**الغرض:** التحقق الحي من أن شاشة Translate تنتظر اختيار المستخدم أولاً (Full Screen / Live Box / Select Region)، وأن خيار Region يترجم المنطقة المحددة فقط ويعرض نتيجة بسيطة، وأن الصندوق الحي يترجم الفقرات بدقة أكبر دون التقاط نفسه ولا يعيد الترجمة باستمرار.

**الخطوات:**

1. افتح **Translate Screen** من العجلة السريعة أو Tray: تظهر لقطة الشاشة معتمة وفوقها بطاقة **Translate Screen** في المنتصف فيها ثلاثة أزرار: **Full Screen** و**Live Box** و**Select Region**، وشريط علوي فيه منتقيا اللغة وزر التبديل وClose. تأكد أن الحالة تعرض «Choose a mode» ولا تبدأ أي قراءة/ترجمة تلقائية (لا اختفاء للبطاقة ولا صناديق). جرّب Esc أو النقر الأيمن: تُغلق الشاشة دون تغيير سطح المكتب.
2. افتح Translate Screen مرة أخرى واختر **Full Screen**: تظهر صناديق الترجمة فوق النص كما كانت، مع Copy All وLive Box في الشريط. تأكد أن النقر على سطر ينسخه وأن Close/Esc يغلق دون تعديل الشاشة.
3. عد إلى بطاقة الاختيار واختر **Select Region**: يتحول المؤشر إلى Crosshair ويظهر إرشاد السحب. اسحب مستطيلاً حول فقرة إنجليزية واحدة فقط (ليس الشاشة كلها): تظهر حالة القراءة ثم الترجمة، ثم تُغلق شاشة الترجمة وتظهر بطاقة نتيجة مبسطة قرب المستطيل فيها الترجمة العربية RTL والزوج اللغوي وزرا Copy وClose. تأكد أن النص المترجم يخص المنطقة المحددة فقط (لا نصوص من خارجها). جرّب Copy للتأكد من النسخ، وسحب رأس البطاقة لتحريكها، ثم Esc/Close.
4. كرر Select Region على منطقة فارغة بلا نص: تظهر رسالة بعدم وجود نص قابل للقراءة ويعود وضع التحديد (Crosshair) لإعادة المحاولة دون إغلاق الشاشة. جرّب Esc أثناء السحب ثم Esc أثناء المعالجة (RegionBusy) للتأكد من الإلغاء النظيف. جرّب زوجاً بلا حزمة مثبتة: تظهر رسالة الحزمة وزر Get language pack، وتختفي الرسالة وتعود البطاقة عند اختيار زوج صالح/تغيير اللغة.
5. جرّب Live Box من بطاقة الاختيار ثم من شريط Full Screen: بعد سحب منطقة صغيرة يفتح الصندوق الحي، وEsc/النقر الأيمن أثناء السحب يلغي دون فتحه. جرّب التبديل بين Full Screen وLive Box أثناء وجود ترجمة Full Screen جارية ثم ألغِ التحديد: يجب ألا تتضارب الحالات أو تبقى حالة «Translating…» عالقة.
6. ضع الصندوق الحي فوق فقرة إنجليزية طويلة تلتف على عدة أسطر: يجب أن تظهر الترجمة العربية للفقرة مترابطة (فقرات مجموعة عبر `GroupIntoParagraphs`، لا كل سطر OCR وحده) وبلا أثر للصندوق نفسه أو لنص ترجمته داخلها (لا التقاط ذاتي ولا حلقة). تأكد من عدم وجود رعشة/وميض دائم في الصندوق أثناء ترك محتواه ثابتاً، وأن الصندوق ليس أبيض معتمًا ولا يعلّق (الالتقاط عبر `WDA_EXCLUDEFROMCAPTURE` على نافذة غير طبقية معتمة مع خلفية التقاط داخلية تحت تظليل شبه شفاف، بلا إخفاء/إظهار دوري ولا Acrylic).
7. حدد مستطيلاً صغيراً جداً لإنشاء الصندوق الحي (مثلاً حول كلمة واحدة): يجب أن يظهر الصندوق بحد أدنى مريح 220×96 DIP يبقى داخل الشاشة، وأن تظهر الترجمة داخله مباشرة دون الحاجة لتكبير الصندوق يدوياً. اترك الصندوق فوق نص ثابت دون تحريك: يجب أن تستقر الترجمة ولا تُعاد القراءة/الترجمة بعد الاستقرار (راقب المعالج/الحالة: Live بلا Reading/Translating متكرر). حرّك الصندوق من شريطه إلى فقرة أخرى أو غيّر حجمه من المقبض: تتحدث الترجمة خلال ~1 ثانية. غيّر المحتوى تحت الصندوق (تمرير/تبديل نافذة/فيديو): تتحدث عند تغيّر فعلي فقط. ضع الصندوق فوق خلفية فارغة: يظهر «No text» ويُفرَّغ النص، ثم يعود النص عند إعادة وضعه فوق فقرة.
8. تأكد أن الصندوق الحي وبطاقة النتيجة لا يسرقان التركيز ولا يحجبان استخدام بقية الشاشة، وأن الصندوق يبدو شبه شفاف (خلفية الالتقاط الداخلية تحت التظليل) وليس أبيض معتمًا ولا يعلّق، ويبقى فوق النوافذ الأخرى، وأن بطاقة النتيجة تظهر باتجاه RTL/LTR صحيح حسب لغة الهدف، في الثيمين والوضعين الفاتح والداكن وعلى DPI مختلف.

**النتيجة المتوقعة:** Translate Screen لا تقرأ شيئاً قبل اختيار الوضع، والخيارات الثلاثة تعمل، وSelect Region يترجم المنطقة المحددة فقط ببطاقة بسيطة قابلة للنسخ والتحريك والإغلاق، والصندوق الحي يترجم الفقرات بدقة أكبر دون التقاط نفسه ولا رعشة ولا بياض/تعليق، ويظهر نصه حتى عند تحديد مستطيل صغير، ولا يعيد القراءة/الترجمة إلا عند الحركة أو تغيّر المحتوى تحته.

**الفشل:** بدء OCR/الترجمة فور فتح Translate Screen أو بقاء البطاقة فوق النتائج، اختفاء ترجمة الصندوق عند تحديد مستطيل صغير أو خروج الصندوق عن الشاشة، ظهور رعشة/وميض دائم في الصندوق، ظهور الصندوق أبيض معتمًا أو تعليق/تجمده، التقاط الصندوق لنفسه أو ظهور ترجمته داخل نصه، إعادة ترجمة مستمرة على نص ثابت أو عدم التحديث عند الحركة/تغيّر المحتوى، سرقة التركيز/حجب بقية الشاشة، عدم إغلاق بطاقة النتيجة أو عدم انعكاس اتجاهها، أو ظهور ترجمة من خارج المنطقة المحددة.

---

### T-50 — فحص الإملاء دون إنترنت في العجلة السريعة: اللغات والاقتراحات والإجراءات وتنزيل القواميس واستيرادها (2026-12-17)

**الغرض:** التحقق الحي من أن أداة Spell Check تعمل دون إنترنت على نص عربي وإنجليزي مختلط، وتُظهر الكلمات المشبوهة مع اقتراحات مرتّبة وتستبدل يدوياً فقط مع حفظ التنسيق، وأن لغات manifests الإضافية تُنزَّل وتُستورد وتُدار من داخل التطبيق دون المساس بقاموسي العربية والإنجليزية المضمّنين.

**الخطوات:**

1. افتح العجلة السريعة وتأكد من ظهور الأداة الثالثة عشرة بأيقونة ✓، وأن التأشير عليها يُظهر اسم **Spell Check** في كبسولة المنتصف، ثم افتحها. تأكد من ظهور مربعي **Arabic** و**English (US)** مفعّلين افتراضياً، وأن فتح النافذة وحدها لا يحفظ أي إعداد.
2. اضغط **Check** على مربع فارغ: تظهر رسالة تدعوك للكتابة أو اللصق. اضغط **Clear** للتأكد من تفريغ النص والنتيجة والبطاقات.
3. الصق نصاً إنجليزياً فيه أخطاء متكررة وروابط وبريداً ومساراً وكلمة داخل `` `backticks` `` و`snake_case` و`getValue` و`version2`، مثل: `Helo wrld, teh adress is home.` ثم سطر ثانٍ فيه `wrld` داخل الشفرة أو رابط. اضغط **Check** أو **Ctrl+Enter**: يظهر عدد الأخطاء (4 possible typos مثلاً) وبطاقة لكل كلمة مشبوهة مع حتى 5 اقتراحات، ولا تظهر الروابط والبريد والمسار والرموز والأرقام والشفرة وكلمات camelCase كأخطاء.
4. انقر اقتراح **Hello** في بطاقة `Helo`: يتغير ذلك الموضع وحده إلى Hello وتبقى المسافات وعلامات الترقيم وفواصل الأسطر وحالة الأحرف، وتصبح البطاقات المتبقية 3. جرّب **Replace All** على خطأ آخر متكرر: يستبدل جميع المواضع خارج الشفرة/الروابط بأفضل اقتراح ويُعيد الفحص تلقائياً فتُضبط البطاقات.
5. جرّب **Ignore** على كلمة: تختفي من القائمة للجلسة دون تغيير النص. جرّب **Add to User Dictionary** على كلمة صحيحة غير موجودة في القاموس: تُقبل لاحقاً ولا تظهر كخطأ، ثم جرّب كتابة خطأ قريب منها للتأكد من ظهورها ضمن الاقتراحات. جرّب **Copy Result** ولصق النص في محرر خارجي للتأكد من مطابقته للمربع.
6. الصق نصاً مختلطاً مثل `Helo الكتااب hello`: تظهر بطاقة `الكتااب` بقاموس **Arabic** واقتراح **الكتاب**، وبطاقة `Helo` بقاموس **English (US)**، وانقر الاقتراح العربي ليتغير الموضع وحده ويبقى النص الإنجليزي سليماً.
7. ألغِ تفعيل مربعي اللغتين من أعلى النافذة ثم اضغط **Check**: تظهر رسالة لتفعيل لغة واحدة على الأقل. أعد التفعيل، وافتح **Settings ← Tools**: تأكد من خيار **Spell Check** في أدوات العجلة السريعة ومن قسم **Spell check** فيه مربعا اللغات المثبّتة وزر **Manage Dictionaries…**، وأن تغيير التفعيل من أي نافذة ينعكس في الأخرى فوراً.
8. اضغط **Dictionaries…**: تظهر قائمة القاموسين المضمّنين (Arabic وEnglish (US)) مع الحجم والترخيص وعلامة **Bundled** وبلا زر حذف، ثم 23 حزمة قابلة للتنزيل بحجمها وترخيصها. نزّل حزمة صغيرة مثل **Persian (Iran)** وراقب شريط التقدم والنسبة وحالة التحقق، ثم تأكد من ظهورها كمثبّتة ومفعّلة تلقائياً وفحص كلمة فارسية مثل `سلاام` لاقتراح `سلام`. ابدأ تنزيل حزمة أخرى واضغط **Cancel** أثناء التنزيل: يتوقف التنزيل دون ترك حزمة نصف مثبّتة. احذف الحزمة المنزَّلة: يظهر تأكيد، ثم تختفي وتُعطَّل لغتها وتعود القائمة.
9. جرّب **Import .aff / .dic…** بزوج Hunspell محلي (مثل en-GB): اختر أحد الملفين فيُلتقط شريكه تلقائياً، ويظهر القاموس المستورد باسم مقروء ومفعّلاً، ثم افحص كلمة تخصه واقتراحاتها، ثم احذفه بتأكيد. تأكد من رسائل الخطأ عند اختيار زوج ناقص أو غير صالح.
10. أعد تشغيل التطبيق وأنت دون إنترنت (أو اقطع الشبكة): يجب أن يبقى القاموسان المضمّنان والحزم المثبّتة/المستوردة تعمل، وأن يبقى **Spell Check** مفعّلاً في العجلة. جرّب **Restore Defaults** في Settings ← General: يعود `SpellCheckLanguages` إلى العربية والإنجليزية.

**النتيجة المتوقعة:** الفحص يعمل محلياً بلا إنترنت على العربية والإنجليزية وغيرها من الحزم المثبّتة، والاقتراحات مرتّبة ومحدودة بخمسة، والاستبدال يدوي يحفظ التنسيق ويتخطى الروابط والشفرة، والتنزيل والاستيراد والحذف والتفعيل تعمل من الواجهة وتُحفظ في ملف الإعدادات دون المساس بالقاموسين المضمّنين.

**الفشل:** ظهور خطأ في كلمات صحيحة أو اعتبار رابط/بريد/شفرة/رقم خطأً، استبدال تلقائي دون نقر، إتلاف المسافات أو الترميز العربي أو حالة الأحرف، اقتراحات غير عربية لنص عربي أو العكس، عدم ظهور القاموس المنزَّل/المستورد بعد التنزيل/الاستيراد، بقاء ملفات جزئية بعد الإلغاء أو إمكانية حذف قاموس مضمّن، أو حاجة الأداة للإنترنت بعد التثبيت.

---

### T-51 — النسخ الاحتياطي الشامل والاستعادة والنسخ التلقائي (2026-12-18)

**الغرض:** التحقق الحي من إنشاء نسخة احتياطية شاملة لكل بيانات Adawat (الإعدادات والملاحظات والحافظة والصور والموسيقى والشبكة والاختصارات والمعاينة والعربة وقواميس الإملاء وكلمات المستخدم، مع خيار تضمين نماذج الترجمة)، ومن استعادة آمنة تتحقق من كل ملف قبل لمس البيانات وتُبقي نسخة أمان وتُعيد تشغيل Adawat، ومن النسخ التلقائي الدوري والتقليم.

**الخطوات:**

1. افتح **Settings ← Backup** (آخر صفحة في القائمة): تظهر ملخصات الفئات الثلاث بأحجامها وأعداد ملفاتها (Settings, notes, clipboard and app data / Spell-check dictionaries and user words / Translation models) وحالة تضمين النماذج، ومربع **Include downloaded translation models** مفعّلاً افتراضياً، وزرّا **Create Backup…** و**Open Backups Folder**، وقسم **Restore**، وقسم **Automatic backups** مع مسار `Documents\Adawat Backups`. تأكد أن فتح الصفحة وحده لا يغيّر `settings.json`.
2. اضغط **Create Backup…** واحفظ إلى مسار تجريبي (مثلاً على سطح المكتب باسم `test-backup.zip`): يظهر شريط تقدّم ونسبة ثم رسالة نجاح بالحجم وعدد الملفات والمسار. افتح الأرشيف بمستكشف ZIP وتأكد من وجود `manifest.json` و`data\appdata\...` (settings.json، notes.json، clipboard.json، clipboard_images، shortcuts.json، preview-tabs.json، practice…) و`data\spellcheck\...` و`data\translation-models\...` عند التضمين، وغياب `adawat.log` و`WebView2` و`debug-drag` و`Backups` وملفات `*.tmp` و`.downloads` و`*.part`.
3. غيّر بعض البيانات بعد النسخة: بدّل الثيم أو بعض الإعدادات، أضف ملاحظة وحافظة جديدة، أضف كلمة لقائمة كلمات المستخدم في Spell Check، وحاول إضافة/حذف ملف داخل `%LOCALAPPDATA%\Adawat\SpellCheck` أو `Models`. ثم اضغط **Restore Backup…** واختر الأرشيف: يظهر تأكيد بتاريخ النسخة وحجمها والفئات ومحتواها، وعند الموافقة تظهر حالة إنشاء نسخة أمان ثم التحقق ثم التطبيق، ثم رسالة نجاح ومسار نسخة الأمان، ويُعاد تشغيل Adawat تلقائياً خلال ثوانٍ.
4. بعد إعادة التشغيل تحقق من عودة الإعدادات والملاحظات والحافظة والصور والاختصارات والموسيقى (أو اختفاء ما أُضيف بعد النسخة)، وعودة قاموس المستخدم/الكلمات والقاموس المثبّت، وعودة ملفات النماذج عند تضمينها؛ يجب أن تبقى `adawat.log` و`WebView2` و`.downloads` كما هي دون مسح. افتح **Open Backups Folder** وتأكد من وجود `pre-restore-YYYYMMDD-HHMMSS.zip` يضم الحالة التي كانت قبل الاستعادة.
5. أعد التجربة مع إلغاء تحديد **Include downloaded translation models**: يجب أن يصغر الأرشيف ولا يحتوي `data\translation-models`، وأن يظهر ملخص النماذج «not included». استعد هذه النسخة وتأكد من بقاء نماذج الترجمة الحالية كما هي دون تغيير.
6. اختبر الرفض الآمن: غيّر بايتاً داخل نسخة ZIP فيُظهر الاستعادة رسالة تلف/عدم تطابق البصمة، أو اختر ملفاً ليس نسخة Adawat / ZIP عادياً / نسخة معدّلة يدوياً؛ يجب رفض الاستعادة برسالة واضحة وبقاء البيانات الحالية دون تغيير (ودون إنشاء نسخة أمان). تأكد من عدم وجود ملفات مؤقتة متبقية.
7. فعّل **Back up automatically** واختر **Daily** ثم **Weekly** ثم **Monthly** و**Keep** (3/5/10/20): بعد التفعيل يبدأ أول نسخ تلقائي خلال ثوانٍ (ثم يُفحص كل ساعة) وتظهر الحالة «Last automatic backup: …» ويُنشأ `Adawat-auto-YYYYMMDD-HHMMSS.zip` في `Documents\Adawat Backups`. أنشئ عدة نسخ تلقائية قديمة (أو انسخ أسماء بأوقات أقدم) وتأكد من حذف الأقدم فوق حد Keep وبقاء الأحدث وعدم مسّ النسخ اليدوية ونسخ `pre-restore`. أوقف الخيار وتأكد من توقف النسخ التلقائي.
8. أغلق Settings وأعد فتحها وتأكد من حفظ الخيارات وآخر وقت نسخ تلقائي. جرّب **Restore Defaults** من General: يعود Backup إلى تضمين النماذج مفعّلاً، والنسخ التلقائي متوقفاً، والتكرار أسبوعياً، والاحتفاظ 5، ووقت آخر نسخ فارغاً. كرر الإنشاء/الاستعادة بمسار يحتوي مسافات واسم ملف عربي، وتأكد من نظافة الإغلاق وإعادة التشغيل وبقاء العمل دون إنترنت.

**النتيجة المتوقعة:** نسخة ZIP واحدة شاملة تنظّف السجلات والكاشات، واستعادة تتحقق من SHA-256 والحجم لكل ملف قبل لمس البيانات وتحفظ نسخة أمان وتستبدل فقط الفئات الموجودة في الأرشيف مع إبقاء النماذج عند غيابها، وإعادة تشغيل تلقائية، ونسخ تلقائي دوري يحترم التكرار وحد الاحتفاظ دون المساس بالنسخ اليدوية.

**الفشل:** خروج خطأ في نسخ بيانات موجودة أو تضمين السجلات/WebView2/الملفات الجزئية، نجاح استعادة ملف تالف أو تغيير البيانات عند فشل التحقق، عدم إنشاء نسخة أمان أو عدم إعادة التشغيل، استبدال النماذج عند استعادة نسخة لا تحتويها، بقاء ملفات أُضيفت بعد النسخة أو ذهاب ملفات الإعدادات عند إعادة التشغيل، عدم تشغيل النسخ التلقائي عند التفعيل أو عدم حذف الأقدم فوق حد Keep أو مسّ النسخ اليدوية، أو عدم حفظ الخيارات بعد إعادة الفتح.

---

### T-52 — إصلاح عرض سرعة الرفع، وقائمة البرامج المتصلة بالإنترنت وحجبها وفك حجبها (2026-12-18)

**الغرض:** التحقق الحي من أن سرعة/إجمالي الرفع تُقرأ وتُعرض صحيحة في شريط المهام ونافذة استهلاك الشبكة بعد إصلاح بنية `MIB_IF_ROW2`، ومن أن نافذة **Network Programs** تعدّد البرامج المتصلة فعلياً وتتيح حجب إنترنت برنامج وفك حجبه عبر Windows Firewall بموافقة المدير، مع بقاء الإعدادات والبيانات الحية سليمة.

**الخطوات:**

1. بعد النشر، افتح شريط المهام (كبسولة الشبكة) ونافذة **Network Usage**: لاحظ سرعة الرفع والتنزيل أثناء تنزيل ملف كبير أو رفعه (أو تشغيل مكالمة فيديو). يجب أن يظهر الرفع بالبايت/ثانية بفارق معقول عن التنزيل، لا أن يظهر كرقم صغير جداً ثابت يعبّر عن عدد الحزم؛ تحقق من أن سهم التنزيل ↓ بجانب قيمة التنزيل وسهم الرفع ↑ بجانب قيمة الرفع، وأن سطور التلميح `Download`/`Upload` ومجاميع «Today» في نافذة الشبكة تزداد بمقادير متناسبة مع بيانات حقيقية.
2. افتح **Network Programs** من قائمة Tray (عنصر «Network Programs») أو من زر **Network Programs** في تذييل نافذة Network Usage: تظهر نافذة بعنوان **Network Programs** وملخص بعدد البرامج والاتصالات والمحجوب وسطر «Updated HH:mm:ss · refreshes every 2 seconds». تأكد من ظهور المتصفحات/البرامج التي تتصل فعلياً (مثل chrome.exe/brave.exe/Telegram) مع مسارها وPIDs وعدّاد TCP/UDP وأمثلة من العناوين البعيدة، ومن عدم ظهور اتصالات loopback (`127.0.0.1`/`::1`) أو `TimeWait`.
3. اكتب في مربع التصفية جزءاً من اسم برنامج أو PID أو منفذ أو عنوان IP: تنحصر الصفوف فوراً مع بقاء الملخص صحيحاً، ومسح النص يعيد كل الصفوف. غيّر نشاط الشبكة (افتح صفحة أو شغّل اتصالاً جديداً) وتأكد من تحديث القائمة تلقائياً كل ثانيتين دون قفز التمرير إلى الأعلى.
4. اختر برنامجاً غير حساس (مثل متصفح أو تطبيق تستطيع إغلاقه/إعادة فتحه) واضغط **Block Internet**: يظهر تأكيد يوضح مسار التنفيذ وأن القاعدة صادرة وكل الملفات الشخصية وأن كل نسخ البرنامج ستفقد الإنترنت، ثم تظهر نافذة UAC. اضغط **Yes**: تعمل العملية بضع ثوانٍ ثم تظهر رسالة نجاح وشارة **Blocked** حمراء على البرنامج ويزداد عدّاد المحجوب في الملخص. اقفل البرنامج أو أعد فتح الموقع أو نفّذ اتصالاً جديداً من ذلك البرنامج وتأكد من فشل اتصالاته بالإنترنت (مع بقاء وصوله المحلي إن وُجد)، وتحقق من وجود قاعدة باسم `Adawat Block - ...` في Windows Defender Firewall ← Advanced settings ← Outbound Rules.
5. اضغط **Unblock** على البرنامج نفسه وأكّد؛ تختفي شارة Blocked ويقل عدّاد المحجوب، وتُزال قاعدة Adawat من قائمة Outbound Rules، ويعود البرنامج للاتصال بالإنترنت بعد إعادة محاولته (قد يحتاج إعادة فتح البرنامج أو انتظار ثوانٍ). إن كان البرنامج المحجوب قد أُغلق، أعد فتح **Network Programs**: يجب أن يبقى ظاهراً بشارة Blocked (No current connections) وإمكانية الضغط على **Unblock**.
6. اضغط **Block Internet** على برنامج ثم اضغط **No** أو **Cancel** في نافذة UAC: يجب ألا تتغير القائمة ولا تُضاف أي قاعدة، وتظهر رسالة واضحة (مثل «Administrator approval was cancelled.») دون تعليق الأزرار. جرّب أيضاً برنامجاً محمياً بلا مسار معروض: يظهر «Unavailable» بلا زر حجب. وحاول حجب مضيف نظامي مثل `svchost.exe`: يجب أن يظهر تحذير إضافي في رسالة التأكيد؛ اضغط No للتراجع.
7. أغلق النافذة وأعد فتحها، ثم افتح Settings وتأكد من عدم تغيّر الإعدادات. أغلق التطبيق وأعد تشغيله: يجب أن تبقى قاعدة البرنامج المحجوب (إن لم تفك حجبها) مطبقة في جدار الحماية وتظهر كنشاط محجوب عند الحاجة، وأن يبدأ عدّاد الرفع الجديد صحيحاً بينما تبقى المجاميع التاريخية القديمة في `network.json` كما هي دون إصلاح رجعي. أخيراً ألغِ أي حجب تجريبي من النافذة وتأكد من عودة الاتصال.

**النتيجة المتوقعة:** يعرض شريط المهام ونافذة الشبكة سرعة الرفع بالبايت/ثانية بشكل صحيح في الاتجاه الصحيح؛ وتعرض Network Programs برامج TCP/UDP المتصلة حالياً مع تحديث وتصفية سليمين؛ ويعمل الحجب/فك الحجب لكل مسار تنفيذي عبر قاعدة Adawat صادرة في Windows Firewall مع موافقة UAC، ويُرفض/يُلغى بأمان دون تعديل عند الإلغاء، وتبقى حالة الحجب بعد إغلاق البرنامج أو إعادة تشغيل Adawat.

**الفشل:** استمرار ظهور الرفع كعدد حزم/رقم صغير غير متناسب مع الإرسال الفعلي، انعكاس أسهم أو تسميات الرفع والتنزيل، ظهور loopback أو اتصالات منتهية، عدم تحديث القائمة أو عدم عمل التصفية، فشل إضافة/إزالة قاعدة Adawat بعد الموافقة على UAC، استمرار اتصال البرنامج المحجوب بالإنترنت أو انقطاع برنامج آخر بلا سبب، حذف قواعد جدار حماية ليست من Adawat، بقاء النافذة معلقة أو الأزرار معطّلة بعد إلغاء UAC، أو تغيّر إعدادات/بيانات حية من دون طلب المستخدم.

---

### T-53 — المساعد المرتفع الدائم، مفتاح الحجب العام، حجب كل الاتصالات، وأيقونات البرامج (2026-12-18)

**الغرض:** التحقق الحي من طلب Administrator مرة واحدة عند بدء Adawat ومن عمل الحجب/فك الحجب/التعطيل/التفعيل/الحجب الشامل عبر المساعد الدائم بلا طلبات UAC متكررة، ومن ظهور أيقونات البرامج ومفتاح **Blocking** العام وزر **Block all connections** وتراجعه الآمن، مع بقاء القواعد في Windows Firewall بعد الخروج وبقاء البيانات الحية سليمة.

**الخطوات:**

1. شغّل Adawat بالنسخة الجديدة: يجب أن تظهر نافذة UAC مرة واحدة عند بدء التشغيل (لبدء المساعد المرتفع `--firewall-helper-server`). اضغط **Yes**. افتح **Network Programs** من قائمة Tray أو من نافذة **Network Usage**: يجب أن يظهر سطر الإدارة بنقطة خضراء ونص «Administrator ready — firewall changes apply immediately without more prompts.» بدون زر Grant access. أغلق نافذة Network Programs وأعد فتحها: لا يظهر UAC جديد.
2. أعد تشغيل Adawat واضغط **No** في نافذة UAC عند البدء: يجب أن يعمل التطبيق عادياً ويظهر في Network Programs سطر أحمر يوضح «Administrator approval was cancelled.» مع زر **Grant access** فعّال. اضغط **Grant access** ووافق على UAC مرة واحدة: يتحول السطر إلى «Administrator ready…» ويختفي الزر. جرّب إلغاء UAC مرة ثانية للتأكد من ظهور الرسالة وبقاء الواجهة غير معلّقة.
3. تأكد من ظهور أيقونات البرامج الحقيقية بجانب أسماء التنفيذيات المعروفة (Brave/Chrome/OneDrive/GitHubDesktop/OpenCode…) بدل الرموز العامة، وبقاء أيقونة رمزية للمسارات المحمية/غير المتاحة. تأكد من أن البحث بالاسم/PID/العنوان/المنفذ يعمل وأن التحديث كل ثانيتين لا يقفز بالتمرير.
4. اختر برنامجاً غير حساس (متصفحاً أو تطبيقاً يمكنك إعادة فتحه) واضغط **Block Internet** ثم وافق في رسالة التأكيد: يجب ألا يظهر UAC جديد، وتظهر رسالة نجاح وشارة **Blocked** حمراء على الصف ويتغيرchip إلى «Blocking active · N» مع تشغيل مفتاح **Blocking**. افتح Windows Defender Firewall ← Advanced settings: يجب وجود قاعدتين لمسار التنفيذ نفسه باسم يبدأ بـ`Adawat Block - `، إحداهما **Outbound** والأخرى **Inbound**، مفعّلتان لكل الملفات الشخصية. حاول استخدام البرنامج للاتصال بالإنترنت (أو أعد فتحه): يجب أن تفشل اتصالاته الجديدة وأن تنقطع اتصالاته القائمة خلال ثوانٍ (إعادة ضبط IPv4 TCP).
5. كرر الخطوة 4 لبرنامج ثانٍ (مثلاً متصفح آخر أو تطبيق آخر) للتأكد من أن العدد صار 2 وأن لكل برنامج قاعدتيه. بدّل مفتاح **Blocking** إلى الإيقاف: يجب أن يتغير المؤشر إلى «Blocking paused · 2» وتظهر شارات **Paused** على الصفين، مع بقاء القواعد الأربع ظاهرة في Windows Firewall لكن بحالة **Disabled**. تحقق من عودة اتصال البرنامجين بعد إعادة محاولة الاتصال. أعد تشغيل المفتاح: تعود القواعد مفعّلة والبرنامجان محجوبين بلا أي طلب UAC.
6. أثناء إيقاف مفتاح **Blocking** (مع وجود برنامجين محجوبين)، احجب برنامجاً ثالثاً: يجب أن يُضاف كـ«Paused» مع رسالة توضح أنه سيُطبق عند استئناف الحجب، وبقاء المفتاح متوقفاً. أعد تشغيل المفتاح لتفعيل البرامج الثلاثة معاً. تحقق من أن إلغاء حجب أحدها يزيل قاعدتيه فقط ويترك قواعد الآخرين سليمة.
7. اضغط **Block all connections** (الزر الأحمر) ووافق في رسالة التأكيد الشديدة: يجب ألا يظهر UAC جديد، وتظهر لافتة تحذير «All network connections are blocked» مع زر **Allow all connections**، ويختفي زر الحجب العام، وتتعطل مفاتيح/أزرار الحجب الفردي، وتصبح جميع الاتصالات بالإنترنت متوقفة (المتصفحات والتطبيقات والخدمات). تحقق من وجود قاعدتين عامتين في Windows Firewall باسم `Adawat Block All - Outbound` و`Adawat Block All - Inbound` مفعّلتين لكل البرامج، ومن بقاء قواعد البرامج المحجوبة كما هي.
8. اضغط **Allow all connections**: يجب أن تختفي اللافتة والقاعدتان العامتان فقط، وتعود جميع الاتصالات بالإنترنت فوراً، ويبقى البرنامج/البرامج المحجوبة سابقاً محجوبة (شارة Blocked) ومفتاح Blocking مفعّلاً، بينما تعود البرامج غير المحجوبة للاتصال. أعد فتح Network Programs وتأكد من عدم بقاء أي أثر لقواعد `Adawat Block All`.
9. أغلق البرنامج المحجوب ثم افتح Network Programs مرة أخرى: يجب أن يبقى صفه ظاهراً بشارة Blocked (No current connections) مع زر **Unblock** فعّال. اضغط **Unblock**: تُزال قاعدتاه الصادرة والواردة ويعود للاتصال. أغلق Adawat من Tray وتأكد من عدم بقاء أي عملية `Adawat.exe --firewall-helper-server` أو أنبوب `Adawat.Firewall.v1.*` بعد ثوانٍ؛ يجب أن تبقى قواعد البرامج المحجوبة (غير المفكوكة) مطبقة في جدار الحماية. أعد تشغيل Adawat: يظهر طلب UAC واحد جديد عند البدء، وتبقى حالة الحجب/التعطيل كما تركتها القواعد.

**النتيجة المتوقعة:** طلب UAC واحد عند بدء التطبيق يكفي لجلسة كاملة؛ جميع إجراءات الحجب/فك الحجب/التعطيل/التفعيل/الحجب العام تُنفَّذ بلا طلبات UAC جديدة وتتحقق من حالة Windows Firewall الفعلية؛ لكل برنامج محجوب قاعدتا Outbound وInbound، وتُقطع اتصالات IPv4 TCP القائمة؛ مفتاح **Blocking** يعطّل/يعيد تفعيل كل البرامج المحجوبة مع إبقاء القواعد؛ **Block all connections** يحجب كل الاتصالات بقواعد عامة مستقلة ويُزال بأمان عبر **Allow all connections** دون المساس بقواعد البرامج؛ الأيقونات الحقيقية تظهر في الصفوف؛ وعند الخروج يُغلق المساعد وتُترك القواعد المطبقة.

**الفشل:** تكرار UAC عند كل حجب/فك حجب/تعطيل/تفعيل، أو عدم ظهور زر Grant access/رسالة واضحة بعد إلغاء UAC، أو تعليق الواجهة/الأزرار أثناء انتظار الموافقة؛ عدم ظهور أيقونات البرامج؛ فشل إضافة/إزالة إحدى القاعدتين أو بقاء قاعدة يتيمة بعد فك الحجب؛ استمرار البرنامج المحجوب بالاتصال أو استمرار اتصالاته المفتوحة بعد الحجب؛ عدم إيقاف القواعد (بقاء البرنامج محجوباً) أو عدم إعادة تفعيلها عند تبديل مفتاح Blocking؛ حجب بعض البرامج فقط أو عدم حجب الخدمات عند Block all connections؛ عدم عودة الإنترنت بعد Allow all connections أو فقدان قواعد البرامج المحجوبة؛ بقاء المساعد المرتفع يعمل بعد إغلاق Adawat؛ تغيّر إعدادات أو بيانات حية من دون طلب المستخدم.

---

### T-54 — ثبات نافذة Network Programs، غياب البحث، والتشغيل كمسؤول (2026-12-18)

**الغرض:** التأكد من أن نافذة Network Programs تبقى بحجمها وموضعها داخل الشاشة عند امتلاء القائمة، وأن مربع البحث أُزيل، وأن تشغيل Adawat كمسؤول أثناء عمل نسخة عادية يستلم التشغيل بدلاً من الخروج الصامت، مع تشخيص سبب فشل بدء المساعد إن حدث.

**الخطوات:**

1. شغّل Adawat عادياً ثم افتح **Network Programs** من قائمة Tray: يجب أن تظهر النافذة في منتصف الشاشة بارتفاع ثابت من أول لحظة، ولا يتغير ارتفاعها أو موضعها عندما تكتمل قراءة البرامج (بعد ثانيتين) ولا عند تحديث القائمة كل ثانيتين؛ يجب أن تبقى أزرار **Refresh** و**Close** ظاهرة أسفل الشاشة، وتُمرَّر قائمة البرامج داخل النافذة إذا تجاوزت ارتفاعها.
2. تأكد من عدم وجود مربع بحث أو أيقونة بحث في شريط الأدوات؛ يبقى فقط مفتاح **Blocking** وزر **Block all connections** (أو لافتة **Allow all connections** عند الحجب العام).
3. افتح قائمة Tray وتأكد من ظهور **Restart as administrator** (عندما لا يكون التطبيق مرتفعاً). اضغطه ووافق على رسالة التأكيد ثم UAC: يجب أن تُغلق النسخة الحالية وتفتح نسخة جديدة مرتفعة خلال ثوانٍ، وتختفي **Network Programs** من شريط الإدارة زر **Grant access** (لأن التطبيق نفسه أصبح مرتفعاً).
4. أعد تشغيل Adawat كنسخة عادية ثم اضغط بزر الفأرة الأيمن على `Adawat.exe` واختر **Run as administrator** بينما النسخة العادية تعمل: يجب أن تظهر رسالة «Adawat is already running. Close it and restart as administrator?»؛ اضغط **Yes** ثم تنتظر حتى تُغلق النسخة العادية وتستلم النسخة المرتفعة التشغيل. جرّب **No** مرة أخرى: يجب أن تبقى النسخة العادية كما هي وتغلق النسخة المرتفعة الفاشلة بلا تغيير.
5. عند بدء Adawat عادياً ورؤية طلب UAC الخاص بالمساعد: اضغط **Yes** ثم افتح **Network Programs** وتأكد من ظهور «Administrator ready…» بلا زر Grant access. إن لم يظهر الطلب أو فشل الاتصال، افتح `%APPDATA%\Adawat\adawat.log` وابحث عن سطور `firewall:` لمعرفة هل أُلغي الطلب أو فشل بدء العملية أو انتهت المهلة، وأرسل آخر هذه السطور عند الإبلاغ عن المشكلة.
6. في **Network Programs** جرّب حجب برنامج غير حساس ثم فك الحجب للتأكد من أن التغييرات تعمل بلا طلبات UAC إضافية، ولاحظ أن النافذة لا تتوسع ولا يختفي أسفلها.

**النتيجة المتوقعة:** نافذة Network Programs ثابتة الحجم والموضع وقابلة للتمرير، بلا مربع بحث؛ **Run as administrator** و**Restart as administrator** يعملان أثناء وجود نسخة عادية بعد تأكيد واضح؛ وسجلات `firewall:` في `adawat.log` توضح مسار بدء المساعد المرتفع.

**الفشل:** استمرار توسع النافذة أو خروجها أسفل الشاشة عند ظهور البرامج، عودة مربع البحث، خروج النسخة المرتفعة بصمت أثناء عمل نسخة عادية، عدم ظهور رسالة التأكيد أو عدم استلام النسخة المرتفعة بعد Yes، عدم وجود أي سطور `firewall:` عند فشل المساعد، أو تعديل البيانات الحية أثناء الاختبار.

---

## 5.1 تحققات المرحلة 1 الساكنة

| # | التحقق | الطريقة | النتيجة |
|---|---|---|---|
| S-15 | وجود حالة إغلاق موحدة | قراءة `WindowLifecycle.cs` | ✅ `Track`/`IsClosingOrClosed`/`CloseOnce`/`CanAutoClose` |
| S-16 | مسارات `Deactivated` | بحث `Deactivated +=` | ✅ 6 معالجات، كلها محصّنة (`CloseOnce` أو `CanAutoClose`) |
| S-17 | `Show` المكرر في العجلة | قراءة `WheelWindow.Show` و`QuickWheelWindow.ShowWheel` | ✅ `EnsureHandle → Place → Draw → Show` مرة واحدة |
| S-18 | إعادة الفتح الفوري | بحث `Close();` + `ToolWindows.Open`/`Present` | ✅ الإعدادات والضغط والإطار تعيد الفتح بعد `Closed` |
| S-19 | العمليات غير المتزامنة | قراءة `Runner.Run` و`Hud` و`Floats` | ✅ لا تحديث بعد بدء خروج التطبيق أو إغلاق النافذة |

**ملاحظة:** هذه تحققات قراءة كود فقط؛ لا تُعد دليلاً على نجاح تشغيلي.

---

## 6. قالب تسجيل النتائج

```
Test: T-0X
OS: Windows 10/11 build ...
DPI: ...
النتيجة: PASS / FAIL
الوصف:
لقطة/سجل:
ملاحظات:
```

---

## 7. الحالة

| الاختبار | الحالة |
|---|---|
| S-01 … S-14 | ✅ مكتملة (ساكنة، المرحلة 0) |
| S-15 … S-19 | ✅ مكتملة (ساكنة، المرحلة 1) |
| S-20 … S-25 | ✅ مكتملة (ساكنة، المرحلة 3) |
| S-26 … S-34 | ✅ مكتملة (ساكنة، دفعة إصلاحات ما بعد البناء) |
| S-35 … S-44 | ✅ مكتملة (ساكنة، دفعة القوائم والزوايا الحيّة) |
| S-45 … S-55 | ✅ مكتملة (ساكنة، المرحلة 4: العارض المنسّق) |
| S-56 … S-89 | ✅ مكتملة (ساكنة، الدفعات A–E + تحديث 2026-11-26 + متابعة التفاعل) |
| S-90 … S-98 | ✅ مكتملة (ساكنة وبناء، المرحلة 8 وقارئ النصوص الافتراضي، 2026-12-03) |
| S-99 … S-102 | ✅ مكتملة (ساكنة وبناء، تسمية Float وقوائم السياق، 2026-12-04) |
| T-01، T-02 (D-01/D-02/A-04) | ✅ تحقق المستخدم 2026-11-17 |
| T-10 (الثيمان) | ⏳ بانتظار بناء واختبار المستخدم |
| T-11 (إصلاحات ما بعد البناء) | ⏳ بانتظار بناء واختبار المستخدم |
| T-12 (القوائم/التحديد/الزوايا) | ⏳ بانتظار بناء واختبار المستخدم |
| T-13 (العارض المنسّق والسحب) | ⏳ بانتظار بناء واختبار المستخدم |
| T-14 (تجميد اللقطة) | ⏳ بانتظار بناء واختبار المستخدم |
| T-15 (استعادة المصغّر) | ⏳ بانتظار بناء واختبار المستخدم |
| T-16 (التبويبات من العجلتين) | ⏳ بانتظار بناء واختبار المستخدم |
| T-17 (PDF و256MB) | ⏳ بانتظار بناء واختبار المستخدم |
| T-18 (LaTeX الموسّع) | ⏳ بانتظار بناء واختبار المستخدم |
| T-19 (تحسينات PDF بعد الدفعة E) | ⏳ بانتظار بناء واختبار المستخدم |
| T-20 (تمرير PDF/زر Open واحد/نص وبحث PDF) | ⏳ بانتظار بناء واختبار المستخدم |
| T-21 (حافظة/مفكرة موحّدة، معاينة مؤقتة، بحث/تمرير FlowDocument) | ⏳ بانتظار بناء واختبار المستخدم |
| T-22 (تكافؤ المعاينة المبسطة وإزالة أزرار البطاقات وإضاءة النقر الأيمن) | ⏳ بانتظار بناء واختبار المستخدم |
| T-23 (كشف LaTeX/HTML في المعاينة المبسطة) | ⏳ بانتظار بناء واختبار المستخدم |
| T-24 (عدم تصغير القائمة وإزالة تضليل البطاقة السابقة) | 🟡 التصغير تحقق المستخدم 2026-11-26؛ تضليل البطاقة بانتظار تأكيد |
| T-25 (التصدير من قائمة السياق وأزرار حوار الحافظة) | ⏳ بانتظار بناء واختبار المستخدم |
| T-26 (تأكيد الحذف وخيارا الإعدادات) | ⏳ بانتظار بناء واختبار المستخدم |
| T-27 (أزرار حوارات الإضافة والتنقل بالأسهم) | ⏳ بانتظار بناء واختبار المستخدم |
| T-30 (تحميل النصوص الطويلة على دفعات) | ⏳ بانتظار بناء واختبار المستخدم |
| T-31 (نافذة استهلاك الشبكة) | ⏳ بانتظار تشغيل المستخدم للنسخة المنشورة |
| T-32 (النصوص الكبيرة في العارض والمعاينة) | ⏳ بانتظار تشغيل المستخدم للنسخة المنشورة |
| T-33 (تسمية Float وقوائم السياق) | ⏳ بانتظار تشغيل المستخدم للنسخة المنشورة |
| T-34 (مراقب السرعة داخل شريط المهام) | 🟡 أُنجز شريطه؛ أُلغيت أجزاء أيقونة الصينية واستُبدلت بـT-35 |
| T-35 (شريط الوحدات ومشغّل الموسيقى) | ⏳ بانتظار تشغيل المستخدم للنسخة المنشورة |
| T-36 (التخطيطات الثلاثة وSmart Focus Slot) | ⏳ بانتظار تشغيل المستخدم للنسخة المنشورة |
| T-37 (نافذة الحساسات العائمة) | ⏳ بانتظار تشغيل المستخدم للنسخة المنشورة |
| T-38 (إغلاق Adawat ينهي كل المهام والعمليات) | ⏳ بانتظار تحقق المستخدم بعد النشر |
| T-39 (ظهور النافذة العائمة فوق GTA 5 بوضع Borderless) | ⏳ بانتظار تحقق المستخدم بعد النشر |
| T-40 (حساس قراءة/كتابة القرص ومجموع كل الأقراص بالميجا في الشريط والنافذة العائمة) | ⏳ بانتظار تحقق المستخدم بعد النشر |
| T-41 (طبقة التوافق التلقائية لملء الشاشة الحصري وإزالتها) | ⏳ بانتظار تحقق المستخدم بعد النشر |
| T-42 (Smart Focus بالحساس الأساسي والتدوير الاختياري وتمرير الحساسات) | ⏳ بانتظار تحقق المستخدم بعد النشر |
| T-43 (تنبيهات العتبات أعلى الشاشة) | ⏳ بانتظار تحقق المستخدم بعد النشر |
| T-45 (قائمة قيم الحساسات السريعة من Tray) | ⏳ بانتظار تحقق المستخدم بعد النشر |
| T-46 (الترجمة دون إنترنت: الحزم والنافذة وترجمة الشاشة وأدوات العجلة/Tray) | ⏳ بانتظار تحقق المستخدم بعد النشر |
| T-47 (العجلة السريعة بأيقونات فقط مع حشوة متوازنة) | ⏳ بانتظار تحقق المستخدم بعد النشر |
| T-48 (صندوق الترجمة الحي واتجاه الناتج الكامل وأيقونات العجلة والنقر على الحساسات وقائمتها) | ⏳ بانتظار تحقق المستخدم بعد النشر |
| T-49 (شاشة Translate باختيار الوضع، ترجمة المنطقة المحددة، والصندوق الحي بلا التقاط ذاتي وتحديث عند الحركة/التغيّر فقط) | ⏳ بانتظار تحقق المستخدم بعد النشر |
| T-50 (فحص الإملاء دون إنترنت: اللغات والاقتراحات وReplace/Replace All/Ignore/Add to User Dictionary/Copy Result، تنزيل القواميس وإلغاء التنزيل والحذف والاستيراد) | ⏳ بانتظار تحقق المستخدم بعد النشر |
| T-51 (النسخ الاحتياطي الشامل: الإنشاء والتضمين والاستعادة والتحقق والتلف ونسخة الأمان وإعادة التشغيل، والنسخ التلقائي والتكرار والتقليم والاستعادة الافتراضية) | ⏳ بانتظار تحقق المستخدم بعد النشر |
| T-52 (إصلاح عرض الرفع في الشريط والنافذة، وقائمة Network Programs وتصفية البرامج المتصلة وتحديثها، وحجب/فك حجب برنامج عبر UAC وقاعدة Adawat وبقاؤها بعد إغلاق البرنامج/إعادة التشغيل وإلغاء UAC) | ⏳ بانتظار تحقق المستخدم بعد النشر |
| T-53 (المساعد المرتفع الدائم بطلب UAC واحد عند البدء، إلغاء UAC ثم Grant access، أيقونات البرامج، قواعد الحجب الصادرة والواردة وإعادة ضبط الاتصالات، مفتاح Blocking العام مع بقاء القواعد، Block all connections ثم Allow all connections، بقاء الحجب بعد إعادة التشغيل وإنهاء المساعد عند الخروج) | ⏳ بانتظار تحقق المستخدم بعد النشر |
| T-54 (ثبات حجم نافذة Network Programs وعدم خروجها أسفل الشاشة مع التمرير الداخلي، إزالة مربع البحث، نجاح Run as administrator أثناء عمل نسخة عادية بعد رسالة التأكيد، Restart as administrator من Tray، وسجلات firewall: في adawat.log عند بدء المساعد) | ⏳ بانتظار تحقق المستخدم بعد النشر |
| T-03 … T-06، T-08 | ⏳ اختبارات مراحل لاحقة |
| T-09 (WebView2) | ⛔ ملغى مع إلغاء محرك العرض |
| T-07 (Bluetooth) | ⏸ مؤجل بقرار المستخدم |
| S-133 … S-139 | ✅ مكتملة (لقطات وبناء وتحقق حفظ تخطيط، 2026-12-15) |
| S-140 … S-143 | ✅ مكتملة (نافذة الحساسات العائمة ولقطاتها وإصلاح الإخفاء والبناء، 2026-12-15) |
| S-144 … S-147 | ✅ مكتملة (تسريع مساعد الحساسات، خلايا الشبكة والموسيقى والسجل التوسعي، حارس البقاء فوق الألعاب، البناء، 2026-12-15) |
| S-148 … S-151 | ✅ مكتملة (تنظيف الخروج الكامل، حراسة المساعد، Job Object، GTA V Borderless، البناء، 2026-12-16) |
| S-152 … S-153 | ✅ مكتملة (حساس قراءة/كتابة القرص وعدّادات PDH الحية وخيار مجموع كل الأقراص بالميجا، ودعم ملء الشاشة الشامل وإزالته الآمنة، البناء، 2026-12-16) |
| S-154 … S-156 | ✅ مكتملة (Smart Focus بالحساس الأساسي والتدوير الاختياري، وتمرير مستطيل الحساسات أفقياً، وتنبيهات العتبات وبطاقة الإشعار العلوية، اللقطات والبناء، 2026-12-16) |
| S-157 … S-162 | ✅ مكتملة (عقود الترجمة والكتالوج، مدير الحزم، المحرك المحلي وTokenizer وترجمة en→ar فعلية، النافذة وSettings والربط واللقطتان، ترجمة الشاشة ساكناً، ONNX Runtime المضمّن، البناء، 2026-12-17) |
| S-163 | ✅ مكتملة (تبسيط العجلة السريعة بأيقونات فقط وحشوة متوازنة ولقطتا `quick-wheel` و`quick-wheel-hover`، البناء، 2026-12-17) |
| S-164 | ✅ مكتملة (تبسيط نافذة الترجمة أصغر وبلا شرح أو Manage languages مع From/To عائمين، واتجاه الناتج التلقائي وزر RTL/LTR لمربع الناتج وحده، واللغات/الاتجاهات المشتقة من manifest، وتحسين المحرك والتسخين، ولقطتا `translation` و`settings-translation`، البناء، 2026-12-17) |
| S-165 | ✅ مكتملة (صندوق الترجمة الحي العائم القابل للسحب وتغيير الحجم مع استثناء الالتقاط وكشف التغيّر، قلب اتجاه مربع الناتج كاملاً، أيقونات العجلة المتمايزة Extract Text/Translate/Fix Layout، النقر مقابل السحب على الحساسات وفتح القائمة من Smart Focus، قائمة الحساسات الجديدة بلا عنوان، واللقطات والبناء، 2026-12-17) |
| S-166 | ✅ مكتملة (الصندوق الحي بنافذة غير طبقية معتمة تستثني نفسها من الالتقاط وتُظهر خلفية التقاط داخلية تحت تظليل شبه شفاف بلا Acrylic/إخفاء دوري/رعشة/بياض أو تعليق وحد أدنى 220×96 DIP يظهر النص عند التحديد الصغير، وتجميع فقرات OCR والتحديث عند الحركة/تغيّر المحتوى فقط، وشاشة Translate باختيار الوضع أولاً وخيار Select Region بنافذة نتيجة مبسطة، ولقطتا `screen-translate-modes` و`region-translation`، والبناء، 2026-12-17) |
| S-167 | ✅ مكتملة (أداة فحص الإملاء دون إنترنت في العجلة السريعة بمحرك Hunspell المستورد وقاموسَي ar/en المضمّنين، التوكنة التي تتجاهل الروابط والبريد والمسارات والشفرة والأرقام، الاقتراحات المرتّبة الخمسة وReplace/Replace All/Ignore/Add to User Dictionary/Copy Result، اختبار نواة فعلي شمل تنزيل `fa` مع تحقق SHA-256 واستيراد en-GB، اختبار WPF آلي للنافذتين، مدير القواميس بـ23 حزمة، قسم Spell check في Settings ← Tools وخيارها في العجلة، واللقطات والبناء، 2026-12-17) |
| S-168 | ✅ مكتملة (نظام النسخ الاحتياطي الشامل: محرك `BackupService` بأرشيف ZIP وmanifest v1 وSHA-256 وثلاث فئات مع استبعاد السجلات والكاشات، ورفض الأرشيف التالف/المعدّل قبل لمس البيانات، ونسخة أمان قبل الاستعادة وإبقاء النماذج عند غيابها، وصفحة Backup في Settings، والنسخ التلقائي الدوري والتقليم، وإعادة التشغيل الآمنة، واللقطة والبناء، 2026-12-18) |
| S-169 | ✅ مكتملة (إصلاح `MIB_IF_ROW2` لقراءة `OutOctets` بالبايت وتطابق الرفع مع عدّاد الواجهة، وتأكيد صحة اتجاه الرفع/التنزيل في الشريط والنوافذ، وإضافة Network Programs لعدّ برامج TCP/UDP المتصلة بلا loopback وتصفيتها وتحديثها، وحجب/فك حجب كل مسار تنفيذي عبر قاعدة Windows Firewall يملكها Adawat ومساعد مؤقت مرتفع ورسائل إلغاء/رفض واضحة، ومدخل Tray/نافذة الشبكة ولقطة `network-programs`، والبناء 0 أخطاء، 2026-12-18) |
| S-170 | ✅ مكتملة (المساعد المرتفع الدائم عبر Named Pipe بـ`CurrentUserOnly` وتصنيف Medium، بروتوكول JSON أحادي السطر و`shutdown`، تصحيح `NET_FW_RULE_DIRECTION` IN=1/OUT=2 والتحقق من حالة القواعد بعد كل عملية، قواعد صادرة وواردة وإعادة ضبط اتصالات IPv4 TCP، `BlockingEnabled`/`AllBlocked`، مفتاح Blocking العام، Block all connections مع Allow all connections، أيقونات البرامج، اختبار الأنبوب والبناء ولقطة `network-programs-final.png`، 2026-12-18) |
| S-171 | ✅ مكتملة (تثبيت ارتفاع نافذة Network Programs من `SystemParameters.WorkArea` مع `Grid` و`ScrollViewer` داخلي، إزالة مربع البحث والتصفية، تسليم `Run as administrator` عبر `Local\Adawat.ElevationRequest`، خيار `Restart as administrator` في Tray، سجلات `firewall:` للمساعد، البناء 0 أخطاء واللقطة، 2026-12-18) |
| Build | ✅ `dotnet build -c Release --no-restore` نجح 2026-12-18 (بقيت `NU1900` لثلاثة مشاريع و`Hud.Style` فقط، 4 تحذيرات) |
| Run | ⏳ لم تُشغَّل النسخة المنشورة؛ جُرّبت لقطات آلية فقط وينتظر نشر المستخدم وتشغيله |

> تُحدَّث خطة الاختبار بعد كل مرحلة باختبارات الميزات الجديدة، وتُسجَّل نتائج المستخدم عند إبلاغه بها.
