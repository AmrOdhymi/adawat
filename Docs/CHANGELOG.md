# سجل التغييرات

> كل التغييرات المؤثرة تُسجَّل هنا. المرحلة صفر لم تتضمن أي تعديل كود.

---

## [تحسين] — تقليم أدوات Tools وفتح القوائم الفرعية بجانب القائمة الأصلية (2026-12-21) 🟡 بانتظار التحقق الحي

> **الحالة:** 2026-12-21. في `windows/src/Adawat.App/Tray.cs`: أُزيلت من Tools أدوات Extract Text وColor Picker وScreenshot وScan QR وBluetooth Transfer، وأُزيل الفاصل بين Quick Wheel وبقية الأدوات؛ بقيت Tools: Network Usage، Network Programs، Music، Translate، Quick Wheel، Launcher، Clipboard، Notepad، Documents، Spell Check، Record Screen، Make QR. وفي `windows/src/Adawat.App/UI.cs`: صار Popup القوائم الفرعية (`PART_Popup`) بوضع `PlacementMode.Custom` مع callback يعرض الموضع يمين العنصر أولاً ثم يسار العنصر عند عدم وجود مساحة على الشاشة (انقلاب تلقائي لليسار)، مع بقاء سهم العنصر الدال على القائمة الفرعية. **التحقق:** بناء Release بـ0 أخطاء (تحذيرات قائمة `NU1900` و`CS0108` و`CS9336`). ⚠️ فتح القائمة والتحقق البصري من موضع القائمة الفرعية والانقلاب لليسار قرب الحافة لم يُختبر يدوياً بعد. (S-203.)

---

## [تحسين] — تثبيت صفوف TOP PROGRAMS وإزالة Open Network details وتنظيم Tools وأعمدة Network Programs (2026-12-21) 🟡 بانتظار التحقق الحي

> **الحالة:** 2026-12-21. في `windows/src/Adawat.App/TaskbarMonitorView.cs`: أُزيل سطر `Open Network details` من أسفل لوحة شريط المهام (يبقى فتح Network Usage بالنقر على مراقب الشبكة)، وصارت صفوف `TOP PROGRAMS` الثلاثة ثابتة الارتفاع (`Height=42`) وظاهرة دائمًا حتى عند غياب البرامج، بأماكن فارغة شفافة (`Opacity=0.28`) بأيقونة كرة أرضية خفيفة تدل على إمكانية وجود برنامج، وتُملأ/تُفرَّغ تدريجيًا دون تغيير حجم اللوحة. وفي `windows/src/Adawat.App/Tray.cs`: أُزيلت **Translate Screen** من قائمة Tools الفرعية، وأُضيفت الأدوات ذات الواجهات القابلة للوصول: Launcher، Clipboard، Notepad، Documents، Extract Text، Spell Check، Color Picker، Screenshot، Record Screen، Make QR، Scan QR، Bluetooth Transfer (بعد فاصل). وفي `windows/src/Adawat.App/NetworkProgramsWindow.cs`: أُزيل خيار **Properties** وبقاء **Open file location**، ونُقلت قراءة ↓/↑ إلى عمود مستقل متمركز في وسط البطاقة بعد الاسم (بجانب منتقي FIREWALL وزر `⋯`)، وبقيت قراءة البرامج المتصلة من نفس `NetworkProcessMonitor` المنشور بلا قفل (`AllPrograms`/`Snapshot`) وكل ثانيتين. **التحقق:** بناء Release بـ0 أخطاء (تحذيرات قائمة `NU1900` و`CS0108` و`CS9336`)، ولقطات بعزل `ADAWAT_PROFILE_DIR` خرجت 0: `taskbar-network-panel` بلا `Open Network details` وبثلاثة أماكن فارغة خفيفة ثابتة، و`network-programs` بأعمدة الاسم/المعدلات المتمركزة/FIREWALL/`⋯` بلا Properties، و`network` بلا تغيير. ⚠️ فتح كل أدوات Tools الجديدة والتحقق التفاعلي من اللوحة والقوائم لم يُختبر يدوياً بعد (T-73). لم تُمس العمليات الحية ولا `%APPDATA%\Adawat` الحي. (S-202.)

---

## [تحسين] — لوحة شريط المهام وبطاقات Network Programs المدمجة وإصلاح تجمّد التحديث المتكرر (2026-12-21) 🟡 بانتظار التحقق الحي

> **الحالة:** 2026-12-21. طُلب تنظيف لوحة الشبكة في شريط المهام وإزالة زر Network Programs من نافذة Network Usage وتقليل ازدحام بطاقات Network Programs مع إصلاح تجمّدات التحديث المتكرر. في `windows/src/Adawat.App/FirewallStatusCache.cs` (جديد): ذاكرة حالة جدار الحماية والمساعد (`FirewallBadge`: `Known`/`Readable`/`HelperReady`/`BlockingActive`/`BlockingEnabled`/`AllBlocked`/`BlockedCount`) تُقرأ على خيط عامل خارج خيط الواجهة كل ثانيتين عبر `FirewallManager.ReadState()`، مع `Refresh()` مدموج بحالتي `_pending`/`_refreshing` واستدعاء فوري بعد تسخين المساعد أو تطبيق قواعد الجدار أو فشل استطلاع الوضع المتقدم أو تحديث/فتح Network Programs أو Grant access، وحدث `Changed` معزول المستمعين، و`Start`/`Stop` مع إيقاف في `Program.OnExit`، ونشر حالة غير مقروءة (`Readable=false`) عند الاستثناء. وفي `windows/src/Adawat.App/TaskbarMonitorView.cs`: أُزيل عنوان `NETWORK MONITOR` ومؤشر `LIVE` واستُبدل الأخير بأيقونة قفل حالة الحاجب (`\uE72E`) أعلى اليمين تفتح Network Programs بالنقر، وتُلوَّن حسب الحالة (`Theme.Ok` بخلفية `Theme.AccentSoft` عند تفعيل الحجب/Block all والمساعد جاهز، `Theme.Muted` عند الإيقاف والمساعد جاهز، `Theme.Danger` عند تعذر قراءة الجدار أو عدم جهوزية المساعد) مع تلميح يشرح الحالة، وصار اسم المحوّل في المنتصف، وتُحدَّث الأيقونة عبر حدث الكاش. وفي `windows/src/Adawat.App/NetworkWindow.cs`: أُزيل زر Network Programs من رأس Network Usage. وفي `windows/src/Adawat.App/NetworkProgramsWindow.cs`: بطاقات مدمجة بلا مسار تنفيذي أو عمود اتصالات ظاهر (رأس `PROGRAM & TRAFFIC` وFIREWALL وعمود قائمة)، وقائمة سياق بالنقر الأيمن أو زر `⋯` (`\uE712`) تعرض الاسم والمسار والعدادات ونقاط النهاية (حتى 8 فريدة ثم `+N more`) و`Open file location` و`Properties` (معطّلان بتلميح إن غاب الملف)، مع بقاء المنتقي والشارات و↓/↑. ولإصلاح التجمّد: `windows/src/Adawat.Core/NetworkProcessUsage.cs` ينشر `PublishedState` ثابتاً (`_published`) بعد كل `Sample`/`IngestAdvanced`/`Reset` و`ResetAdvanced` وتقرأ الواجهة `IsReady`/`Mode`/`AllPrograms`/`Snapshot` بلا قفل فلا ينتظر خيط الواجهة القفل أثناء مسح الاتصالات أو استيعاب ETW؛ و`NetworkProgramsWindow` يفصل `StateSignature` عن `RowSetSignature` فيُعيد بناء الصفوف عند تغير حالة الجدار/الوضع/الحاجب فقط، ويكافئ تغيّر مجموعة البرامج بإضافة/إزالة/إعادة ترتيب البطاقات القائمة دون إتلاف المنتقيات، ويحدّث المعدلات ويعيد الترتيب موضعياً مع تجنّب تعيين الخصائص غير المتغيرة، ويُحدّث كائن البرنامج لقوائم السياق، ويجري `Sample` داخل `Task.Run` مع تخطي العينات المتداخلة. وفي `windows/src/Adawat.Core/NetworkEtw.cs` صار `FreshSeconds` عاماً، وفي `NetworkEtwClient.cs`/`FirewallClient.cs` تحديث الكاش بعد فشل استطلاع المساعد أو تسخينه أو تطبيق الجدار. **التحقق:** بناء Release بـ0 أخطاء (بقيت التحذيرات القائمة `NU1900` و`CS0108` في `Hud.Style` و`CS9336`)؛ اختبار `NetCoreTest` 15/15 PASS و`etwcoretest` 34/34 PASS؛ اختبار ضغط نواة مؤقت بخيطَي Sample وIngestAdvanced/ResetAdvanced متزامنَين سجّل 14,924,949 قراءة في 6s بأقصى زمن 3.422ms وصفر قراءات >50ms (`ALL PASSED`)؛ اختبار WPF مؤقت لفتح نافذة Network Programs معروضة وبقائها بعد اكتمال التعبئة الأولى 10s سجّل 91 نبضة وأقصى فجوة 119.7ms بلا فجوات >150ms (`ALL PASSED`)؛ ولقطات نهائية بعزل `ADAWAT_PROFILE_DIR` خرجت بالرمز 0: `network-programs` (بطاقات مدمجة بلا مسار/اتصالات ظاهرة)، `taskbar-network-panel` (بلا عنوان/LIVE، اسم المحوّل في الوسط، أيقونة الحاجب أعلى اليمين)، `network` (بلا زر Network Programs). ⚠️ لم يُختبر يدوياً: النقر على أيقونة الحاجب، وفتح القائمة/النقر الأيمن/زر `⋯`، و`Open file location`/`Properties`، وألوان الأيقونة أثناء الحجب الفعلي عبر UAC، وتغيّر الثيم/DPI؛ كما أن التعبئة الأولى للصفوف عند الفتح قد تستغرق نحو 0.6s مرة واحدة. لم تُمس العمليات الحية ولا `%APPDATA%\Adawat` الحي ولا `Docs/bluetooth-send-investigation-notes.md`، والتغييرات مُودَعة. (S-201.)

---

## [إضافة] — الوضع المتقدم لقياس TCP + UDP لكل برنامج عبر جلسة ETW مرتفعة (2026-12-21) 🟡 بانتظار التحقق المرتفع

> **الحالة:** 2026-12-21. أُضيف «الوضع المتقدم» الاختياري لقياس معدلات TCP + UDP لكل برنامج عبر جلسة ETW مرتفعة. في `windows/src/Adawat.Core/NetworkEtw.cs` (جديد): `NetworkTrafficMode` (`TcpOnly`/`AllTraffic`)، و`NetworkEtwCounter` (`Name`/`Path`/`ProcessId`/`DownBytes`/`UpBytes`)، و`NetworkEtwRollingWindow` يحوّل العدّادات التراكمية إلى معدلات/ثانية بنافذة متدحرجة نحو 1s (خط أساس عند أول استيعاب/تصفير، وتقادم بعد 3 ثوانٍ، وقصّ القفزات المفرطة، وإعادة أساس عند نقص العدّاد (إعادة تشغيل المساعد)، والاحتفاظ بآخر عدّاد للبرامج الغائبة حتى 10 ثوانٍ لتفادي القفزات عند عودتها، وتصفير خط الأساس بعد فجوة أطول)، و`NetworkEtwSession` مستهلك ETW حي يعمل بصلاحيات مدير فقط على موفّر `Microsoft-Windows-Kernel-Network` بالكلمات المفتاحية `0x8000000000000030` (IPv4+IPv6) والمستوى 5، يحصي TCPv4 10/11 وTCPv6 26/27 وUDPv4 42/43 وUDPv6 58/59، ويستثني loopback، ويجمع البايتات التراكمية حسب مسار البرنامج (أو `pid:<PID>` احتياطياً) مع تقليم الخمول بعد 30s وجلسة ثابتة الاسم `Adawat-Network-Traffic` تُوقف وتُحرَّر عند الإيقاف/التحرير. وفي `windows/src/Adawat.Core/NetworkProcessUsage.cs`: دمج الوضع المتقدم في `NetworkProcessMonitor` (`Mode`/`IngestAdvanced`/`ResetAdvanced` و`Snapshot` يعيد `Mode`) فلا تُنشر معدلات ETW إلا وهي طازجة (≤3s) وتعود الحالة تلقائياً إلى `TcpOnly` عند التقادم. وفي `windows/src/Adawat.Core/Firewall/FirewallManager.cs` و`windows/src/Adawat.App/Program.cs`: حقول `NetworkAdvanced`/`NetworkCounters` في `FirewallResponse` وأفعال المساعد `network-advanced-start`/`network-advanced-stop`/`network-rates` مع تحرير جلسة ETW عند انقطاع الأنبوب أو الإغلاق. وفي `windows/src/Adawat.App/NetworkEtwClient.cs` (جديد) و`FirewallClient.cs`: دورة حياة الوضع المتقدم — ETW محلي إن كان Adawat مرتفعاً وإلا عبر أنبوب المساعد المرتفع بطلب متسلسل بمهلة قصيرة، واستطلاع كل 500ms يغذّي `IngestAdvanced`، والعودة إلى TCP عند الإيقاف أو فشل المساعد، وإيقاف نظيف في `OnExit` قبل `FirewallClient.Shutdown`. وفي `windows/src/Adawat.App/NetworkProgramsWindow.cs`: مفتاح `Advanced mode` في شريط الإدارة مع شريحة الوضع (`TCP only`/`All traffic (TCP + UDP)`) وشرح حسب الحالة، وتشغيله بلا مساعد يطلب موافقة المدير عبر Grant access ثم يفعّله (الإلغاء/الفشل يبقيه متوقفاً، وGrant access وحده لا يفعّله)، وإغلاق النافذة يبقي الوضع المتقدم فعّالاً للجلسة، وإيقاف المفتاح يوقف جلسة ETW، وأُدخل الوضع وحالة التفعيل في `Signature()` لإعادة بناء الصفوف والتلميحات. وفي `windows/src/Adawat.App/TaskbarMonitorView.cs`: وسم `TCP only`/`All traffic` في رأس TOP PROGRAMS وإضافة مصدر المعدل إلى تلميحات الصفوف. **التحقق:** بناء Release بـ0 أخطاء (تحذيرات قائمة: `NU1900` ×3 و`CS0108` في `Hud.Style`)؛ اختبار نواة مؤقت خارج المستودع نجح في 34 فحصاً (نافذة التدحرج: الأساس والتقادم والبرنامج الغائب والقفزات وإعادة الأساس والفجوة والتصفير والترتيب، و`NetworkProcessMonitor` وMode والرجوع التلقائي عند التقادم، وترميز JSON للطلب والاستجابة، وفشل بدء ETW غير المرتفع برسالة إرشاد نظيفة)؛ اختبار تكامل الأنبوب مع `Adawat.exe --firewall-helper-server` نجح في 7 فحوص (تقارير `network-rates` غير مفعّل، رفض البدء غير المرتفع بإرشاد المدير، بقاء ETW غير مفعّل، إيقاف متكرر آمن، حماية `block-out` بالصلاحيات، رفض فعل مجهول، خروج نظيف بالرمز 0 دون ترك جلسة ETW)؛ ولقطتا `network-programs` (مفتاح Advanced mode وشريحة TCP only) و`taskbar-network-panel` (وسم TCP only) سليمتان بملف تعريف مؤقت. ⚠️ **لم يُختبر آلياً:** بدء ETW فعلي بصلاحيات مدير، وموافقة UAC، وقياس TCP+UDP حي في الوضع المتقدم، والنقر التفاعلي على المفتاح — تتطلب موافقة المستخدم. لم تُمس العمليات الحية ولا `%APPDATA%\Adawat` الحي ولا `Docs/bluetooth-send-investigation-notes.md`، والتغييرات مُودَعة. (S-200.)

---
## [إضافة] — أوضاع الحجب الاتجاهية لكل برنامج: Block outbound / Block inbound / Block both (2026-12-21) 🟡 بانتظار التحقق المرتفع

> **الحالة:** 2026-12-21. في `windows/src/Adawat.Core/Firewall/FirewallManager.cs`: أُضيف `BlockMode` (`Allowed`/`Outbound`/`Inbound`/`Both` بالإشارة الثنائية 0/1/2/3)، والأفعال `block-out` و`block-in` بجانب `block` (كليهما)، و`DeriveModes`/`FirewallState.BlockModes`/`FirewallResponse.BlockModes` لاشتقاق وضع كل مسار من وجود قاعدة صادرة و/أو واردة (القواعد القديمة ذات الاتجاهين = `Both` حتى إن كانت معطّلة بالـPause). عند اختيار وضع يُضاف الاتجاه المطلوب وتُحذف القاعدة المعاكسة إن وُجدت؛ الإيقاف/الاستئناف العام يشمل كل القواعد الاتجاهية؛ وضعا `Both` و`Outbound` يعيدان ضبط اتصالات IPv4 TCP القائمة (و`Inbound` لا يفعل ذلك لأنه لا يمسّ الاتصالات الصادرة). وفي `windows/src/Adawat.App/NetworkProgramsWindow.cs`: استُبدل زر Block/Unblock بمنتقي `ComboBox` لكل صف (Allowed / Block outbound / Block inbound / Block both) مع شارات «Outbound blocked» و«Inbound blocked» و«Blocked» و«Paused» (عند الإيقاف العام) وملاحظات «Outbound rules active»/«Inbound rules active»/«Rules paused»، ونص تأكيد منفصل لكل وضع، ورسائل حالة توضح الاتجاه؛ الصياغة تستخدم outbound/inbound لا upload/download. **حدود معروفة:** قواعد Windows Firewall لا تحقق «حجب الرفع فقط مع بقاء التنزيل» أو العكس؛ قاعدة Outbound تمنع الحزم الصادرة من البرنامج (فلا يستطيع بدء اتصالات ولا الردّ على القائمة)، وقاعدة Inbound تمنع محاولات الاتصال الواردة الجديدة فقط. التحقق: بناء Release بـ0 أخطاء (`NU1900` فقط)، ولقطة `network-programs` أظهرت المنتقيات في عمود FIREWALL لكل صف قابل للحجب، واختبار نواة مؤقت خارج المستودع (15 فحصاً) نجح في اشتقاق الأوضاع من القواعد (صادرة فقط/واردة فقط/كلتاهما/معطّلة/قواعد عامة/حالة الأحرف)، وترميز JSON للطلب والاستجابة، وتطلّب `block-out`/`block-in`/`block` للصلاحيات دون تعديل أي قاعدة عند عدم الرفع، وعدم تغيّر حالة الجدار بعد الاختبارات. لم يُختبر إنشاء القواعد فعلياً عبر UAC ولا النقر على المنتقي/نصوص التأكيد يدوياً (يتطلب موافقة المستخدم على Grant access)؛ لم تُمس العمليات الحية ولا `%APPDATA%\Adawat` الحي ولا `Docs/bluetooth-send-investigation-notes.md`، والتغييرات مُودَعة. (S-199.)

---
## [إضافة] — عرض الاستهلاك اللحظي ↓/↑ وترتيب برامج حاجب البرامج حسب الاستهلاك (2026-12-21) 🟡 بانتظار التحقق الحي

> **الحالة:** 2026-12-21. في `windows/src/Adawat.Core/NetworkProcessUsage.cs` أُتيحت القائمة الكاملة المرتبة (`AllPrograms()`) بدل الاحتفاظ بأعلى 3 برامج فقط، مع بقاء `Snapshot(count)`/`TopPrograms` للوحة الشريط. وفي `windows/src/Adawat.App/NetworkProgramsWindow.cs`: كل صف يعرض الآن سطر «↓ تنزيل · ↑ رفع» لحظياً من معدلات TCP ESTATS، والترتيب تنازلياً بمجموع (تنزيل+رفع) ثم التنزيل ثم الاتصال النشط ثم المحظور ثم عدد الاتصالات ثم الاسم؛ القيم صفرية عند عدم وجود حركة («—» للعمليات المحمية أو قبل الجهوزية)، وتُحدَّث القيم/الترتيب كل ثانيتين دون إعادة بناء الصفوف إلا عند تغيّر الترتيب مع الحفاظ على موضع التمرير، ويُؤخذ Sample إضافي عند كل تحديث. التحقق: بناء Release بـ0 أخطاء (`NU1900` فقط)، ولقطة `network-programs` سليمة، واختبار حي بمولّد حركة TCP مؤقت خارج المستودع على عنوان LAN (غير loopback) لمدة 7 ثوانٍ أظهر `TrafficGen.exe` في الصف الأول بجوار ↓ و↑ (1.03 GB/s لكل اتجاه) وبقية البرامج 0 B/s والعمليات المحمية «—». القياس لكل برنامج يغطي TCP فقط (UDP غير محسوب لكل برنامج)، ولم تُختبر النقرات يدوياً، ولم تُمس العمليات الحية ولا `%APPDATA%\Adawat` الحي. التغييرات مُودَعة. (S-198.)

---
## [إصلاح] — استمرار ظهور التعديلات في تبويب Redact وعدم تجمّد فتح الصور الكبيرة (2026-12-21) 🟡 بانتظار التحقق الحي

> **الحالة:** 2026-12-21. في `windows/src/Adawat.App/Windows/ImageEditorWindow.cs`: صار تبويب **Redact** يعرض تعديلات Adjust في الخلفية وصناديق التعتيم فوقها، مع طبقة `AnnotationLayer` ترسم تعليقات Annotate فوق الصناديق (مطابقةً لترتيب الحفظ: تعتيم ← تعليقات) فلم تعد التعليقات تختفي عند الانتقال إلى Redact. وأصبح تحميل المعاينة يجري على خيط خلفي بعد `Loaded` مع شاشة «Opening image…» وتعطيل زر Save Copy حتى الجهوزية، فلا يتجمّد فتح الصور الكبيرة؛ ويُتخلَّص من المعاينة إن أُغلقت النافذة أثناء التحميل. التحقق: البناء Release بـ0 أخطاء، ولقطات المحرر الخمس سليمة، ولقطة اختبار مؤقتة خارج المستودع لتبويب Redact أظهرت السطوع المعدّل والتعليق الأحمر وصندوق التعتيم معاً، وفتح صورة JPEG بحجم 8000×6000 أظهر النافذة أولاً («Opening image…» وSave Copy معطّل) ثم جهّز الصورة في الخلفية دون تجميد الواجهة. لم تُختبر النقرات يدوياً، ولم تُمس `%APPDATA%\Adawat` الحية ولا العمليات الحية ولا `Docs/bluetooth-send-investigation-notes.md`، والتغييرات غير مُودَعة. (S-197.)

---
## [إضافة] — محرر صور موحد بخمسة تبويبات وحفظ واحد (المرحلة الثانية) (2026-12-21) 🟡 بانتظار التحقق الحي

> **الحالة:** 2026-12-21. استُبدل `ImageToolsWindow` بنافذة `windows/src/Adawat.App/Windows/ImageEditorWindow.cs` («Edit Image») التي تجمع **Adjust** (سلايدرات الإضاءة/اللون/التفاصيل/التأثيرات مع الإمساك للمقارنة بالأصل)، **Annotate** (كل أدوات الرسم والنصوص والملصقات والمكبّر والصور مع التراجع والحذف)، **Redact** (مستطيلات يدوية أو كشف وجوه/نص، صلب أو مبهم)، **Crop** (إطار ونسبة وأبعاد دقيقة)، **Background** (تدرجات وألوان وصورة أو نسخة مبهمة مع الحشو والزوايا والظل والنسبة) في نافذة واحدة بزر «Save Copy» واحد. ترتيب الحفظ: التعديلات ← التعتيم (مع إزالة EXIF/XMP/IPTC) ← التعليقات ← القص ← الخلفية، والإحداثيات نسبية (0…1) من الصورة الأصلية فينطبق كل تبويب على المعاينة وعلى الصورة كاملة الحجم. لكل تبويب معاينة لمرحلته: Adjust وBackground يعرضان الناتج الكامل، وAnnotate يعرض المعدّل+المعتّم مع التعليقات الحية، وRedact يعرض المعدّل مع الصناديق، وCrop يعرض المعدّل+المعتّم+التعليقات مع إطار القص؛ وزر Reset يصفي التبويب النشط. سُجّلت النافذة باسم `image-editor` في `Windows/Catalog.cs` وحُذف `ImageToolsWindow.cs`، وتغيّر `image.edit` في `Adawat.Core/Catalog.cs` وبطاقة «Edit Image» في معاينة اللقطة ليشيرا إلى `image-editor` (بقيت بتلات Tools الست لصورة واحدة وRotate إجراءً سريعاً). أُضيفت لقطات `--snapshot-window image-editor-annotate|redact|crop|background` في `Snapshots.cs`. التحقق: البناء Release بـ0 أخطاء (بقيت `NU1900` و`CS0108` في `Hud.Style`)، وخمس لقطات آلية بعزل `ADAWAT_PROFILE_DIR` في مجلد مؤقت أكدت ظهور الصورة والتبويبات الخمسة والأدوات، كما استدعى اختبار مؤقت خارج المستودع `SaveAsync` بالانعكاس مع `Application` وWPF dispatcher فأنتج نسخة 360×240 (قص 320×200 + حشو إطار 20) وتحقّق من البكسل ترتيب التطبيق (تعتيم أسود ← تعليق أحمر فوقه ← تعديل سطوع ← خلفية بيضاء)؛ لم تُختبر النقرات ولا الحفظ الفعلي يدوياً، ولم تُمس `%APPDATA%\Adawat` الحية ولا العمليات الحية ولا `Docs/bluetooth-send-investigation-notes.md`، والتغييرات غير مُودَعة. (S-196.)

---
## [إضافة] — دمج مداخل أدوات تحرير الصور في نقطة واحدة (المرحلة الأولى) (2026-12-21) 🟡 بانتظار التحقق الحي

> **الحالة:** 2026-12-21. المرحلة الأولى من دمج أدوات الصور: دمج نقاط الدخول دون لمس نوافذ الأدوات. أُضيف `windows/src/Adawat.App/Windows/ImageToolsWindow.cs` («Edit Image») كنافذة اختيار واحدة تعرض صورة مصغّرة للملف وأزرار Edit Photo وAnnotate وCrop وAdd Background وRedact (ولعدة ملفات: Compress وCrop وAdd Background)، وكل زر يغلق المنتقي ثم يفتح النافذة الحالية نفسها عبر `ToolWindows.Open` على الملف ذاته (وسُجّل `image-tools` في `Windows/Catalog.cs`). في عجلة Tools لصورة واحدة حلت `image.edit` («Edit Image») محل بتلات Edit Photo/Annotate/Add Background/Crop/Redact فصارت البتلات: Compress، Edit Metadata، Edit Image، **Rotate (بقي إجراءً سريعاً مستقلاً)**، Copy Text، Read QR (6 بدل 10)، وبقيت أدوات الصور المتعددة (frame/crop/topdf/collage) كما هي. في `ScreenshotPreviewWindow.cs` استُبدلت أزرار أدوات الصور السبعة بثلاثة: **Edit Image** (تفتح المنتقي) و**Compress** و**Edit Metadata** على نسخة PNG المؤقتة. التحقق: البناء Release بـ0 أخطاء (بقيت `NU1900` و`CS0108` في `Hud.Style`)، ومسبار `adawat-cli list` أكد ترتيب بتلات Tools: لصورة واحدة `image.compress image.metadata image.edit image.rotate image.ocr image.qr` ولصورتين القائمة الأصلية التسعة؛ لم تُختبر النقرات يدوياً على نافذة المنتقي، ولم تُمس `%APPDATA%\Adawat` الحية ولا العمليات الحية ولا `Docs/bluetooth-send-investigation-notes.md`، والتغييرات غير مُودَعة. (S-195.)

---
## [إضافة] — أدوات الصور في معاينة اللقطة وإلغاء نقل Bluetooth وإظهار منتقي Bluetooth في المقدمة (2026-12-21) 🟡 بانتظار التحقق الحي

> **الحالة:** 2026-12-21. طلب المستخدم إضافة أزرار أدوات تعديل الصور الداخلية إلى نافذة معاينة لقطة الشاشة بجانب الحفظ/النسخ، وإتاحة إلغاء نقل Bluetooth، وإصلاح ظهور منتقي Bluetooth خلف التطبيقات أو في شريط المهام فقط. أُضيفت إلى `ScreenshotPreviewWindow.cs` لوحة **Edit with Adawat** بأزرار Edit Photo وAnnotate وCrop وAdd Background وRedact وCompress وEdit Metadata (أيقونات `Catalog.Icons` عبر `UI.Button` داخل `WrapPanel` وارتفاع أقصى 700)، ويحفظ `ScreenCapture.OpenWithTool` نسخة PNG مؤقتة فريدة عبر `SaveTempScreenshot` ثم يفتحها بأداة `ToolWindows.Open` الداخلية، مع إبقاء زر Edit الخارجي وSave/Copy/Cancel كما هي. أُضيف إلى `Hud.cs` زر Cancel صغير (`UI.SmallButton`) يظهر أثناء عمليات Bluetooth فقط عبر `ShowCancelable`/`ClearCancel`، مع حالة `Style.Cancelled` ورسالة «Cancelling...» وتعطيل تحديثات التقدّم بعد الطلب، وتُبدَّل شفافية النقر في النافذة (`Native.MakeToolWindow(clickThrough:)`) كي يعمل الزر دون تفعيل النافذة أو سرقة التركيز. مُرِّر `CancellationToken` من `BluetoothSender.SendFilesAsync` عبر `SendCoreAsync` و`OpenObexSessionAsync` و`ConnectRfcommAsync` و`WaitConnectAsync` إلى `ObexClient.Connect/PutFile` و`RfcommStream.Read/Write`، فلا تُعاد محاولة الاتصال بعد الإلغاء ولا تُرسَل ملفات مكررة، ويُغلق المقبس فوراً ويُعرض «Bluetooth transfer cancelled» بدل النجاح/الفشل، مع تحرير `_sending` دائماً. أُصلح إظهار المنتقي: يختار `BluetoothSender` نافذة Adawat نشطة كمالك إن وُجدت، ثم يوسّط المنتقي دائماً على شاشة مؤشر الفأرة (`CenterOnCursorScreen` مع `WindowStartupLocation.Manual` بدل `CenterOwner`) فيحسب الموضع بإحداثيات فيزيائية عبر `Native.WorkArea` و`Native.GetDpiForMonitor`/`ScaleForPoint` للشاشة التي تحت المؤشر قبل أول رسم ثم يصحّحه بعد القياس وعند `DpiChanged`، ويستدعي عند `Loaded` دالة `PresentDialog` التي تعيد النافذة من التصغير وترفعها بـ`Topmost` مؤقت ثم `Activate`/`Focus`/`Native.SetForegroundWindow` فلا يكتفي بوميض شريط المهام. التحقق: البناء Release نجح بـ0 أخطاء (بقيت `NU1900` و`CS0108` في `Hud.Style`)؛ واختبار إلغاء OBEX مؤقت نجح 4/4 (إلغاء قبل CONNECT وقبل PUT وبين قطع ملف كبير)، واختبار إلغاء `RfcommStream` عبر `StreamSocket` حقيقي أكد أن قراءة معلّقة تُلغى فوراً دون تعليق، ومسبار `Native` المؤقت أكد أن `GetDpiForMonitor`/`ScaleForPoint` يعملان وأن مركز النافذة المحسوب يقع داخل مساحة عمل شاشة المؤشر. لم يُجرَ إرسال فعلي إلى جهاز (T-07) ولم تُختبر أزرار الصور يدوياً، ولم تُمس `%APPDATA%\Adawat` الحية ولا العمليات الحية ولا `Docs/bluetooth-send-investigation-notes.md`، وحُذفت مخرجات الاختبار المؤقتة، والتغييرات غير مُودَعة. (S-194.)

---
## [إضافة] — إضافة إرسال Bluetooth إلى عجلة Actions أثناء سحب الملف (2026-12-20) 🟡 بانتظار التحقق الحي

> **الحالة:** 2026-12-20. طلب المستخدم إضافة خاصية Bluetooth إلى العجلة المناسبة التي تظهر أثناء سحب ملف. أُضيف الإجراء `action.bluetooth` («Send to Bluetooth»، والاسم القصير «Bluetooth»، وأيقونة `\uE702` عبر `Catalog.Icons.Bluetooth`) إلى `Catalog.Actions` بعد Share مباشرة ليظهر في عجلة **Actions** أثناء السحب وفي `Catalog.Find`. أُضيف hook جديد `FileActions.BluetoothHandler` ودالة `FileActions.SendBluetooth`، ورُبط في `Program.cs` بتشغيل `BluetoothSender.SendFilesAsync` على خيط الواجهة عبر `Dispatcher.Invoke<Task>` حتى يفتح المنتقي الداخلي ويعرض تقدّم HUD كما في قائمة Float دون fsquirt. أُضيفت خاصية `AdawatOperation.OwnsFeedback` وصار `Runner` يتخطى رسائله الافتراضية («Working» ثم «done») عندما يدير الإرسال HUD بنفسه، فلا تظهر رسالة نجاح مضللة عند إلغاء المنتقي أو فشل الإرسال ولا يبقى HUD عالقاً. التحقق: البناء Release للتطبيق نجح بـ0 أخطاء (بقيت `NU1900` و`CS0108` في `Hud.Style`)؛ ومسبار كتالوج مؤقت أكد أن ترتيب Actions صار Open ثم Share ثم Bluetooth ثم Copy ثم Move ثم Copy Path ثم Terminal، وأن `action.bluetooth` يحمل `OwnsFeedback=True` وأيقونة `U+E702` وأن استدعاء `FileActions.SendBluetooth` يمر عبر الـhook. لم يُجرَ إرسال فعلي إلى جهاز (T-07)، ولم تُمس `%APPDATA%\Adawat` الحية ولا العمليات الحية ولا `Docs/bluetooth-send-investigation-notes.md`، وحُذف دليل الاختبار المؤقت، والتغييرات غير مُودَعة. (S-193، والتحقق الحي في T-07.)

---
## [إصلاح] — إصلاح تعليق منتقي Bluetooth على رسالة «Bluetooth isn't ready» (2026-12-20) 🟡 بانتظار التحقق الحي

> **الحالة:** 2026-12-20. ظهر المنتقي الداخلي برسالة «Bluetooth isn't ready. Check Windows Bluetooth settings and tap Refresh.» بلا أجهزة رغم أن الراديو يعمل. السبب أن بنية `BLUETOOTH_DEVICE_INFO` في `BluetoothSender.cs` كانت بترتيب حقول خاطئ (كانت `stLastSeen`/`stLastUsed`/`szName` قبل `Address` مع حقل `stLastDialogResult` غير موجود في `bluetoothapis.h`) فحجمها 576 بايت بدل 560، فرفض `BluetoothFindFirstDevice` البنية بالخطأ 1306 (`ERROR_REVISION_MISMATCH`) وعاد الكشف بحالة `Error` فظهرت الرسالة العامة وتوقف الاستطلاع الدوري. أُصلح ترتيب الحقول ليطابق `bluetoothapis.h` (`dwSize` ← `Address` ← `ulClassofDevice` ← `fConnected`/`fRemembered`/`fAuthenticated` ← `stLastSeen`/`stLastUsed` ← `szName`) فصار الحجم 560 بايت، وأُضيف تسجيل لأخطاء تعداد الراديو/الأجهزة، وصار المنتقي يستطلع تلقائياً أيضاً عند حالة `Error` بدل التوقف. التحقق: البناء Release بـ0 أخطاء، ونداء مباشر عبر الانعكاس لـ`BluetoothDiscovery.EnumerateAsync` من `Adawat.dll` المبني أعاد `RadioState=Ready` و6 أجهزة مقترنة تدعم OPP من أصل 9 بعد أن كان `Error` بتفصيل «Device enumeration failed (1306)». لم يُجرَ إرسال فعلي إلى جهاز (T-07)، ولم تُمس `%APPDATA%\Adawat` الحية ولا العمليات الحية ولا `Docs/bluetooth-send-investigation-notes.md`، وحُذفت أدلة الاختبار المؤقتة، والتغييرات غير مُودَعة. (S-192، والتحقق الحي في T-07.)

---

## [تحسين] — ترقية اتصال Bluetooth إلى WinRT RFCOMM مع إعادة محاولة ومهلات محمية (2026-12-20) 🟡 بانتظار التحقق الحي

> **الحالة:** 2026-12-20. أُبدل مسار اتصال `AF_BTH`/`SOCKADDR_BTH` الخام في `windows/src/Adawat.App/BluetoothSender.cs` بمسار WinRT: `BluetoothDevice.FromBluetoothAddressAsync` ثم `GetRfcommServicesForIdAsync(RfcommServiceId.ObexObjectPush, BluetoothCacheMode.Uncached)` ثم `StreamSocket.ConnectAsync` بمستوى الحماية المعلن من خدمة الجهاز (أو `PlainSocket` إن كان معلناً)، مع `CancellationTokenSource` ومهلة 30 ثانية للمحاولة، وإعادة محاولة تلقائية حتى 3 مرات قبل بدء النقل فقط للأخطاء العابرة (انتهاء المهلة/أخطاء الشبكة/الجهاز غير متصل أو مشغول/رموز OBEX 0xC3 و0xD2 و0xD3) مع رسالة تقدّم في HUD وتراجع لا يعيد إرسال ملفات سبق إرسالها. أُضيف `windows/src/Adawat.App/RfcommStream.cs` كغلاف `Stream` متزامن فوق `StreamSocket` (`DataReader`/`DataWriter` مع `InputStreamOptions.Partial` ومهلة 60 ثانية للقراءة/الكتابة ومهلة 5 ثوانٍ للفصل) يحافظ على واجهة `ObexClient` مع ترجمة المهلة إلى رسالة ودّية ومراقبة المهام الفاشلة بعد المهلة. بقي المنتقي الداخلي وHUD وFloat و`ObexClient` كما هي، ولم تُضف مصادقة OBEX MD5 لعدم وجود حقل كلمة مرور في Adawat وعدم حاجة OPP المعتاد إليها. التحقق: بناء Release بـ0 أخطاء (بقيت `NU1900` و`CS0108` في `Hud.Style`)؛ واختبار WinRT StreamSocket + OBEX محلي مؤقت `obexrfcommtest` نجح بكل الحالات (7): صدى 4096 بايت عبر `RfcommStream` بإزاحات وتقطيع مختلف، والمهلات الافتراضية 60000، وملف صغير، وملف 200KB متعدد القطع بلا ConnectionID، وملفات متعددة (فارغ/ثنائي/مقطّع)، ومهلة قراءة 300ms أطلقت خلال 309ms، وجلسة لاحقة سليمة بعد المهلة. مسبار WinRT أظهر راديو Bluetooth قيد التشغيل و9 أجهزة مقترنة، وأحد الأجهزة يعلن خدمة OPP بمستوى حماية `BluetoothEncryptionWithAuthentication`، ما يؤكد صحة مسار اكتشاف الخدمة؛ لم يُجرَ إرسال فعلي إلى جهاز حفاظاً على أجهزة المستخدم، والتحقق الحي في T-07. لم تُمس `%APPDATA%\Adawat` الحية ولا العمليات الحية ولا `Docs/bluetooth-send-investigation-notes.md`، والتغييرات غير مُودَعة. (S-191، والتحقق الحي في T-07.)

---

## [إصلاح] — إرسال ملفات Bluetooth من قائمة Float مباشرة عبر OBEX/OPP دون fsquirt (2026-12-20) 🟡 بانتظار التحقق الحي

> **الحالة:** 2026-12-20. طلب المستخدم جعل إرسال الملفات عبر Bluetooth من النافذة العائمة صلباً لا يفشل. السبب الجذري أن مسار `fsquirt.exe -Embedding` عبر COM/DropTarget كان يفتح صفحة جهاز فارغة بلا `ExplorerBrowserControl`. استُبدل المسار بالكامل بإرسال Object Push (OBEX over RFCOMM) داخل Adawat بلا NuGet وبلا fsquirt: أُضيف `windows/src/Adawat.App/ObexClient.cs` (جلسة CONNECT/PUT/DISCONNECT مع ترويسات Name/Type/Length وConnectionID، إرسال متدفق بقطع 32KB وحد أقصى للرزمة من الجهاز بحد أدنى 255، فصل الترويسات عن أول جسم عند صغر حجم رزمة الجهاز، دعم الملفات الفارغة والمتعددة حتى 4GB، مهلة 60 ثانية للإرسال/الاستقبال وفصل نظيف بمهلة 5 ثوانٍ، ورسائل أخطاء واضحة)، وأُعيدت كتابة `windows/src/Adawat.App/BluetoothSender.cs` لفتح RFCOMM عبر `Socket` بـ`AF_BTH=32`/`SOCK_STREAM`/`BTHPROTO_RFCOMM=3` وعنوان `SOCKADDR_BTH` بطول 30 بايت يحمل GUID خدمة OPP `00001105-0000-1000-8000-00805F9B34FB` والمنفذ 0 ليُجري Windows بحث SDP، مع اتصال متزامن على خيط عامل ومهلة 30 ثانية لأن مسار الاتصال غير المتزامن يرفض هذه العائلة بـ`WSAEINVAL`، وحراسة ضد إرسالين متزامنين، وتحقق من الملفات (المجلدات/المفقود/أكبر من 4GB)، وتقدّم/نجاح/فشل عبر HUD. أُضيف `windows/src/Adawat.App/BluetoothPickerWindow.cs` منتقي أجهزة داخلياً بنمط `ToolWindow` يعرض حالة الراديو (مطفأ/معطل/لا محول/خطأ/لا أجهزة) وقائمة الأجهزة المقترنة مع MAC والحالة، ويحدّث تلقائياً عند الإطفاء/الفراغ مع أزرار Refresh/Bluetooth settings/Cancel/Send ونقر مزدوج وEnter وحفظ التحديد. صار كشف الأجهزة عبر WinRT `Radio.GetRadiosAsync()` لحالة الراديو و`bthprops.cpl` (`BluetoothFindFirstRadio`/`BluetoothFindFirstDevice`/`BluetoothEnumerateInstalledServices`) لتصفية الأجهزة التي تدعم خدمة OPP مع الرجوع إلى كل الأجهزة المقترنة إن لم تُرصد أعلام الخدمة. عُدِّل `SendToBluetooth` في `windows/src/Adawat.App/Floats.cs` ليستدعي `BluetoothSender.SendFilesAsync`، وبقي `OpenBluetoothTransfer()` الخاص بأداة العجلة كما هو. التحقق: بناء Release للتطبيق نجح بـ0 أخطاء (بقيت `NU1900` و`CS0108` في `Hud.Style`)؛ واختبار OBEX المحلي المؤقت (`obextest`) نجح باختباراته الـ11 (`ALL OBEX TESTS PASSED`) وشمل ملفاً صغيراً وكبيراً متعدد القطع بحجم رزمة 512 و256، وملفات متعددة (فارغ/ثنائي/JPEG عربي)، وخطأ جهاز، وغياب ConnectionID، وإغلاقاً فورياً من الخادم، وملفاً فارغاً وطويل الاسم مع فصل الترويسات، وتصحيح حجم رزمة غير صالح دون 255، وفشل مصدر قصير؛ ومسبار مؤقت أكد أن حالة الراديو `Off` والأجهزة `0`، وأن عنوان `BluetoothEndPoint` يُسلسل 30 بايت بالشكل الصحيح، وأن الاتصال المتزامن يعطي `NetworkDown` مترجماً إلى رسالة ودّية بينما غير المتزامن يعطي `InvalidArgument`. لم يُختبر النقل الفعلي إلى جهاز لأن راديو Bluetooth في Windows مطفأ حالياً، والتحقق الحي مطلوب في T-07؛ لم تُمس `%APPDATA%\Adawat` الحية ولا العمليات الحية ولا `Docs/bluetooth-send-investigation-notes.md`، وحُذفت أدلة الاختبار المؤقتة، والتغييرات غير مُودَعة. (S-190، والتحقق الحي في T-07.)

---

## [إضافة] — كشف غياب WebView2 وتنزيله وتثبيته عند الحاجة (2026-12-20) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-20. طلب المستخدم أن يكتشف Adawat غياب Microsoft Edge WebView2 Runtime وينزّله عند الحاجة بدلاً من إظهار خطأ فقط. أُضيف `windows/src/Adawat.Core/Platform/WebView2Runtime.cs` الذي يفحص التوفر عبر `CoreWebView2Environment.GetAvailableBrowserVersionString()`، وعند غيابه فقط (وقت طباعة PDF عبر `PdfPrinter.Print`) ينزّل Evergreen Bootstrapper الرسمي من Microsoft (`go.microsoft.com/fwlink/p/?LinkId=2124703`) إلى مجلد مؤقت بمهلة 5 دقائق، ويتحقق من توقيع Authenticode وسلسلة الثقة ولاحقة توقيع Microsoft Corporation عبر `WinVerifyTrust` و`X509Certificate2.CreateFromSignedFile`، ثم يشغّل `/silent /install` بمهلة 10 دقائق ويعيد الفحص حتى ظهور التسجيل (حتى 30 ثانية)؛ مع `SemaphoreSlim` لمنع تثبيتات متزامنة، ورسائل تقدّم إلى HUD في التطبيق (`WebView2Runtime.Progress` وتُصفَّر عند الخروج)، ورسائل فشل واضحة تتضمن رابط التثبيت اليدوي. لم تُضمَّن ملفات Runtime في البناء. التحقق: البناء Release للتطبيق وCLI نجح بـ0 أخطاء (بقيت تحذيرات الأساس `NU1900` و`CS9336` و`CS0108`)؛ أظهر `adawat-cli doctor` وجود `WebView2: 131.0.2903.86`؛ وتحويل `sample.md` إلى `doc.pdf` عبر CLI بملف تعريف مؤقت أنتج PDF صالحاً (`%PDF-`، 21811 بايت)؛ واختبار نواة مؤقت حمّل الـBootstrapper الرسمي (2,001,120 بايت) ونجح في التحقق من توقيعه ورفض ملف غير موقّع برسالة واضحة. لم يُختبر التثبيت الفعلي على جهاز بلا WebView2 حفاظاً على البيئة (T-71)، ولم تُمس `%APPDATA%\Adawat` الحية ولا النسخ الحية ولا `Docs/bluetooth-send-investigation-notes.md`، وحُذفت مخرجات الاختبار المؤقتة، والتغييرات غير مُودَعة. (S-189، والتحقق الحي في T-71.)

---

## [تحسين] — تجميع أدوات قائمة Tray في قائمة فرعية Tools (2026-12-20) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-20. طلب المستخدم تجميع الأدوات الظاهرة في أعلى قائمة Tray في قائمة فرعية كما فُعل مع الحساسات. نُقلت العناصر الستة كما هي بالترتيب والأيقونات والإجراءات إلى `UI.MenuSubmenu("Tools", "\uE90F")` في `Tray.AppMenu`: Network Usage، Network Programs، Music، Translate، Translate Screen، Quick Wheel؛ ولم تتغير عناصر New Float وClose All Floats ولا القائمة الفرعية **Taskbar widgets & sensors** ولا Welcome Guide/Settings/Exit Adawat ولا الإجراءات نفسها. التحقق: البناء Release بـ0 أخطاء (بقيت تحذيرات الأساس `NU1900` و`CS0108` و`IL3000` و`CS9336`)؛ اختبار WPF مؤقت (`TrayToolsCheck`) خرج `checks=16 failures=0` وأكد أن الجذر صار 11 عنصراً بالتسلسل Tools ثم New Float ثم Close All Floats ثم Taskbar widgets & sensors ثم Welcome Guide ثم Settings ثم Exit Adawat مع 4 فواصل، وأن Tools بأيقونة `\uE90F` تضم العناصر الستة الصحيحة بأيقوناتها، وبقاء **Taskbar widgets & sensors** بتسعة عناصر؛ ولقطة `--snapshot-menu tray` بملف تعريف مؤقت (`tray-menu-tools.png`، 28638 بايت) أظهرت Tools بأيقونة مفتاح الربط وسهم القائمة الفرعية وبقية القائمة سليمة. والحالة: نُفِّذ لاحقاً `dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true` بنجاح بعد زوال انشغال الملف (36 ملفاً، 683,023,315 بايت، `Adawat.exe` بحجم 180,021,130 بايت، و3 ملفات في `tools\` مع `ffmpeg version n8.1.4`، ولقطة `--snapshot-menu tray` من النسخة المنشورة خرجت بالرمز 0 وبحجم 28638 بايت)، ولم تُمس `%APPDATA%\Adawat` الحية ولا النسخ الحية ولا `Docs/bluetooth-send-investigation-notes.md`، وحُذفت مخرجات الاختبار المؤقتة، والتغييرات غير مُودَعة. (S-188، والتحقق الحي في T-70.)

---

## [إصلاح] — تدقيق التراكم والاستقرار للتشغيل الطويل وإصلاح تسريبات الملفات المؤقتة والنماذج والعمليات (2026-12-20) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-20. طلب المستخدم تدقيق تراكم البيانات والاستقرار عند التشغيل المتواصل لأشهر (تسريب ذاكرة/عمليات/ملفات، تعليق، إغلاق آمن، تنظيف دوري) وإصلاح ما يلزم دون الإضرار بالميزات. أظهر التدقيق مشكلات مؤكدة في مسارات متكررة: (1) `ClipboardWindow` و`NotepadWindow` كانا يكتبان ملفاً مؤقتاً ثابت الاسم أثناء الحفظ ويمكن أن يتداخل حفظان أو يبقى `.tmp` بعد الفشل، فأُضيف `SaveGate` ورقم جيل `_saveVersion` وملف مؤقت فريد `clipboard.json.<version>.tmp`/`notes.json.<version>.tmp` مع استبدال ذري وتنظيف في `finally` وتقليم ملفات `.tmp` الأقدم من 5 دقائق عند التحميل، مع فحص `WindowLifecycle.IsClosingOrClosed` بعد التحميل غير المتزامن؛ ونُظِّفت صور الحافظة اليتيمة عند التحميل. (2) `Output` كان ينشئ مجلدات `%TEMP%\Adawat\<guid>` ولا يتتبعها ولا يزيل البقايا القديمة، فأُضيف سجل `ActiveTempFolders` يُلغى تسجيله في `TempFolder.Dispose`، و`CleanStaleTemp`/`MaybeCleanStaleTemp` يحذف بأفضل جهد مجلدات `%TEMP%\Adawat` التي مرّ عليها أكثر من 24 ساعة (عدا النشطة)، و`Screenshot_*.png` الأقدم من 7 أيام، و`preview-*.m4a` و`adawat-restore-*` و`adawat-sensors-*.xml` الأقدم من 24 ساعة، بلا مساس بالملفات الأخرى؛ وفي `ScreenCapture` صار `CaptureVirtualScreen`/`CaptureRegion` يحرران موارد GDI (`SelectObject`/`DeleteObject`/`DeleteDC`/`ReleaseDC`) في `finally`، وأُضيف مؤقّت الساعة في `AlertMonitor` يشغّل `Task.Run(Output.MaybeCleanStaleTemp)` دورياً كل ساعة ليعمل التنظيف خلال التشغيل الطويل حتى دون فتح أدوات تستخدم المجلد المؤقت. (3) `WasapiCaptureSession` كان `Dispose` قد يحرر `_ready`/`_cancel` بينما خيط الالتقاط ما زال يستخدمهما، فصار التحرير مرة واحدة (`_resourcesDisposed`) ومتزامناً مع `_startFinished` وخيط الالتقاط، مع التقاط `ObjectDisposedException` عند الإلغاء/الإيقاف، ولا يُحرَّر المورد في `Dispose` إلا بعد انتهاء الخيط أو إذا لم يبدأ. (4) `OfflineTranslationProvider` كان يحتفظ بكل نماذج ONNX المحمّلة بلا حد ويكمل التحميل الفاشل بترك جلسات/`SessionOptions`/`SemaphoreSlim` بلا تحرير، فصار الكاش LRU بحد أقصى نموذجين مع عدّ مراجع `Refs` و`LastUsed` و`Retired` و`_retired`، يُحرَّر النموذج عند انتهاء آخر استخدام أو عند `Dispose`، ويُنظَّف كل ما أُنشئ عند فشل التحميل، مع تحرير `Release` في `finally` لـ`TranslateAsync` و`WarmupAsync`. (5) `TranslationPackStore.DownloadAsync` كان يترك `CancellationTokenSource` المرتبط بكل تنزيل بلا تحرير و`runtime.Task` قد يبقى مشيراً إلى مهمة مكتملة، فصار الـCTS يُحرَّر في `finally` وتُمسح `runtime.Task`/`runtime.Cancel` إذا كانتا تشيران إلى المهمة نفسها. (6) `PreviewPlayer` كان يترك `MediaPlayer` مفتوحاً ولا يلغي الرسم المعلّق عند `Stop` ولا يحذف ملف المعاينة المؤقت، فصار `IDisposable` يلغي `_pending` ويغلق المشغّل ويحذف فقط ملف `%TEMP%\Adawat\preview-*.m4a` الذي يملكه (لا يمس ملف المستخدم الأصلي في معاينة Bleep)، ويستدعي `ChannelsWindow`/`BleepWindow` عند `Closed` الدالة `preview.Dispose()`. (7) `SensorHelperRuntime` صار يحمي دورة حياة `PresentMon` بقفل `PresentMonGate` حول البدء/الإيقاف وقراءة `_fpsOn`/`_presentMon`، وينظّف عملية `PresentMon` (kill/wait/dispose) عند فشل البدء أو `BeginOutputReadLine`، ويتجاهل مؤقّت الخمول بعد `_shutdown`، ويمنع تكرار `StopAndEnsureExit` بمفتاح `Interlocked.Exchange(ref _exitRequested, 1)`، ويقتل ويحرر `_pawnioInstaller` في `finally` لـ`Run` مع بقاء سلسلة إغلاق المساعد. بقي سلوك السجلات (تدوير `adawat.log` عند 2MB)، والنسخ الاحتياطي وتقليمه، و`NetworkMonitor`/`NetworkProcessMonitor`، و`SystemMonitor`/`StorageMetrics`، و`SensorBridge`، و`MusicArt` (حد 64)، و`AlertNotifier`، و`Theme.Tints` بالمراجع الضعيفة، وإلغاء الاشتراكات في `Closed`، و`RestoreAsync`/`MediaOps.Encode` وتنظيفهما لـstaging/المخرجات الفاشلة كما هي. التحقق: البناء Release بـ0 أخطاء (بقيت تحذيرات الأساس `NU1900` و`CS0108` و`IL3000` و`CS9336`)؛ اختبار نواة مؤقت (`AuditCheck`) خرج `checks=33 failures=0`: حذف المجلدات/المعاينات/لقطات الشاشة/بقايا الاستعادة والحساسات القديمة مع إبقاء الحديث والملفات غير المتعلقة وحماية المجلد النشط، و5 دورات تنزيل ملغاة لـ`TranslationPackStore` أكدت مسح `Task`/`Cancel` وعودة الحالة `NotInstalled`، و`Dispose` آمن. لم تُقتل أي عملية Adawat حية ولم تُمس `%APPDATA%\Adawat` الحية ولا `Docs/bluetooth-send-investigation-notes.md`، وحُذفت مخرجات الاختبار المؤقتة، والتغييرات غير مُودَعة. النشر في المكان لم يُنفَّذ لأن نسخة `publish\Adawat.exe` الحية تعمل؛ يلزم إغلاقها قبل إعادة النشر ثم التحقق الحي في T-69. (S-187، والتحقق الحي في T-69.)

---

## [إصلاح] — إزالة علامة `<` من قيم سرعات الشبكة الصغيرة في شريط المهام والنافذة العائمة للألعاب (2026-12-20) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-20. اشتكى المستخدم من ظهور علامة `>` (وهي فعلياً `<` قبل القيمة) أحياناً في ويدجت الشبكة بشريط المهام وفي شريط قياس الرفع/التنزيل بالنافذة العائمة للألعاب، تظهر وتختفي مع الحركة. السبب في `NetworkFormat` (من S-174): كانت القيم الموجبة الأصغر من وحدة العرض تُنسَّق ببادئة `<` مثل `<1 B/s` و`<0.01 KB/s` و`<0.01 MB/s` و`<1B` و`<0.1K` و`<0.1M` عبر `Tiny`/`TinyCompact`، فتظهر العلامة فقط عند وجود حركة ضئيلة وتختفي عند الصفر (`0 B/s`/`0B`). الإصلاح: أُزيلت البادئة و`Tiny`/`TinyCompact`، وصار أصغر معدل موجب يُقرَّب إلى أصغر قيمة معروضة بلا رمز زاوية: في `Rate` يعطي `1 B/s` للوحدات الاختيارية Bytes و`Math.Max(value/step, 0.01)` للـKB/s والـMB/s الصريحة و`1 B/s` لما دون 1 في التلقائي، وفي `CompactRate` يعطي `1B` و`0.1K`/`0.1M` للوحدات الصريحة و`1B` لما دون 1 في التلقائي، مع بقاء الصفر `0 B/s`/`0B` وعدم تغيير أي وحدة أو أساس (Decimal/Binary). التحقق: البناء Release بـ0 أخطاء (بقيت تحذيرات الأساس `NU1900` و`CS0108` و`IL3000` و`CS9336`)؛ اختبار نواة مؤقت (`NetworkFormatCheck`) خرج `checks=6520 failures=0` وشمل قيماً دقيقة متوقعة لكل الوحدات والأساسين والتلقائي وفحصاً عشوائياً لـ401 معدل ×4 وحدات ×2 أساس في `Rate` و`CompactRate` بلا أي `<` أو `>`؛ ونُشر الناتج الأحادي إلى مجلد مؤقت (لأن نسخة `publish\Adawat.exe` كانت تعمل وقتها) فأنتج 36 ملفاً (683,015,719 بايت) و3 ملفات في `tools\` مع `ffmpeg -version` (`n8.1.4-43-gfc652537fd`)، ولُقطت من النشر المؤقت بملف تعريف مؤقت: `taskbar-network-panel` (33483 بايت) و`sensor-overlay` (25423 بايت) و`network` (117285 بايت) بلا `<` ولا `>`؛ وحُذف مجلد النشر المؤقت. لم تُقفل نسخة Adawat الحية ولم تُمس `%APPDATA%\Adawat` الحية ولا `Docs/bluetooth-send-investigation-notes.md`، ولم يُلمس فرق `Floats.cs:238` غير المتعلق، والتغييرات غير مُودَعة. (S-186، والتحقق الحي في T-68.)

---

## [إصلاح] — تدقيق مظهر الثيمين وإصلاح تبديل الألوان والخطوط والزوايا وإطار النوافذ حياً (2026-12-20) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-20. كشف تدقيق ساكن لتبديل الثيم الحي أن عناصر كثيرة كانت تلتقط قيماً ثابتة من `Theme.*` عند البناء فلا تتحدث عند التبديل بين Paper & Ink/Graphite Pro أو الفاتح/الداكن. الإصلاح: في `Theme.cs` أُضيفت `AccentTint(int)`/`InkTint(int)`/`SurfaceTint(int)` لفرش شفافة حية تُتتبَّع بمراجع ضعيفة وتُحدَّث في `UpdateTints()` أثناء `Theme.Apply`، مع بقاء تعديل الفرش الحية ونشر اللقطات المجمّدة في `Theme.Publish()`؛ وفي `UI.cs` أُضيف `Font<T>(...)` عبر `SetResourceReference` لـ`Control`/`TextBlock`/`FlowDocument`/`TextElement` وحُوِّلت كل التقاطات `FontFamily = Theme.Font/Display/LabelFont` إليه، وأُضيف `RefreshWindowFrame(Window)` لإعادة `Native.RoundCorners` و`Native.DarkTitleBar` لكل نافذة مفتوحة (وصار `RefreshOpenWindows` يحدّث نوافذ `ToolWindow` وغيرها ويعيد رسم الأشجار)، وحُوِّلت التقاطات الزوايا `CornerRadius = Theme.*Radius` إلى `.Radius("Theme.Radius...")`. في `LiveTranslateBoxWindow` يُستدعى `UI.RefreshWindowFrame` عند `SourceInitialized` وتتبدّل خلفية الترويسة والسطح والخط والزاوية حياً؛ وفي `TextOverlayWindow` صارت فرش التحديد `Theme.AccentTint(...)` ويُزامَن لون ظل التمرير عبر `Theme.Changed` مع إلغاء الاشتراك عند `Closed`؛ وفي `VisualizerWindow` و`QrWindow` يُزامَن اللون الافتراضي/نهاية التدرج مع الأكسنت عبر `Theme.Changed` حتى يختار المستخدم لوناً؛ وفي `AudioWindows` و`Timeline` صارت فرش الموجة/المسار من `Theme.AccentTint(0xD9)`/`Theme.InkTint(0x59)`/`Theme.InkTint(0x0D)` واستُخدم `Theme.SmallRadiusValue` في الرسم المخصص؛ وحُوِّلت بقية النوافذ والمستندات (`DocumentViewer`/`FlowKit`/`FlowChunksView`/`MathText`/`MarkdownViewer`/`NotepadWindow`/`ClipboardWindow`/`SpellCheckWindow`/`TranslationWindow`/`MusicWindow`/`FloatDialogs`/`Floats`/`Hud`/`SensorOverlay`/`SensorPopup`/`AlertNotifier`/`OrderList`/`WelcomeWindow`/`QuickLauncherWindow`/`WheelWindow`/`QuickWheelWindow`/`MediaKit`/`VideoWindows`/`RegionTranslateWindow`/`QrResultWindow`/`ScreenshotPreviewWindow`/`ScrollingCaptureWindow`/`ScreenRecording`/`SettingsWindow`/`Snapshots`) إلى المراجع الحية. التحقق: بناء Release بـ0 أخطاء (بقيت تحذيرات الأساس `NU1900` و`CS0108` و`IL3000` و`CS9336`)؛ اختبار WPF مؤقت بـ`ADAWAT_PROFILE_DIR` مؤقت خرج `ALL PASSED` (28 فحصاً) وغطى تبديل Paper/Light ↔ Graphite/Dark للخطوط في `TextBlock`/`TextBox`/`FlowDocument`/عنوان `ToolWindow`، وزوايا `Theme.RadiusSmall`/`Theme.RadiusMedium` الحية، وخلفية `ToolWindow` الحية، وزوايا الصندوق الحي، وفرش `AccentTint`/`SurfaceTint`/`InkTint` وتغيّرها وعودة الثيم، مع فتح نوافذ `qr` و`settings` أثناء التبديل؛ ولُقطت 11 نافذة في الثيمين (`paper`/`graphite`) بنجاح (منها `settings` 84741/88243 بايت) ولقطة `settings` من مجلد النشر خرجت 0 (88243 بايت)؛ وأُعيد النشر الذاتي الأحادي إلى `publish`: 36 ملفاً (683,015,775 بايت، `Adawat.exe` 180,017,034 بايت) و3 ملفات في `tools\` مع `ffmpeg -version` (`n8.1.4-43-gfc652537fd`) والقواميس والتراخيص والمكتبات الأصلية، مع تأكيد وجود رموز الإصلاح الجديدة داخل `Adawat.exe`. لم تُمس `%APPDATA%\Adawat` الحية ولا النسخ الحية ولا `Docs/bluetooth-send-investigation-notes.md`، ولم يُعَد تغيير المسافات غير المتعلق في `Floats.cs:238`، والتغييرات غير مُودَعة. (S-185، والتحقق الحي في T-67.)

---

## [إصلاح] — ترجمة الكلمات القصيرة من الإنجليزية إلى العربية (missing `>>ara<<` language token) (2026-12-20) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-20. سبب فشل ترجمة `play` و`apple` والكلمات القصيرة من الإنجليزية إلى العربية أن موديل `opus-mt-en-ar` متعدد أهداف العربية ويتطلب حسب بطاقة Helsinki-NLP الرسمية توكن لغة هدف في بداية الجملة بصيغة `>>id<<`؛ والتوكن القياسي للعربية `>>ara<<` موجود في `tokenizer.json` بمعرّف `4`. كان `MarianTokenizer.Encode` يرمّز نص المستخدم فقط فيدخل الموديل `[▁play, </s>]` بدلاً من `[>>ara<<, ▁play, </s>]`، فتنهار الكلمات القصيرة (`play` فارغ، `apple` ← `انج`، `cat` ← تكرار `ط`، `book` فارغ) وتتأثر الجمل الأطول أيضاً (`an apple a day...` مشوّهة). الإصلاح: أُضيف حقل اختياري `TargetLanguageToken` إلى `TranslationPack` وضُبط `>>ara<<` لحزمة `en-ar` فقط في `TranslationPackData.cs`، وأُضيف `MarianTokenizer.FindTokenId` للبحث عن معرّف القطعة الدقيق، و`OfflineTranslationProvider` يحوّل الوسم إلى معرّف (`4`) ويضعه أول تسلسل المصدر قبل `</s>` مع احتساب مقعد الوسم في تقسيم الأسطر الطويلة (`ChunkLine`)؛ بقيت `ar-en` وبقية الحزم بلا وسم لأنها أحادية الهدف. التحقق باختبار نواة مؤقت يستخدم `TranslationService`/`OfflineTranslationProvider` مع الحزم المثبتة: `en-ar` أعطى `play→العب` و`Play→شغل` و`apple→تفاحة` و`Apple→التفاح` و`cat→قطة` و`hello→مرحباً` و`book→كتاب` و`pen→قلم` و`water→الماء` و`go→إذهب` و`the apple→التفاحة` و`an apple→تفاحة` و`I play football→أنا ألعب كرة القدم` و`an apple a day keeps the doctor away→تفاحة في اليوم تبقي الطبيب بعيدا`، وبقيت `ar-en` سليمة (`تفاحة→Apple.` و`العب→Play.`)؛ والبناء Release بـ0 أخطاء (بقيت `NU1900` و`CS0108` و`IL3000` و`CS9336`)، وأُعيد النشر الذاتي الأحادي إلى `windows\src\Adawat.App\bin\Release\net10.0-windows10.0.22621.0\win-x64\publish` بعد التأكد من عدم وجود نسخة Adawat تعمل: 36 ملفاً (683,014,891 بايت، `Adawat.exe` 180,017,034 بايت) و3 ملفات في `tools\` مع `ffmpeg -version` (`n8.1.4-43-gfc652537fd`) ولقطة `recorder` بملف تعريف مؤقت خرجت بالرمز 0 (102398 بايت). لم تُمس `%APPDATA%\Adawat` الحية ولا النسخ الحية ولا `Docs/bluetooth-send-investigation-notes.md`، والتغييرات غير مُودَعة. (S-184، والتحقق الحي في T-66.)

---

## [إصلاح] — تكرار شريط مهام Windows بين شرائط اللقطة الطويلة بسبب تغيّر أيقونات الساعة/المؤشرات (2026-12-19) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-19. سبب تكرار شريط المهام في اللقطة الطويلة التي أرسلها المستخدم (`1920×1316` بارتفاع إطار 1066 وشريط مهام ثابت 36 صفاً `1030..1065` وإزاحات `83/84/83`) أن كشف الهامش الثابت كان يقبل السطر فقط إذا تغيّر فيه ≤1% من البكسلات؛ لكن صفوف شريط المهام الثابتة تحتوي ساعة/أيقونات/مؤشرات حية تتغيّر بنسبة تصل إلى 1.7% بين إطارين، ففشل الكشف أو اكتشف جزءاً من الشريط فقط، فبقيت صفوف المهام داخل منطقة المحتوى وأُضيفت مع كل شريط جديد فظهرت أشرطة مهام متكررة. أُعيدت كتابة `ScrollStitcher.DetectMargins` في `windows/src/Adawat.Core/Images/ScrollStitcher.cs` ليفحص الحواف الدائمة على مستوى السطر/العمود مقارنة بين أول إطارين: تُقبل الأسطر ذات الحواف الثابتة (أيقونات/نصوص/إطارات) بنسبة تطابق ≥60%، وتُقبل صفوف القياس الصامتة التي تغيّر ≤2% من بكسلاتها (مثل أرقام الساعة والمؤشرات) داخل الشريط، مع حشو فارغ عند الحافة الخارجية وشرط تطابق الحشو الداخلي مع حافة الشريط لئلا تُبتلع صفوف صفحة فارغة فوق شريط المهام، وجسر قصير بين مجموعات الأيقونات؛ ويُشترط على الشريط كله ≥24 حافة ثابتة و≥55% تطابقاً وإلا يُلغى الهامش كاملاً. صار اتجاه الحافة بحسب اتجاه التمرير (تمرير عمودي يقارن البكسلات المتجاورة أفقياً، وأفقي يقارنها عمودياً) لتفادي حواف وهمية عند حدود الأشرطة الجانبية. التحقق: اختبار مؤقت (`ScrollDyn`) شمل حالة واقعية `1920×1066` بشريط مهام 36px ثابت مع أيقونات ونصوص ساعة/مؤشرات متغيرة وإزاحات `83/84/83` فخرج `1920×1280` مطابقاً بالبكسل، إضافة إلى جميع اختبارات الرؤوس/التذييلات الديناميكية والثابتة والأشرطة الجانبية والصفحات المتفرقة (بما فيها 12 بذرة عشوائية دون هوامش وهمية) والتراجع والحدود والتكرار الملتبس، وكلها `ALL PASSED`. البناء Release بـ0 أخطاء (بقيت `NU1900` و`CS0108` و`IL3000` و`CS9336`)، وأُعيد النشر الذاتي الأحادي إلى `windows\src\Adawat.App\bin\Release\net10.0-windows10.0.22621.0\win-x64\publish` بعد التأكد من عدم وجود نسخة Adawat تعمل: 36 ملفاً (683,010,475 بايت، 651.4MB) و3 ملفات في `tools\` مع `ffmpeg -version` يعمل ولقطة `recorder` بملف تعريف مؤقت خرجت 0 (102398 بايت). لم تُمس `%APPDATA%\Adawat` الحية ولا النسخ الحية ولا `Docs/bluetooth-send-investigation-notes.md`، والتغييرات غير مُودَعة. (S-183، والتحقق الحي في T-65.)

---

## [إصلاح] — تدقيق دقة اللقطة الطويلة/العريضة ومطابقة التداخل والهوامش الثابتة (2026-12-19) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-19. روجعت دقة مسار اللقطة الطويلة/العريضة (`ScrollStitcher.cs` و`ScrollingCaptureWindow.cs` و`ScreenCapture.cs`): في `ScrollStitcher.LineLooksSame` صار فحص الخط الثابت يمسح كل بكسل عبر السطر (بسماح `max(8, extent/100)` بكسل مختلف فقط) بدل 64 نقطة متباعدة كي لا تختفي كلمة صغيرة أو أيقونة؛ وفي `FindShift` صار المسح الخشن يستخدم 12 عيّنة عرضية والتحقق الكثيف `Clamp(4096/length, 16, 48)` عيّنة، فتُكتشف الإزاحات الصغيرة (7px) والأسطر الرفيعة بثبات؛ وفي `ScreenCapture.cs` يتتبّع `SnippingOverlayWindow.InsideToolbar` أيضاً `FrameworkContentElement.Parent` فلا يبدأ السحب عند النقر على عناصر داخل الشريط. التحقق: اختبار نواة مؤقت (`ScrollTest` بـBgra32 اصطناعي) خرج `ALL PASSED` وشمل التخييط العمودي الدقيق (900×1980، 5 إطارات) والأفقي (2280×700، 4 إطارات)، والتراجع الدقيق إلى 1570/1820 مع بقاء الإطار الأول، وإزاحات 7px، وإزاحة 652px قرب الحد الأقصى (900×1352)، و`NoMovement` للإطار المطابق و`NoOverlap` لعدم التداخل/النمط المتكرر الملتبس و`LimitReached` دون تغيير، والرؤوس الثابتة (40/80/120/200 مع إزاحات 180/300/450)، والتذييلات الثابتة (40/80/120 عند 300، و40/120 عند 450، و80 عند 450 مع طيّ صف خلفي فارغ متطابق واحد كنتيجة 900×1069 وهي بادئة متصلة دقيقة)، ورأس+تذييل، وأشرطة جانبية ثابتة يميناً ويساراً بعرض المستند الصحيح، وصفحة متفرقة (300/320/280)، و`FrameLooksSame` (مطابق نعم، حركة 6px لا). البناء Release بـ0 أخطاء (بقيت `NU1900` و`CS0108` و`IL3000` و`CS9336`). أُعيد النشر الأحادي الذاتي لأحدث المصادر مباشرة إلى مجلد `publish` بعد إغلاق نسخة Adawat الحية: 36 ملفاً (651.4MB) و3 ملفات في `tools\` ببصمات مطابقة للمصدر و`ffmpeg -version` يعمل، ولقطة `recorder` من مجلد النشر خرجت 0 (102398 بايت). لم تُمس `%APPDATA%\Adawat` الحية ولا النسخ الحية ولا `Docs/bluetooth-send-investigation-notes.md`، وتبقى التغييرات غير مُودَعة، وتغيير المسافات في `Floats.cs` سطر 238 ليس من هذا العمل ولم يُعَد. (S-182، والتحقق الحي في T-62.)

---

## [إصلاح] — تحسين شريط مؤقّت التسجيل العائم واختيار الميكروفون وإخفاء نافذة التسجيل فوراً (2026-12-19) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-19. في `windows/src/Adawat.App/ScreenRecording.cs` صار شريط التحكم العائم `RecordingControlBar` أصغر حجماً (حشوة `9,5,7,5`، نقطة 7px، خط المؤقّت 11 وحدّه الأدنى 38، حالة 10.5، وزر Stop مضغوط `compact` في `UI.DangerButton`/`DangerButtonStyle` بحشوة `8,3` وارتفاع أدنى 22) وقابلاً للسحب من أي موضع غير زر Stop عبر `DragMove` مع مؤشّر `SizeAll` دون أن يعيد `PlaceBar` تثبيته بعد التحميل؛ ونافذة `ScreenRecorderWindow` تخفي نفسها فوراً (`Hide()` ثم `Close()`) وتنتظر 160ms قبل `ScreenRecording.StartAsync` حتى لا تظهر نافذة الإعدادات في بداية الفيديو، مع منع بدء مزدوج أثناء الانتظار. وأُضيف اختيار الميكروفون: `AudioDevices.Microphones()` و`MicrophoneDevice` في `Adawat.Core/Media/WasapiCapture.cs` يعدّدان نقاط الالتقاط النشطة عبر WASAPI (`IMMDeviceEnumerator.EnumAudioEndpoints` و`IMMDeviceCollection` و`IPropertyStore` لاسم الجهاز) ويعرضهما `UI.Picker` مع خيار «System default» في نافذة المسجّل، و`RecordingOptions.MicrophoneId` و`WasapiCaptureSession` يفتحان الجهاز المحدد عبر `GetDevice` مع رجوع تلقائي إلى الجهاز الافتراضي إن اختفى المحدد عند البدء، وتظهر رسالة الخصوصية الواضحة عند `E_ACCESSDENIED` (إعدادات Windows ← الخصوصية والأمان ← الميكروفون ← السماح لتطبيقات سطح المكتب) وتُعرض تحذيرات الصوت في إشعار النهاية. التحقق: البناء Release بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)؛ اختبار نواة مؤقت عدّد 4 ميكروفونات نشطة والتقط 900ms من الافتراضي والمحدد بنجاح (Conexant الداخلي ومزيج ستيريو وCABLE Output، وHeadset البلوتوث بلا حزم)، وتسجيل MP4 فعلي بـMicrophone (افتراضي ومحدد) وSystem وBoth أنتج H.264 + AAC وتحقّق ffprobe من المسارين، ولقطة `recorder` بملف تعريف مؤقت خرجت بالرمز 0 (102398 بايت)؛ وأُعيد النشر الذاتي الأحادي إلى مجلد مؤقت مرتين متتاليتين (36 ملفاً و3 في `tools\` في كل مرة، وطابقة بصمة FFmpeg) مع لقطة من مجلد النشر (102398 بايت) دون إغلاق نسخة Adawat الحية التي كانت تقفل `publish\Adawat.exe`؛ لم تُمس `%APPDATA%\Adawat` الحية ولا النسخ الحية ولا `Docs/bluetooth-send-investigation-notes.md`، والتغييرات غير مُودَعة. (S-181، والتحقق الحي في T-64.)

---

## [تعديل] — ضمان تضمين FFmpeg في البناء والمثبّت وإصلاح تنزيله (2026-12-19) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-19. صار FFmpeg مضموناً في كل بناء ونشر وليس اختيارياً: أُضيف في `windows/src/Adawat.App/Adawat.App.csproj` مسار `AdawatFfmpegDir` حسب `RuntimeIdentifier` (الافتراضي `win-x64`) وعناصر نسخ `ffmpeg.exe` و`ffprobe.exe` و`LICENSE.txt` إلى `tools\` بجانب `Adawat.exe` في الإخراج والنشر، وهدف `VerifyBundledFfmpeg` قبل `Build;Publish` يفشل برسالة واضحة إذا غابت الملفات بدل إنتاج نسخة مسجّل شاشتها معطّل. وفي `windows/tools/build-installer.ps1` صار تنزيل FFmpeg تلقائياً لأي معمارية ناقصة قبل النشر، ويتحقق من وجود الملفات الثلاثة في `tools\` بعد النشر قبل تشغيل Inno Setup. وأُصلح `windows/tools/fetch-ffmpeg.ps1` بعد أن أصبح الإصدار المثبت القديم `n8.1.3-18-g46d899d7a0` غير متاح (404 من GitHub): التثبيت الجديد `n8.1.4-43-gfc652537fd` من `FFmpeg-Builds/FFmpeg-Builds` إصدار `autobuild-2026-12-18-12-47` مع التحقق من SHA-256 للملفين `win-x64` و`win-arm64`، وتنزيل قابل للاستئناف عبر `curl.exe --continue-at -` وإعادة المحاولة، وبديل تلقائي لأحدث نسخة 8.1 GPL عند عدم توفر الإصدار المثبت، واستخراج `ffmpeg.exe`/`ffprobe.exe`/`LICENSE.txt` مباشرة من الأرشيف دون فكّه كاملاً وحذف الأرشيف بعد النجاح. حُدِّثت `Docs/THIRD-PARTY-NOTICES.md` و`Docs/README.md` و`Docs/README.ar.md` للنسخة والروابط والبصمات والسلوك الجديد. أُضيف `ExcludeFromSingleFile="true"` لملفات FFmpeg وهدف `ForceSingleFileBundleOnPublish` الذي يبطل كاش حزمة الملف الواحد قبل كل `dotnet publish --self-contained -p:PublishSingleFile=true`، بعد أن تبيّن أن عيباً في .NET SDK 10.0.402 كان يجعل النشر التالي (عندما يُتخطّى `GenerateSingleFileBundle` كأنه محدّث) يحذف من مجلد النشر كل ما استُبعد من الحزمة الأحادية (ومن ضمنه `tools\` والمكتبات الأصلية والقواميس والتراخيص)؛ صار النشر الأول والثاني متتاليان ينتجان 36 ملفاً كاملاً مع `tools\ffmpeg.exe` و`ffprobe.exe` و`ffmpeg-LICENSE.txt`، وتشغيل `Adawat.exe --snapshot-window recorder` من مجلد النشر بملف تعريف مؤقت خرج 0 وأنتج لقطة 96817 بايت، وFFmpeg في النشر طابق بصمة المصدر. التحقق: تنزيل `win-x64` نجح وبصمته طابقت `f7127b25…` وفكّ الملفات إلى `windows\build\ffmpeg\win-x64`، والبناء Release نجح بـ0 أخطاء ونسخ `tools\ffmpeg.exe` و`ffprobe.exe` و`ffmpeg-LICENSE.txt` إلى `bin\Release`، وفحص المسار السلبي أكد أن البناء يفشل برسالة FFmpeg المفقود قبل التجميع؛ لم تُبنَ حزمة المثبّت هنا لعدم توفر Inno Setup، ولم تُمس `%APPDATA%\Adawat` الحية ولا النسخ الحية ولا `Docs/bluetooth-send-investigation-notes.md`، والتغييرات غير مُودَعة. (S-180، والتحقق الحي في T-63.)

---

## [إضافة] — لقطة طويلة/عريضة قابلة للتمرير ومسجّل شاشة كامل مع التقاط إطارات متكرر يدوي وآلي (2026-12-19) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-19. أُضيف إلى أداة لقطة الشاشة داخل `SnippingOverlayWindow` في `ScreenCapture.cs` وضعا **Long** (تمرير لأسفل) و**Wide** (تمرير لليمين) إلى جانب Normal، مع `ScreenCapture.VirtualScreenBounds()` لحدود سطح المكتب الافتراضي متعدد الشاشات و`PickRegion` لاختيار منطقة بدون لقطة، ونافذة عائمة غير طبقية (`ScrollingCaptureWindow.cs`) تستثني نفسها من الالتقاط عبر `WDA_EXCLUDEFROMCAPTURE` وتُلتقط أول إطار تلقائياً ثم تتيح **Capture Frame** يدوياً لالتقاط الإطارات واحداً بعد الآخر مع **Undo** و**Save & Preview** و**Cancel** و**Auto Scroll** (عجلة فأرة محاكاة عبر `SendInput` مع `FocusRegion` الذي يفحص عدة نقاط في المنطقة لتجاوز اللوحة الطبقية نفسها)، وتُخيّط الإطارات عبر `ScrollStitcher.cs` بمطابقة تداخل بكسل مع كشف عدم الحركة/عدم التداخل/حد الطول `30000` بكسل وقصّ الشريط الجديد فقط مع تراجع يزيل شريط آخر إطار؛ ويفتح `ScreenshotPreviewWindow.cs` الصور الطويلة/العريضة داخل `ScrollViewer` بدل تصغيرها. وأُضيف **Screen Recorder** (`ScreenRecording.cs`: نافذة `ScreenRecorderWindow` لاختيار Full Screen أو Region والعناصر عبر `PickRegion` وجودة Light/Balanced/High/Original وصوت None/System/Microphone/Both ومفتاح Show the cursor، وشريط تحكم علوي `RecordingControlBar` غير طبقي مستثنى من الالتقاط مع مؤقّت وزر Stop وEsc)؛ و`ScreenRecorder.cs` يشغّل `ffmpeg` المضمّن بـ`gdigrab` وH.264 إلى MKV مؤقت (Light حتى 720p/30fps/CRF28، Balanced حتى 1080p/30fps/CRF24، High حتى 1080p/60fps/CRF20، Original بالحجم الكامل/30fps/CRF18) ثم يقصّ/يدمج مع AAC 192k إلى MP4 في Downloads عند الإيقاف (`q` ثم مهلة 8s قبل الإجهاض) مع `faststart` و`Shutdown` يُنهي التسجيل عند الخروج؛ والصوت عبر `WasapiCapture.cs` (COM مباشر لـWASAPI shared mode: loopback من جهاز الإخراج الافتراضي و/أو الميكروفون الافتراضي إلى WAV مع حشو صمت لمحاذاة الزمن، ثم دمج `amix` عند Both وتحذير غير قاتل عند تعذر أي مصدر صوت). أُضيفت الأداة `record_screen` (`Catalog.Icons.Record = \uE714`) إلى `QuickWheelWindow` وSettings ← Tools وOrder (`quickMeta`) و`Settings.QuickToolIds`/`QuickToolsOrder` مع ترحيل `QuickToolsVersion < 5`، ولقطة `recorder` في `Snapshots.cs`. نجح `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). اختبار نواة مؤقت بملف تعريف `ADAWAT_PROFILE_DIR` مؤقت أثبت التخييط العمودي والأفقي والحد والتراجع وعدم الحركة/عدم التداخل (`STITCH OK`)، وترحيل الإعدادات من الإصدار 4 إلى 5 مع بقاء ترتيب الأدوات المفضّلة وإضافة `record_screen` في آخره (`SETTINGS OK`)، وتسجيل WAV loopback صالح (44100Hz stereo float، ~1.28s)، وتسجيل MP4 فعلي: بلا صوت (H.264 1280×720 30fps، 2.066s) ومع صوت النظام (H.264 + AAC 44100Hz stereo، 2.633s) وBoth (دمج صوت النظام مع تحذير رفض الميكروفون `E_ACCESSDENIED` في بيئة الاختبار) والميكروفون وحده (فيديو بلا صوت مع التحذير)؛ ولُقطت نافذة `recorder` بملف تعريف مؤقت وخرجت بالرمز 0. لم تُمس `%APPDATA%\Adawat` الحية ولا نسخ Adawat الحية ولا `Docs/bluetooth-send-investigation-notes.md`، والتغييرات غير مُودَعة بانتظار موافقة المستخدم. (S-179، والتحقق الحي في T-62.)

---

## [تعديل] — عجلات Convert وTools وActions بأيقونات فقط مثل العجلة السريعة (2026-12-18) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-18. حُذفت التسميات النصية من تحت الأيقونات في بتلات عجلات **Convert** و**Tools** و**Actions** (`Wheel/WheelWindow.cs`، الدالة `Label`) فصارت أيقونة فقط داخل بلاطة `36×36` بحشوة `8` وحجم متكيّف (`16.5` عند أكثر من 9 عناصر، `18` حتى 6، `20` لما دونها) تماماً مثل `QuickWheelWindow.RenderIcon`، مع بقاء أسماء العمليات في كبسولة المنتصف عند التأشير (`Draw` عبر `WheelLabel`). أُبقيت شارات الصيغ النصية (`Badge`) في عجلة Convert كما هي لأنها بديل الأيقونة لا نص تحتها. نجح `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، ولُقطت `convert` و`tools` و`actions` و`tools-hover` و`actions-hover` عبر `--snapshot-wheel` بملف تعريف `ADAWAT_PROFILE_DIR` مؤقت؛ أظهرت البتلات أيقونات وحدها متوسطة بلا قصّ، واسم العملية في المنتصف عند التأشير، ورُفعت أزرار التنقل (Shift/Ctrl/Alt) عن حافة العجلة بفارغ بصري بسيط عبر إزاحة العجلة `WheelShift=8` داخل النافذة مع تعويض موضع الفتح وإحداثيات التأشير. لم تُمس `%APPDATA%\Adawat` الحية ولا نسخ Adawat الحية ولا `Docs/bluetooth-send-investigation-notes.md`، والتغييرات غير مُودَعة بانتظار موافقة المستخدم. (S-178، والتحقق الحي في T-61.)

---

## [إضافة] — أداة ملتقط ألوان الشاشة (Color Picker) بأيقونة قطّارة في العجلة السريعة (2026-12-18) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-18. أُضيفت أداة **Color Picker** (`color_picker`) كأداة رابعة عشرة في نهاية العجلة السريعة بأيقونة القطّارة `\uEF3C` (`Catalog.Icons.Eyedropper`)، تُلتقط الشاشة الافتراضية كاملة في نافذة طبقية شفافة (`ColorPickerOverlay.cs`) دون تعتيم للحفاظ على دقة الألوان، ويُقرأ بكسل مؤشر الفأرة من نسخة `Bgra32`؛ أثناء التحويم تظهر عدسة تكبير 7×7 بحواف حادة (`WriteableBitmap` مع `NearestNeighbor`) ومربع اللون و`#RRGGBB` بخط Mono و`RGB r, g, b` في لوحة معاينة تتبع المؤشر وتنقلب/تُقيَّد داخل الشاشة عند الحواف، مع مؤشّر تصويب مخصص بدل مؤشر النظام وشريط تلميح علوي بأيقونة القطّارة. النقر الأيسر أو Enter ينسخ الـHEX إلى الحافظة (`Clipboard.CopyText`) مع نغمة `Sounds.Tick()` وإشعار HUD بالنجاح، ويمين الفأرة أو Esc يلغي. أُضيفت الأداة إلى `Settings.QuickToolIds` و`QuickToolsOrder` و`quickMeta` في صفحة Order وخانة Tools في Settings وقائمة العجلة السريعة، وترحيل `QuickToolsVersion < 4` يضيفها للملفات القديمة دون إعادة تفعيل ما عطّله المستخدم، وإعادة الافتراضيات تتضمنها تلقائياً. أُضيفت لقطة `color-picker` برسم سطح مكتب اصطناعي ولقطة `quick-wheel-hover-color` لاسم الأداة في المنتصف. نجح `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). اختبار مؤقت بملف تعريف `ADAWAT_PROFILE_DIR` مؤقت أكد الترحيل من الإصدار 3 إلى 4 وإضافة الأداة إلى الترتيب وتعطيلها/إعادة تفعيلها إلى النهاية وبقاء `QuickToolsVersion` بعد `ResetUserDefaults`، وتحويل الألفا إلى `#RRGGBB` بأحرف كبيرة، وقراءة بكسلات اللقطة الاصطناعية (`#E76F51` و`#2A9D8F`) ومطابقة `CurrentColor`؛ ولُقطت `color-picker` و`quick-wheel` و`quick-wheel-hover-color` و`settings-tools` و`settings-order` بملف تعريف مؤقت وخرجت بالرمز 0. لم تُمس `%APPDATA%\Adawat` الحية ولا نسخ Adawat الحية ولا `Docs/bluetooth-send-investigation-notes.md`، والتغييرات غير مُودَعة بانتظار موافقة المستخدم. (S-177، والتحقق الحي في T-60.)

---

## [إصلاح] — إعادة ترتيب تبويبات Settings وإصلاح Restore Defaults وإزالة سهم «>» من لوحة قياس الشبكة (2026-12-18) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-18. أُعيد ترتيب تبويبات **Settings** إلى: Appearance، Shortcuts، General، Tools، Taskbar، Order، Alerts، Network، Results، Compression، Translation، Backup، بحيث صار **Order** مباشرة بعد Taskbar بالفهرس 5، وGeneral في الأعلى، وBackup أخيراً بالفهرس 11؛ وحُدِّثت مصفوفة `pages` و`Show` في `SettingsWindow.cs` مع كل الفهارس الرقمية المرتبطة: لقطات `Snapshots.cs` (`settings-taskbar`=4، `settings-tools`=3، `settings-order`=5، `settings-alerts`=6، `settings-network`=7، `settings-translation`=10، `settings-backup`=11)، و`SensorOverlay.cs` (`Present(4)`)، و`ScreenTranslateOverlayWindow.cs` (`Present(10)`)، وقائمة Tray «Widget settings…» صارت تفتح صفحة Taskbar (4) بدل Appearance. ونُقلت إعادة تعيين التفضيلات إلى `Settings.ResetUserDefaults()` وأصبح زر **Restore Defaults** يعيد كل حقول المستخدم في `Settings` شاملةً ما كان ناقصاً: `FloatHotkey` و`QuickWheelHotkey` و`EnabledQuickTools` و`OcrLanguage` و`ImageQuality` و`ResizeMaxPixels` و`CompressImageMaxPixels` و`CompressVideoMaxHeight`، ويستدعي `GlobalHotkeys.Update()` بعد الاختصارات و`ClipboardHistory.Save(ClipboardHistory.Load())` لتطبيق حدّي الحافظة، مع إبقاء `TaskbarSensorsEnabled` و`HasSeenWelcome` و`LastWheelMode` و`QuickToolsVersion` وبيانات المستخدم الخارجية (الملاحظات والاختصارات والقواميس والحزم والنسخ الاحتياطية وقواعد جدار الحماية) دون لمس. وأُزيل سهم `\uE76C` من تذييل لوحة تحويم كبسولة الشبكة (**Open Network details**) في `TaskbarMonitorView.cs`، فلم يعد رمز `>` يظهر في لوحة قياس الشبكة بما فيها حالة «Measuring live traffic...»؛ السهم المتبقي `\uE76C` في `UI.cs` هو فقط مؤشّر القوائم الفرعية مثل **Taskbar widgets & sensors** ولا علاقة له بقياس الشبكة. نجح `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). اختبار نواة مؤقت بملف تعريف `ADAWAT_PROFILE_DIR` مؤقت أكد عودة كل الحقول المطلوبة بعد `ResetUserDefaults` وبقاء الحقول المحفوظة عمداً (`reset OK`)، ولُقطت بملف تعريف مؤقت لقطات `settings` و`settings-order` و`settings-taskbar` و`settings-alerts` و`settings-network` و`settings-tools` و`settings-translation` و`settings-backup` و`taskbar-network-panel` وخرجت بالرمز 0؛ أظهرت `settings-order` الترتيب الجديد (Order بعد Taskbar) وأظهرت `taskbar-network-panel` التذييل «Open Network details» بلا سهم. لم تُمس `%APPDATA%\Adawat` الحية ولا نسخ Adawat الحية ولا `Docs/bluetooth-send-investigation-notes.md`، والتغييرات غير مُودَعة بانتظار موافقة المستخدم. (S-176، والتحقق الحي في T-59.)

---

## [إضافة] — صفحة Order للترتيب بالسحب والإفلات للعجلة السريعة وشريط المهام والحساسات والطبقة العائمة (2026-12-18) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-18. أُضيفت صفحة **Settings ← Order** (الفهرس 11 بعد Backup) بأيقونة `\uE8CB` لترتيب أربع مجموعات بالسحب والإفلات عبر عنصر `OrderList` الجديد (صفوف مرقّمة بمقبض وأيقونة واسم، مؤشّر إدراج أعلى/أسفل الصف الهدف، نقل قبل/بعد، حالة فراغ، وإعادة رسم فورية للأرقام): **Quick Wheel** لكل الأدوات المفعّلة، **Taskbar strip** لشريط المهام الجذري (Network speeds أو Music player أو Sensors ككتلة واحدة)، **Sensors inside the taskbar box** داخل لوحة مستقلة لترتيب كل حساس مفعّل على حدة (CPU/Memory/GPU/FPS/Storage)، و**Sensor overlay** لكل وحدات الطبقة العائمة المفعّلة. تُعرض العناصر المفعّلة فقط في كل قائمة. أُضيفت في `Settings.cs` الحقول `QuickToolsOrder` و`TaskbarOrder` (`network`,`music`,`sensors`) و`TaskbarSensorOrder` (`cpu`,`ram`,`gpu`,`fps`,`storage`) و`OverlayWidgetOrder` (`cpu`,`ram`,`gpu`,`fps`,`storage`,`network`,`music`) بقيم افتراضية من معرّفات معروفة، مع `NormalizeOrder` الذي يوحّد حالة الأحرف ويتجاهل المعرّفات المجهولة والمكررة ويُلحق المفقود في النهاية ويحافظ على الافتراضات للملفات القديمة؛ و`MergeOrder`/`OrderEnabled`/`Reorder...` التي تحفظ المعرّفات المعطّلة ولا تفقدها؛ و`SetQuickToolEnabled` و`SetTaskbarWidgetEnabled` و`SetTaskbarSensorEnabled` و`SetOverlayWidgetEnabled` التي تُلحق أي عنصر يُعاد تفعيله بآخر الترتيب (بما فيه إعادة إظهار كتلة الحساسات في `TaskbarOrder` عند تفعيل أول حساس بعد تعطيلها كلها)، مع تحويل مفاتيح شريط المهام في Settings وTray إلى هذه الدوال. طُبّق الترتيب فوراً دون إعادة تشغيل: `QuickWheelWindow.LoadActiveItems` يرتّب الأدوات المفعّلة حسب `QuickToolsOrder` ويُلحق غير المذكور، و`OverlayWidgets.EnabledInOrder` و`SensorOverlayView.Configure`/`UpdateValues` يعرضان ويحدّثان الوحدات المفعّلة بترتيبها، و`TaskbarMonitorView` يضيف `ApplyRowOrder` لترتيب الشبكة والموسيقى وكتلة الحساسات بين النقطة و`⋯`، و`ApplySensorOrder` لترتيب الحساسات داخل كبسولة Unified Dock وGlyph Pills، ويعيد `FitSensors`/`ApplyVisibility` بحيث تبقى Network وMusic دائماً بعرضهما الكامل ولا تُطوى أبداً بينما يُضيق منفذ الحساسات ويُمرَّر أفقياً، ولا تُطوى كتلة الحساسات إلى `⋯` إلا عندما يقل المنفذ المتبقي عن `SensorMinWidth` (56 DIP)؛ ويعرض `OpenMoreMenu` العناصر المطوية بترتيبها المحفوظ، مع تحديث فواصل Unified Dock بحسب العناصر المرئية. نجح `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` بـ0 أخطاء (بقيت تحذيرات `NU1900` و`Hud.Style` فقط). اختبار نواة مؤقت (`ordertest` بملف تعريف `ADAWAT_PROFILE_DIR` مؤقت) نجح في: بقاء افتراضيات الملف القديم (`TaskbarGpu=true` فقط) كما هي؛ تطبيع ترتيب مخزّن فيه معرّفات مجهولة ومكررة وحالة أحرف مختلفة وحفظه مطبَّعاً؛ وإلحاق العنصر المعاد تفعيله بآخر الترتيب في Quick Wheel وNetwork وMusic وCPU وإعادة إظهار كتلة الحساسات عند تفعيل Memory بعد تعطيل كل الحساسات وتفعيل CPU في الطبقة العائمة. ولُقطت بملف تعريف مؤقت لقطات `settings-order` و`settings-taskbar` و`taskbar-dock` و`taskbar-dock-scrolled` و`taskbar-glyph` و`taskbar-focus` و`sensor-overlay` و`quick-wheel` بملفات إعداد افتراضية ومخصّصة (ترتيب معكوس/مخصص للحساسات والوحدات) وخرجت بنجاح. لم تُجرَ بعد تجربة سحب فعلية بالفأرة في الواجهة الحية؛ التحقق الحي منها في T-58. لم تُمس `%APPDATA%\Adawat` الحية ولا نسخ Adawat الحية ولا `Docs/bluetooth-send-investigation-notes.md`، والتغييرات غير مُودَعة بانتظار موافقة المستخدم.

---

## [إضافة وإصلاح] — دقة أدنى معدلات حركة البرامج، قائمة فرعية لوحدات Tray، ودليل ترحيب محدَّث (2026-12-18) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-18. تحسّنت دقة `NetworkProcessMonitor` في رصد الحركة الخفيفة جداً: استُبدل التنعيم الأسّي بنافذة متدحرجة مدتها نحو 1.0s تحتفظ بشرائح البايتات والفجوة الزمنية لكل برنامج، ويُحتفظ بأي معدل موجب مهما صغر بدل إخفائه عند `down + up < 1`، وتُضاف شرائح صفرية للبرامج المتوقفة لتتلاشى سرعتها إلى الصفر خلال نحو ثانية؛ وتُحسب بايتات اتصال TCP الجديد عند أول ظهور له (إن لم يكن عيّنة أساس) لالتقاط النقلات القصيرة التي تبدأ وتنتهي بين عيّنتين، مع تجاهل الفواصل الأقصر من 20ms وتوسيع بايتات الاتصال إذا امتدت فجوته الزمنية بسبب فشل قراءة ESTATS لعيّنة، وبقاء حراسة 64 TiB و25 GB/s. أُضيف تتبّع مستقل لجاهزية IPv4 وIPv6: أول قراءة ناجحة لكل عائلة تؤسس خطوط أساسها فقط دون احتساب عمر الاتصالات القائم كحركة جديدة، وفشل عائلة وحدها يبقي خطوط أساسها ويقتصر التنظيف على العائلة الناجحة، وفشل العائلتين معاً يعيد `ready=false` ويمسح القمة دون تقديم آخر طابع زمني أو فقدان السجل وخطوط الأساس. أُضيف في `NetworkFormat` تنسيق صريح للقيم الموجبة الدقيقة: `Rate` يعرض `<1 B/s` لما دون 1 بايت/ث و`<0.01 KB/s`/`<0.01 MB/s` (و`KiB`/`MiB` للقاعدة الثنائية) لما دون أصغر قيمة يعرضها الوحد، و`CompactRate` يعرض `<1B` و`<0.1K` و`<0.1M`؛ ويبقى الصفر `0 B/s`/`0B`. اشترك `TaskbarMonitorView` في حدث `NetworkMonitor.Sampled` وأعاد تحديث الكبسولة ولوحة التحويم عبر `Dispatcher.BeginInvoke` بعد كل عيّنة مع إلغاء الاشتراك في `Stop()`. أُضيف `UI.MenuSubmenu` وقالب موحّد لـ`MenuItemStyle` يتضمن `PART_Popup` مربوطاً بـ`IsSubmenuOpen` وبطاقة فرعية متوافقة مع الثيم وخلفية `Theme.Surface` وحد `Theme.LineStrong` و`ScrollViewer` و`ItemsPresenter` وسهماً `\uE76C` بخط `Theme.Icons` يظهر فقط عند وجود عناصر؛ وجُمعت مفاتيح وحدات شريط المهام السبعة و**Sensor values** في قائمة فرعية واحدة باسم **Taskbar widgets & sensors** بأيقونة `\uE7F4` وأُزيل العنوان المسطّح **Taskbar widgets** فصار جذر قائمة Tray أقصر. أُعيدت كتابة دليل الترحيب (`WelcomeWindow.cs`) بأربع صفحات قصيرة تعكس التطبيق الحالي (المقدمة، شريط المهام، الأدوات والملفات، الختام)، وأُزيلت صفحة التمرين على صورة والتلميحات الحيّة للوحة المفاتيح وصفحة التفضيلات القديمة وتوليد `Practice Photo.png` عبر ImageMagick، وصار شعار Quick Wheel بالأيقونة `\uE71D` وأيقونة الإتمام `\uE73E`، وحُدِّثت اللقطات `welcome0`–`welcome3`. نجح `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` بـ0 أخطاء. اختبار النواة المؤقت (`netproctest` بملف تعريف مؤقت) نجح في 23 تحقق تنسيق (منها `<1 B/s` و`<0.01 KB/s` و`<0.1K`) وفي اختبار حي لتنزيل مقيّد ظهر `ready=False top=0` أولاً ثم `netproctest.exe` بمعدلات موجبة، ثم بعد انتهاء التنزيل 4 تكّات `ready=True count=0` (تلاشي تدريجي إلى الصفر)، ثم `Reset` أعاد `ready=False top=0`، وتجاهل حركة loopback على IPv6. اختبار WPF مؤقت بواجهة STA أكد وجود `PART_Popup` وفتحه عند `IsSubmenuOpen=true` وظهور السهم بخط الأيقونات وربط نقر العناصر الفرعية وتوليدها (`failures=0`)، وفحص قائمة `Tray.AppMenu` الحقيقية أظهر 16 عنصراً جذرياً بينها قائمة فرعية واحدة **Taskbar widgets & sensors** بتسعة عناصر (7 مفاتيح + فاصل + Sensor values) وفُتحت ولُقطت بنجاح (220×249). لُقطت `tray` و`welcome0`–`welcome3` و`taskbar-network-panel` بملف تعريف مؤقت وخرجت بالرمز 0. القياس ما زال TCP فقط (IPv4/IPv6) ويستبعد loopback؛ UDP لكل برنامج وغير المرئي بين العيّنات غير متاح دون صلاحيات مدير، ولم يُتحقق من IPv6 الخارجي لعدم توفره في البيئة. لم تُمس الإعدادات أو البيانات الحية ولا نسخ Adawat الحية ولا `Docs/bluetooth-send-investigation-notes.md`. التحقق الحي من فتح القائمة الفرعية وتأكيد القيم الدقيقة أمام حركة فعلية بيد المستخدم في T-57، ويبقى تحقق التحويم/النقر الحي في T-56.

---

## [إضافة] — لوحة تحويم الشبكة تعرض أعلى ثلاثة برامج استهلاكاً للإنترنت (2026-12-18) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-18. استُبدل التلميح النصي الثابت لكبسولة الشبكة في شريط المهام بلوحة تحويم WPF مخصّصة تُفتح بعد تأخير 110ms وتُغلق بعد مهلة 160ms تسمح بالانتقال بين الكبسولة واللوحة، وتعرض بيانات الشبكة السابقة كلها (اسم المحوّل، سرعتا التنزيل والرفع، ومجموعا اليوم ↓/↑) مع قسم **TOP PROGRAMS** بثلاثة صفوف ثابتة لأعلى ثلاثة برامج استهلاكاً للإنترنت في الوقت الحقيقي (أيقونة البرنامج أو بديل رمزي، والاسم، وسرعتا التنزيل والرفع لكل برنامج) وحالة انتظار/خمول مناسبة، وتذييل **Open Network details** يفتح نافذة الشبكة؛ بقي النقر على الكبسولة يفتح نافذة الشبكة مباشرة، وتُغلق اللوحة عند إعادة بناء الشريط أو إيقافه أو مغادرة المؤشر. أُضيف جامع `NetworkProcessMonitor` في `Adawat.Core/NetworkProcessUsage.cs` يقرأ جداول TCP المملوكة للـPIDs (IPv4 وIPv6) عبر `GetExtendedTcpTable` ثم إحصاءات ESTATS لكل اتصال عبر `GetPerTcpConnectionEStats`/`GetPerTcp6ConnectionEStats` بمخزن ROD بحجم 96 بايت يُصفَّر قبل كل قراءة، ويجمع فروق `DataBytesIn`/`DataBytesOut` لكل برنامج بحسب مسار التنفيذ مع تنعيم للقراءات واستبعاد loopback والصفوف غير النشطة، ويُستدعى من حلقة `NetworkMonitor.Sample()` الحالية (500ms أثناء ظهور المراقب و3 ثوانٍ خارجه) ويُصفَّر عند `NetworkMonitor.Stop()`. أُضيفت حراسة ضد قراءات ESTATS التالفة أو البائدة: رفض العدّادات التي تتجاوز 64 TiB أو معدل الاتصال الذي يتجاوز 25 GB/s، وإعادة ضبط الأساس عند انخفاض العدّاد أو طول الفاصل بدل إخراج قفزة وهمية. أُضيفت لقطة `taskbar-network-panel` عبر `TaskbarMonitor.PreviewNetworkPanel()` و`Snapshots.cs`. يغطي القياس TCP فقط (IPv4 وIPv6)؛ بايتات UDP لكل برنامج لا تتوفر دون صلاحيات مدير. نجح `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). اختبار حي مؤقت للجامع مع تنزيل مقيّد 350k أظهر `ready=False` أولاً ثم `ready=True` وبرنامجاً واحداً `netproctest.exe` بتنزيل 133–433 KB/s ورفع منخفض، ثم `after reset ready=False top=0`؛ واختبار سابق نسب `curl.exe` إلى 111 KB/s؛ ولقطة `taskbar-network-panel` بملف تعريف مؤقت أظهرت اللوحة بإطار متوافق مع الثيم واسم المحوّل وبطاقتَي السرعة ومجاميع اليوم وصفّي برامج بأيقونات وسرعات (Chrome وopencode-cli) وتذييل الفتح. التحقق الحي من مرور الفأرة وفتح/إغلاق اللوحة والنقر على الكبسولة بانتظار المستخدم في T-56. لم تُمس الإعدادات أو البيانات الحية ولا نسخ Adawat الحية.

---

## [إصلاح] — زر Grant access يشغّل مساعد حاجب البرامج كمسؤول فقط وإزالة رفع Adawat كاملاً (2026-12-18) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-18. أُصلح زر **Grant access** في Network Programs ليشغّل المساعد المرتفع ويتصل به من Adawat العادي: كان المساعد المرتفع ينشئ الأنبوب بـ`PipeOptions.CurrentUserOnly` فيمنح الـDACL لمجموعة `BUILTIN\Administrators` فقط لأن مالك الرمز المرتفع هو مجموعة المديرين، فيرفض الاتصال من الواجهة العادية (Medium integrity) بالخطأ 5 (`Access is denied`). صار `CreateFirewallPipe` ينشئ الأنبوب عبر `CreateNamedPipeW` بوصف أمان صريح يمنح SID المستخدم الحقيقي (`O:<SID>D:P(A;;0x1f019f;;;<SID>)`) مع تصنيف إلزامي Medium ‏(`S:(ML;;NW;;;ME)`) ورفض العملاء البعيدين، فيتصل Adawat العادي ويبقى المساعد جاهزاً لجلسة واحدة بلا طلبات UAC متكررة. أُزيل رفع Adawat كاملاً: لا **Restart as administrator** في Tray ولا `RestartElevated` في `AppRestart.cs` ولا حدث `Local\Adawat.ElevationRequest` أو تسليم النسخة الجارية في `Program.cs`، وبقي `asInvoker` في manifest حتى يستمر السحب والإفلات من Explorer. أُزيل أيضاً طلب UAC التلقائي عند بدء التطبيق، فصار **Grant access** هو المدخل الصريح الوحيد لبدء المساعد، مع تحديث نصوص شريط المسؤول والانتظار والإلغاء والخطأ وإضافة آخر خطأ اتصال إلى رسالة الفشل. البناء نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، واختبار فعلي للمساعد المرتفع عبر `runas` بملف تعريف مؤقت أثبت اتصال عميل Medium ورد `list` بنجاح (`Success=true`) وخروجاً نظيفاً بالرمز 0 بعد `shutdown` مع `UI connected` في السجل المؤقت، ولم يتغير السجل الحي في اختبار S-172؛ ونجحت لقطتا `tray` و`network-programs` بملف تعريف مؤقت. لم تُعدَّل إعدادات المستخدم الحية أو قواعد جدار الحماية، والتحقق الحي من موافقة UAC والضغط على Grant access بيد المستخدم في T-55. تفاصيل كاملة في S-172.

---

## [إصلاح] — تثبيت حجم نافذة Network Programs وإزالة البحث (2026-12-18) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-18. عُولجت مشكلات نافذة **Network Programs**: صار لها ارتفاع ثابت مقيّد بمساحة سطح المكتب (`SizeToContent=Manual` مع `MaxHeight`/`MinHeight`) وتُملأ القائمة عبر `Grid` بصف نجمي و`ScrollViewer` داخلي بدل `SizeToContent.Height` الذي كان يوسّع النافذة لأسفل الشاشة عند ظهور البرامج؛ وأُزيل مربع البحث وكل كود التصفية المرتبط به من النافذة؛ وأُضيفت سجلات تشخيص لبدء المساعد المرتفع واتصاله في `adawat.log`. (كان هذا الإصدار قد أضاف أيضاً تسليم تشغيل Adawat كمسؤول بين النسختين وخيار **Restart as administrator** في Tray وطلب UAC تلقائياً عند البدء، لكن المستخدم رفض رفع التطبيق كاملاً لأنه يعطّل السحب والإفلات؛ أُزيل ذلك كله في الإصلاح التالي S-172.) البناء نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، ولقطة `network-programs` الجديدة أظهرت النافذة بلا مربع بحث مع ترويسة ثابتة وقائمة قابلة للتمرير. لم تُمس إعدادات المستخدم الحية ولا النسخ الحية.

---

## [إصلاح وإضافة] — مساعد مدير دائم لجدار الحماية، أيقونات البرامج، مفتاح تعطيل/تشغيل الحجب، وحجب كل الاتصالات مع تراجع آمن (2026-12-18) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-18. أُعيد بناء حجب برامج الشبكة ليطابق NetLimiter في العرض والسلوك: يُطلب Administrator مرة واحدة عند بدء Adawat فيُشغَّل مساعد مرتفع دائم (`--firewall-helper-server <اسم-أنبوب>`) يخدم التطبيق العادي عبر Named Pipe بطلبات JSON أحادية السطر، بلا طلب UAC جديد عند كل حجب/فك حجب/تعطيل/تفعيل؛ ويبقى زر **Grant access** في شريط الإدارة عند إلغاء الطلب الأول. (لاحقاً في S-172 صار طلب الصلاحية يحدث عند الضغط على **Grant access** فقط، وأُصلح اتصال الأنبوب بوصف أمان صريح لـSID المستخدم.) صار لكل برنامج محجوب قاعدتان (صادرة وواردة) باسم حتمي `Adawat Block - <اسم> <12 حرف SHA-256>` عبر `netsh` أولاً ثم COM كبديل، مع إعادة ضبط اتصالات IPv4 TCP القائمة فوراً عبر `SetTcpEntry` ليعمل الحجب على الاتصالات المفتوحة أصلاً، والتحقق من حالة القواعد الفعلية بعد كل عملية بدل افتراض النجاح. أُصلح اتجاه COM (`NET_FW_RULE_DIRECTION`: IN=1، OUT=2) بعد مقارنته بـ`icftypes.h` وقواعد Windows الحية، وصار `BlockingEnabled` يعني أن كل قواعد البرامج مفعّلة، و`AllBlocked` يعني وجود قاعدتي الحجب العام مفعّلتين. أُضيفت أيقونات التنفيذيات الحقيقية إلى الصفوف عبر `ShellThumbnail.ForIcon` وكاش `ProgramIcon` مع بديل رمزي، ومفتاح **Blocking** عام (ToggleButton) يعطّل/يعيد تفعيل كل البرامج المحجوبة مع إبقاء قواعدها، وزر **Block all connections** الأحمر بقواعد عامة منفصلة `Adawat Block All - Outbound/Inbound` مع لافتة تحذير وزر **Allow all connections** للتراجع الآمن. حُصِّن الأنبوب بـ`CurrentUserOnly` مع تصنيف إلزامي Medium ‏(`S:(ML;;NW;;;ME)`) بعد الإنشاء ليعمل من واجهة Medium ويمنع عمليات Low من نفس المستخدم (استُبدل `CurrentUserOnly` في S-172 بوصف أمان صريح لـSID المستخدم)، مع اسم أنبوب عشوائي nonce ورسالة خطأ ودّية لـJSON التالف وإنهاء نظيف عند `shutdown`. البناء نجح بـ0 أخطاء (بقيت `NU1900` لثلاثة مشاريع و`Hud.Style` فقط)، وتحققت سلامة الأنبوب (SDDL) والبروتوكول دون صلاحيات مدير، ولقطة `network-programs` جديدة أظهرت 28 برنامجاً و193 اتصالاً مع الأيقونات والمفتاح وزر الحجب العام. لم يُجرَ تعديل فعلي لقاعدة جدار ناري عبر موافقة UAC بشرية في الجلسة (يُختبر حياً في T-53)، ولم تُمس `%APPDATA%\Adawat` الحية ولا نسخ Adawat الحية.

### أُصلح

- **`windows/src/Adawat.Core/Firewall/FirewallManager.cs`:** تصحيح ثوابت الاتجاه لتطابق `NET_FW_RULE_DIRECTION` في `icftypes.h` (`DirectionIn = 1`، `DirectionOut = 2`) بعد أن كانت معكوسة في مسار COM؛ صار `Block` يضيف/يعدّل القاعدتين الصادرة والواردة ويتحقق من وجودهما وحالة `Enabled` المطلوبة قبل إعلان النجاح، و`Unblock` يجمع كل أسماء قواعد المسار ويحذفها ويتحقق من زوالها؛ `BlockingEnabled = perApp.Count > 0 && perApp.All(r => r.Enabled)` و`AllBlocked` يتطلب القاعدة العامة الصادرة والواردة معاً؛ أُضيف `RunNetsh` مهلة 20 ثانية وإنهاء العملية عند التعليق؛ إضافة `set-enabled` و`block-all` و`unblock-all` وسياسات pause/resume التي تمس قواعد البرامج فقط دون القواعد العامة؛ إبقاء `BlockedPaths` يشمل البرامج المحجوبة حتى أثناء التعطيل.
- **`windows/src/Adawat.App/FirewallClient.cs`:** تحويل العميل إلى اتصال دائم بالمساعد: `WarmUpAsync` يشغّل العملية المرتفعة مرة واحدة (`Verb="runas"`، يدعم `dotnet`)، `ApplyAsync` يرسل طلباً واحداً لكل سطر JSON ويقرأ رداً واحداً بمهلة 45 ثانية مع تسلسل الطلبات بـ`SemaphoreSlim`، `Connected` يتحقق من حياة الأنبوب فعلياً، و`WarmingUp`/`LastError` تُظهران انتظار الموافقة أو سبب الفشل، و`Shutdown` يرسل `shutdown` وينتظر تصريف الأنبوب ثم يغلق الاتصال؛ يعيد الاتصال بالمساعد القائم أو يطلب الموافقة فقط عند الحاجة.
- **`windows/src/Adawat.App/Program.cs`:** اعتراض `--firewall-helper-server <pipe>` قبل قفل المثيل الواحد وWPF؛ الخادم ينتظر الاتصال 30 ثانية كحد أقصى، يقرأ طلبات JSON أحادية السطر، يستدعي `FirewallManager.Execute`، ويعيد رداً واحداً بسطر JSON مع كلمة `shutdown` للخروج النظيف ورسالة «The firewall request could not be read.» لـJSON التالف؛ `WarmUpAsync(interactive:true)` كان يُستدعى مرة واحدة في `OnStartup` فقط عند غياب `ADAWAT_PROFILE_DIR` (أُزيل الطلب التلقائي في S-172 وصار **Grant access** هو المشغّل)، و`OnExit` يستدعي `FirewallClient.Shutdown`.
- **أمان الأنبوب:** كان إنشاء الأنبوب بـ`PipeOptions.CurrentUserOnly | PipeOptions.Asynchronous` ثم تعيين تصنيف إلزامي Medium ‏`S:(ML;;NW;;;ME)` عبر `SetSecurityInfo`؛ في S-172 استُبدل `CurrentUserOnly` بوصف أمان صريح لـSID المستخدم مع التصنيف Medium عبر `CreateNamedPipeW`، لأن `CurrentUserOnly` تحت UAC كان يمنح الـDACL لمجموعة `BUILTIN\Administrators` فيرفض اتصال Adawat العادي (Medium).
- **`windows/src/Adawat.App/NetworkProgramsWindow.cs`:** إعادة تصميم النافذة: ملخص علوي وسطر مسؤول مع نقطة حالة وزر **Grant access**، شريط أدوات فيه مفتاح **Blocking** وزر **Block all connections** أحمر، لافتة تحذير عند الحجب العام مع **Allow all connections**، عداد حالة (`Blocking active · N` / `Blocking paused · N`)، صفوف بأيقونات تنفيذية واسم ومسار وعدّادات نقاط نهاية وتلميح تفصيلي، شارات `Blocked`/`Paused` وملاحظات `Rules active`/`Rules paused`/`Blocked by Block all`/`Active connection`/`Allowed`؛ تأكيد قابل للتوضيح قبل حجب برنامج (وتحذير إضافي لمضيفات النظام المشتركة) وتأكيد شديد قبل حجب كل الاتصالات؛ `stateVersion` يمنع مسحاً قديماً من الكتابة فوق حالة firewall حديثة، والفرز يقدّم النشط ثم المحجوب ثم عدد الاتصالات ثم الاسم، والتحديث كل ثانيتين مع الحفاظ على موضع التمرير.
- **`windows/src/Adawat.App/ProgramIcon.cs` (جديد) و`ShellThumbnail.cs` و`UI.cs`:** `ProgramIcon.Get` يخزّن أيقونات الملفات التنفيذية مؤقتاً بـ`ShellThumbnail.ForIcon` ‏(`SIIGBF_ICONONLY | SIIGBF_BIGGERSIZEOK`) ويعيد null للبديل الرمزي للمسارات المحمية/المفقودة؛ `UI.DangerButton`/`DangerButtonStyle` للزر الأحمر، و`UI.Switch` لمفتاح تبديل pill بصري مع نص.
- **`windows/src/Adawat.Core/Firewall/TcpConnectionCloser.cs` (جديد):** قراءة `GetExtendedTcpTable` (IPv4، OwnerPidAll) وإرسال `SetTcpEntry` بحالة `DeleteTcb` لاتصالات PIDs المحددة أو لكل الاتصالات عند الحجب العام، لتقطيع الاتصالات المفتوحة قبل أن يمنعها القاعدة الجديدة.

### ما جُرّب

- **البناء:** `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط، 4 تحذيرات).
- **اتجاه COM الحي:** تعداد 659 قاعدة حية عبر `HNetCfg.FwPolicy2` أظهر `Direction=1` لقواعد `-In`، مطابقاً `NET_FW_RULE_DIRECTION` في `icftypes.h` (IN=1، OUT=2)، فتأكد إصلاح الثوابت.
- **الأنبوب والتصنيف:** تشغيل `--firewall-helper-server` بملف تعريف مؤقت؛ فحص SDDL أعاد `O:<SID>D:(A;;0x1f019f;;;<SID>)S:(ML;;NW;;;ME)` (مالك وصلاحية كاملة للمستخدم الحالي مع تصنيف Medium)، واتصال Medium نجح وقرأ/كتب الطلبات.
- **البروتوكول دون صلاحيات مدير:** `list` أعاد سطراً واحداً (179 حرفاً) `Success=true` و`Rules=[]`؛ `block-all` و`resume` و`block notepad.exe` أعادت `Success=false` و`NeedsElevation=true` ورسالة صلاحيات المدير؛ إجراء غير معروف أعاد رسالة واضحة؛ JSON تالف أعاد «The firewall request could not be read.»؛ `shutdown` أنهى الخادم بالرمز 0؛ وضع `--firewall-helper` القديم للملفات أعاد `Success=true` لـ`list` والرمز 1 لـ`block-all` غير المرتفع.
- **اللقطة:** `--snapshot-window network-programs` بملف تعريف `ADAWAT_PROFILE_DIR` مؤقت جديد أنتج `network-programs-final.png` (196,608 بايت) وأظهر 28 برنامجاً و193 اتصالاً و0 محجوب، أيقونات Brave/Chrome/GitHub/OpenCode/OneDrive وغيرها، شريط طلب الصلاحية مع **Grant access**، مفتاح **Blocking** المتوقف، وزر **Block all connections** الأحمر.
- **عدم المساس بالحي:** لم تُعدَّل `%APPDATA%\Adawat\settings.json` أو `network.json` الحية، ولم تُغلق/تُعد تشغيل نسخ Adawat الحية؛ الاختبارات استخدمت `ADAWAT_PROFILE_DIR` مؤقتاً فقط.
- **بانتظار المستخدم:** T-53 (الضغط على Grant access ثم موافقة UAC مرة واحدة، عمل الحجب/فك الحجب بلا طلبات جديدة، إلغاء UAC وإعادة المحاولة عبر Grant access، أيقونات البرامج، مفتاح Blocking العام مع بقاء القواعد، Block all connections ثم Allow all connections، إغلاق التطبيق وإنهاء المساعد وبقاء القواعد، والتحقق من القواعد في Windows Firewall). لا يمكن التحقق من إضافة/حذف القواعد الفعلية دون موافقة UAC بشرية.

---

## [إصلاح وإضافة] — تصحيح قراءة بيانات الرفع في مراقبة الشبكة، ونافذة البرامج المتصلة وحجب إنترنت كل برنامج (2026-12-18) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-18. أُصلح سبب انقلاب/خطأ بيانات الرفع: بنية `MIB_IF_ROW2` في `NetworkUsage.cs` كانت تضع `OutOctets` مباشرة بعد `InOctets`، بينما ترتيب Windows الأصلي يضع `OutOctets` بعد `InUcastPkts` و`InNUcastPkts` و`InDiscards` و`InErrors` و`InUnknownProtos` و`InUcastOctets` و`InMulticastOctets` و`InBroadcastOctets`؛ لذلك كان `row.OutOctets` يقرأ فعلياً `InUcastPkts` (عدد حزم الواردة) لا بايتات الرفع، وكان حجم البنية 1360 بدل 1352. أُعيدت البنية إلى ترتيب `netioapi.h` الدقيق بما فيه `OutQLen`، وبقي الاتجاه صحيحاً: `InOctets` تنزيل و`OutOctets` رفع، و`NetworkMonitor.LiveRate` يعيد `(Down, Up)`، وشريط المهام يستخدم `_netUp` لسهم الرفع و`_netDown` لسهم التنزيل بلا انعكاس. أُضيفت كذلك نافذة **Network Programs** التي تعرض البرامج التي تملك اتصالات TCP/UDP حالياً (IPv4 وIPv6، بلا loopback) مع PID والمسار والمنافذ والحالات، وتسمح بحجب إنترنت برنامج كامل (أو فك الحجب) عبر قاعدة Windows Firewall صادرة يملكها Adawat لمسار التنفيذ، مع تأكيد وطلب صلاحيات المدير عبر نسخة مؤقتة مرتفعة. البناء نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، وتحقّق اختبار نواة أن رفع 200 حزمة أعطى `usage up=208490` مطابقاً `native tx=208490`، وأن قائمة البرامج تعرض 28–30 برنامجاً بلا loopback، وأن قراءة قواعد الجدار تعمل دون صلاحيات مدير، وأن رسالة رفض الحجب بلا صلاحية واضحة. لقطة `network-programs` أظهرت النافذة سليمة. لم تُجرَ إضافة/إزالة فعلية لقاعدة جدار ناري عبر UAC بعد (بانتظار T-52)، ولم تُعدَّل بيانات `network.json` الحية التي تحمل مجاميع رفع قديمة خاطئة من النسخة السابقة، ولم يُغلق/يُعاد تشغيل Adawat الحي.

### أُصلح

- **`windows/src/Adawat.Core/NetworkUsage.cs`:** إعادة ترتيب حقول `MibIfRow2` بعد `ReceiveLinkSpeed` لتطابق `MIB_IF_ROW2` الأصلية حرفياً: `InOctets` ثم `InUcastPkts` و`InNUcastPkts` و`InDiscards` و`InErrors` و`InUnknownProtos` و`InUcastOctets` و`InMulticastOctets` و`InBroadcastOctets` ثم `OutOctets` ثم `OutUcastPkts` و`OutNUcastPkts` و`OutDiscards` و`OutErrors` و`OutUcastOctets` و`OutMulticastOctets` و`OutBroadcastOctets` ثم `OutQLen`؛ زال حقلان وهميان (`InOctetsDiscarded`/`OutOctetsDiscarded`) وصار الحجم 1352 بايت مطابقاً للبنية الأصلية، فصار الرفع يقرأ بايتات الإرسال الصحيحة بدل عدد الحزم الواردة.

### أُضيف

- **`windows/src/Adawat.Core/NetworkPrograms.cs` (جديد):** `NetworkProgramScanner` يقرأ جداول TCP/UDP لكل من IPv4 وIPv6 عبر `GetExtendedTcpTable`/`GetExtendedUdpTable` بنمط المالك PID، يتجاهل حالة `Closed/TimeWait/DeleteTcb` وعناوين loopback، يستخرج مسار كل عملية عبر `OpenProcess`/`QueryFullProcessImageName`، ويجمع الاتصالات حسب مسار التنفيذ في `NetworkProgramInfo` (الاسم، المسار، PIDs، الاتصالات، عدّادات TCP/UDP/النشط) مع `MergeBlocked` لإبقاء البرامج المحجوبة غير المتصلة الآن ظاهرة؛ أنواع `NetworkEndpoint` و`NetworkProgramInfo` وتنسيق العناوين IPv6 بين قوسين.
- **`windows/src/Adawat.Core/Firewall/FirewallManager.cs` (جديد):** `FirewallManager` يستخدم COM ‏`HNetCfg.FwPolicy2`/`HNetCfg.FWRule` لقواعد `Adawat Block - <اسم> <12 حرف SHA-256 من المسار>` الصادرة (`Direction=1`، `Action=0`، `Enabled=true`، `Profiles=0x7FFFFFFF`، `Protocol=256`، `InterfaceTypes="All"`) لمسار تنفيذي محدد؛ عمليات `list`/`block`/`unblock` تُرجع `FirewallResponse` مع قائمة المسارات المحجوبة، والحجب يتجنب التكرار، وفك الحجب يزيل قواعد Adawat المطابقة للمسار، والقراءة تعمل دون صلاحيات مدير؛ `ExecuteRequestFile`/`WriteResponseFile` لتبادل JSON مع المساعد المرتفع؛ ورسائل عربية-واجهة إنجليزية واضحة عند رفض الصلاحية أو الأخطاء.
- **`windows/src/Adawat.App/FirewallClient.cs` (جديد):** `ApplyAsync` يكتب طلباً في مجلد مؤقت فريد، يشغّل `Adawat.exe --firewall-helper <request> <response>` بفعل `runas` (يعالج حالة التشغيل عبر `dotnet`)، ينتظر الاستجابة حتى دقيقتين، يقرأ الرد ويحذف المجلد المؤقت، ويعيد رسائل واضحة لإلغاء UAC أو رفض الصلاحية أو انتهاء المهلة؛ منطق التصعيد معزول في العملية المؤقتة ولا يرتفع التطبيق الرئيسي.
- **`windows/src/Adawat.App/Program.cs`:** اعتراض `--firewall-helper` قبل قفل المثيل الواحد وتشغيل WPF، وتنفيذ الطلب وكتابة ملف الاستجابة (`0` نجاح، `1` فشل، `2` وسائط ناقصة).
- **`windows/src/Adawat.App/NetworkProgramsWindow.cs` (جديد):** نافذة `ToolWindow` تشبه بقية الأدوات: ملخص (عدد البرامج والاتصالات والمحجوب)، تحديث كل ثانيتين، مربع تصفية بالاسم/PID/العنوان/المنفذ، صفوف لكل برنامج فيها الأيقونة والاسم والمسار والعدّادات وأهم نقاط النهاية والتلميح الكامل، وزر **Block Internet**/‏**Unblock** مع تأكيد `ConfirmDialog.Ask` وتحذير إضافي للمضيفات النظامية المشتركة (`svchost.exe`، `lsass.exe`، `explorer.exe`...)، وتعطيل الأزرار أثناء العمل، ورسالة حالة نجاح/فشل، والحفاظ على موضع التمرير، وإظهار البرامج المحجوبة بشارة حمراء حتى بلا اتصال حالي.
- **مداخل الواجهة:** عنصر **Network Programs** في قائمة Tray بأيقونة الكرة الأرضية `\uE774`، وزر **Network Programs** في تذييل `NetworkWindow.cs`، وتسجيل `network-programs` في `Snapshots.cs` لالتقاطها.

### ما جُرّب

- **البناء:** `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط).
- **سبب الخلل واتجاهه:** فحص بنية `MIB_IF_ROW2` مقابل `netioapi.h` وقياس حي عبر `GetIfEntry2` و`NetworkInterface` و`Get-NetAdapterStatistics`؛ القيمة القديمة `OutOctets=147195` كانت `InUcastPkts` بينما `SentBytes≈27.2MB`، وبعد الإصلاح تطابق `OutOctets=28661734` مع `tx=28661734`؛ `NetworkMonitor.LiveRate` يستخدم `(Down, Up)` و`TaskbarMonitorView` يضع سهم الرفع في `_netUp` والتنزيل في `_netDown`، وتأكد فحص `SensorOverlay`/`SensorPopup` أن التسميات `Upload`/`Download` غير معكوسة.
- **اختبار النواة الفعلي مع حركة:** برنامج مؤقت يربط `Adawat.Core.dll` بملف تعريف `ADAWAT_PROFILE_DIR` مؤقت: إرسال 200 حزمة UDP بحجم 1000 بايت عبر واجهة Wi-Fi أعطى `native delta tx=208490` و`usage up=208490` (تطابق تام) و`live rate up≈139982 B/s`؛ وفي اختبار آخر تطابق `rx=3540` مع `down=3540`، بينما اختبار تنزيل صغير سابق أعطى `rx=1806`/`down=1806` و`tx=1553`/`up=1498`؛ لو بقي الخلل القديم لظهر الرفع بعدد الحزم لا بالبايتات.
- **فاحص البرامج:** تشغيل `NetworkProgramScanner` أعاد 28–30 برنامجاً و193–199 اتصالاً مع 0 اتصالات loopback ظاهرة، أعلى البرامج نشاطاً مثل `brave.exe`/`chrome.exe`/`opencode-cli.exe`، وتجميع الاتصالات حسب مسار التنفيذ ومعلومات PID سليمة؛ لقطة `network-programs` أظهرت 28 برنامجاً و193 اتصالاً و0 محجوب مع الصفوف والبطاقات وأزرار Block Internet والتصفية والتلميحات.
- **جدار الحماية دون صلاحيات مدير:** قراءة 659 قاعدة و0 قاعدة Adawat نجحت عبر `FirewallManager.TryGetBlockedPaths`، وتسمية القاعدة حتمية بنفس النتيجة لحرفي المسار وتقليم المسار مسار كامل؛ محاولة حجب ملف تنفيذي وهمي دون صلاحيات أعطت رسالة «Administrator permission is required to change Windows Firewall rules.» دون أي تعديل؛ واكتُشف أثناء الاختبار أن `InterfaceTypes="Any"` غير صالح في COM فأُصلح إلى `"All"` (القيمة التي تستخدمها كل القواعد الموجودة) ليستمر الحجب الفعلي بعد التصعيد.
- **المساعد المرتفع:** تشغيل `Adawat.exe --firewall-helper request.json response.json` من سطر الأوامر أعاد `Success=true` و`Message="Firewall rules loaded."` و`BlockedPaths=[]`، والوسائط الناقصة أعادت الرمز 2؛ التشغيل الفعلي بـUAC لإضافة/إزالة قاعدة لم يُجرَ تلقائياً هنا ويُختبر في T-52.
- **عدم المساس بالحي:** لم تُعدَّل `settings.json` الحية ولم يُغلق/يُعد تشغيل Adawat الحي؛ لم تُمس بيانات `%APPDATA%\Adawat\network.json` الحية التي ما زالت تحمل مجاميع الرفع القديمة الخاطئة حتى إعادة تشغيل المستخدم بالنسخة الجديدة.
- **بانتظار المستخدم:** T-52 (فتح Network Programs وفحص البرامج المتصلة، حجب برنامج عادي والموافقة على UAC ثم التحقق من منع اتصالاته وظهور شارة Blocked، فك الحجب وعودة اتصاله، إلغاء UAC ورفض الحجب، إعادة فتح النافذة بعد إغلاق البرنامج المحجوب لإبقاء صفه قابلاً لفك الحجب، والتحقق من أن شريط المهام يعرض الرفع الحقيقي بالبايتات بعد النشر).

---

## [إضافة] — نسخ احتياطي شامل واستعادة متحقِّقة ونسخ تلقائي دوري (2026-12-18) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-18. أُضيف نظام نسخ احتياطي شامل لكل بيانات Adawat في أرشيف ZIP واحد: بيانات التطبيق في `%APPDATA%\Adawat` (الإعدادات والملاحظات وسجل الحافظة بصوره والموسيقى وسجل الشبكة واختصارات المشغّل والتبويبات المحفوظة وبيانات التدريب وغيرها) وقواميس الإملاء في `%LOCALAPPDATA%\Adawat\SpellCheck` (القواميس المثبّتة وكلمات المستخدم) ونماذج الترجمة في `%LOCALAPPDATA%\Adawat\Translation\Models` (اختيارية عبر خيار «Include downloaded translation models» المفعل افتراضياً)؛ تُستبعد السجلات و`WebView2` والمجلدات المؤقتة والتنزيلات الجزئية ومجلد النسخ نفسه. يحفظ الأرشيف `manifest.json` بالإصدار والتاريخ والفئات والأحجام وSHA-256 لكل ملف، ويكتب إلى ملف مؤقت ثم يُنقل ذرياً. الاستعادة تتحقق من وجود كل مدخل وحجمه وبصمته قبل لمس أي بيانات، وتكتب نسخة أمان من الحالة الحالية أولاً، ثم تستبدل الفئات الموجودة في الأرشيف فقط وتُبقي النماذج الحالية إن لم تتضمنها النسخة، وتُعيد تشغيل Adawat تلقائياً لتطبيق الملفات المستعادة. أُضيفت صفحة **Backup** أخيرة في Settings فيها الملخص والأزرار و**Automatic backups** (دوري/أسبوعي/شهري مع الاحتفاظ بأحدث 3/5/10/20 وحذف الأقدم فوق الحد)، ونسخ تلقائي يعمل بعد 20 ثانية من التشغيل ثم كل ساعة عند استحقاق التكرار ويكتب `Adawat-auto-YYYYMMDD-HHMMSS.zip` في `Documents\Adawat Backups`. البناء نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، ونجح اختبار نواة مستقل غطّى الإنشاء والاستعادة والتلاعب والمسار traversal والتقليم، ولُقطت `settings-backup` بملف تعريف مؤقت. التعديلات غير ملتزمة، ولم تُشغَّل/تُغلق نسخة Adawat الحية ولم تُكتب `settings.json` الحي من الاختبارات.

### أُضيف

- **`windows/src/Adawat.Core/Backup/BackupService.cs` (جديد):** `BackupService` بجذور قابلة للحقن (`appDataRoot` و`localRoot`) تتجاوزها الافتراضيات عبر `ADAWAT_PROFILE_DIR` ثم `%APPDATA%\Adawat` و`%LOCALAPPDATA%\Adawat`؛ `Describe(includeModels)` لحساب الحجم وعدد الملفات لكل فئة دون كتابة؛ `CreateAsync` ينشئ ZIP بـ`CompressionLevel.Fastest` إلى ملف `.tmp` بجوار الهدف ثم `File.Move(overwrite:true)`، ويحسب SHA-256 والحجم أثناء الكتابة لكل مدخل في `data/appdata/...` و`data/spellcheck/...` و`data/translation-models/...`، ويكتب `manifest.json` (format `adawat-backup`، version 1، AppVersion، CreatedUtc، IncludeTranslationModels، الفئات والمدخلات)؛ الاستبعادات: من AppData: `WebView2/` و`Backups/` و`adawat.log*` و`debug-drag` و`*.tmp`/`*.tmp-*`، ومن النماذج: `.downloads/` و`*.part`؛ `Inspect` يتحقق من الصيغة والإصدار (يرفض الأحدث برسالة تحديث) وعدم التكرار وتطابق ملخص الفئات مع المدخلات وسلامة المسارات (رفض `..` والمسارات المطلقة والبادئات غير المعروفة وأسماء الأجهزة المحجوزة)؛ `RestoreAsync` يؤقّت كل المدخلات في مجلد مؤقت ويتحقق من الحجم وSHA-256 قبل أي تعديل (يرفض المدخلات غير المدرجة والناقصة والمكررة)، ثم ينشئ نسخة أمان اختيارية في `safetyBackupPath`، ثم يطبّق الفئات المذكورة في manifest فقط ويحذف ما أُضيف بعد النسخة مع إبقاء المستبعدات (`WebView2`، `adawat.log*`، `debug-drag`، `Backups`، `.downloads`، `*.part`) و`BackupProgress` بمراحل `inspecting`/`safety`/`compressing`/`verifying`/`applying`/`done`؛ أخطاء المستخدم مغلَّفة في `BackupException`.
- **`windows/src/Adawat.Core/Backup/BackupRuntime.cs` (جديد):** الخدمة المشتركة ومجلد النسخ الافتراضي `Documents\Adawat Backups` مع `Use`/`Reset` للاختبارات، `IsRestoring` لتعليق كتابة الإعدادات أثناء الاستعادة، أسماء `Adawat-auto-YYYYMMDD-HHMMSS.zip` و`pre-restore-YYYYMMDD-HHMMSS.zip`، `IsAutoBackupDue` (يومي 1/أسبوعي 7/شهري 30 مع الرجوع للأسبوعي عند قيمة غير صالحة، والطابع الزمني المستقبلي غير مستحق)، و`AutoBackupsToPrune` (إبقاء الأحدث مع تثبيت الحد الأدنى 1).
- **`windows/src/Adawat.App/AutoBackup.cs` (جديد):** مؤقتان `DispatcherTimer` (أول فحص بعد 20 ثانية ثم كل ساعة) يشغّلان النسخ عند `BackupAutoEnabled` واستحقاق `BackupLastAutoUtc`، ويكتبان تلقائياً إلى مجلد النسخ مع تجنّب تصادم الأسماء بلاحقة `-1`، ويقلّمان نسخ `Adawat-auto-*.zip` الأقدم فوق `BackupAutoKeep` دون المساس بالنسخ اليدوية أو نسخ الأمان، ويحدّثان `BackupLastAutoUtc` ويحفظان الإعدادات على خيط الواجهة ثم يطلقان `Changed` لتحديث الصفحة؛ يسجّل الفشل في السجل دون إزعاج المستخدم؛ `Suspend`/`Resume`/`WaitForIdleAsync` تمنع تشغيل/حفظ نسخة أثناء الاستعادة.
- **`windows/src/Adawat.App/AppRestart.cs` (جديد):** `Restart()` يبدأ نسخة جديدة من `Environment.ProcessPath` بوسيط `--restart` (أو `dotnet Adawat.dll --restart` عند التشغيل عبر `dotnet`) ثم يغلق النسخة الحالية عبر `Application.Current.Shutdown()`.
- **صفحة Backup في `SettingsWindow.cs` (فهرس 10، أيقونة `\uE74E`):** شبكة التنقل صارت 11 صفحة ببقاء الفهارس السابقة؛ تعرض ملخص الفئات الثلاث بأحجامها وأعداد ملفاتها (تتحدث تلقائياً مع تغيّر القواميس/النماذج/`AutoBackup.Changed`)، ومربع تضمين النماذج، وزر **Create Backup…** (`SaveFileDialog` باسم افتراضي `Adawat-backup-YYYYMMDD-HHMMSS.zip` وشريط تقدّم وحالة نجاح/فشل)، وزر **Open Backups Folder**، وزر **Restore Backup…** (`OpenFileDialog` ثم `Inspect` ثم `ConfirmDialog` بتاريخ النسخة والفئات ثم تعليق النسخ التلقائي وانتظار الخامسة الجارية ثم `RestoreAsync` مع نسخة أمان `pre-restore-...zip` ثم رسالة نجاح وإعادة تشغيل تلقائية بعد 1.6s، ومعالجة الفشل بإعادة تفعيل الخيارات)، وقسم **Automatic backups** بمربع التفعيل ومنتقيي Frequency (Daily/Weekly/Monthly) وKeep (3/5/10/20 backups) وحالة آخر نسخة تلقائية، مع تعطيل الخيارات أثناء العمل.

### تغيّر

- **`Settings.cs`:** إضافة `BackupIncludeModels` (افتراضي `true`)، `BackupAutoEnabled` (افتراضي `false`)، `BackupAutoDays` (افتراضي 7، يُطبع إلى 1/7/30)، `BackupAutoKeep` (افتراضي 5، 1–50)، `BackupLastAutoUtc` (افتراضي `""`)؛ `Save()` يتجاهل الكتابة أثناء `BackupRuntime.IsRestoring` كي لا تطمس الإعدادات القديمة في الذاكرة الملف المستعاد قبل إعادة التشغيل.
- **`SettingsWindow.cs`:** إضافة صفحة Backup إلى مصفوفة الصفحات و`Show` (`10 => Backup()`)، وإضافة حقول Backup إلى **Restore Defaults** في General (إعادة التضمين إلى مفعّل، النسخ التلقائي إلى متوقف، التكرار أسبوعي، الاحتفاظ 5، ووقت آخر نسخ فارغ).
- **`Program.cs`:** تشغيل `AutoBackup.Start()` في `OnStartup` وإيقافه في `OnExit`؛ دعم `--restart` بانتظار تحرير خُطّاف `SensorHelper.InstanceMutexName` حتى 60 ثانية (مع اعتبار `AbandonedMutexException` ملكية) قبل تشغيل التطبيق.
- **`Snapshots.cs`:** إضافة `"settings-backup" => SettingsWindow.Make(10)`.

### ما جُرّب

- **البناء:** `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط).
- **اختبار النواة (مشروع مؤقت يربط `BackupService.cs` و`BackupRuntime.cs` فقط بجذور مؤقتة):** إنشاء أرشيف كامل ضمّ 26 ملفاً في ثلاث فئات (منها ملفات عربية الاسم ومسافات وبيانات ثنائية) وتحقّق من صحة المسارات واستبعاد `adawat.log*` و`WebView2` و`debug-drag` و`Backups` و`*.tmp` و`.downloads` و`*.part` وعدم بقاء ملفات مؤقتة؛ طابقت أحجام `Describe` ومحتوى الأرشيف؛ `Inspect` تحقق من الصيغة والإصدار والتصنيفات؛ رفض الاستعادة: أرشيف بتلاعب بنفس الحجم أعطى «Checksum mismatch» وبقيت البيانات الحالية ولم تُكتب نسخة أمان، ومدخل غير مدرج، وملف ناقص، وملف ليس ZIP، وZIP بلا manifest، ومسار traversal، ومسار مطلق، وإصدار 99، وصيغة خاطئة، وملخص فئات غير مطابق؛ بعد تغيير الإعدادات والملاحظات وتبديل صورة الحافظة وحذف/إضافة ملفات وقواميس ونماذج، أعادت الاستعادة الكاملة الملفات بايت-ببايت وأزالت الإضافات وأبقت السجلات و`WebView2` و`debug-drag` و`Backups` و`.downloads` و`*.part`، وكتبت نسخة أمان تحمل الحالة السابقة؛ استعادة نسخة بلا نماذج أبقت النماذج الحالية؛ فئة بصفر ملفات نظّفت فئتها فقط؛ إنشاء أرشيف داخل مجلدات غير موجودة نجح؛ اختبارات الاستحقاق (يومي/أسبوعي/شهري، قيمة غير صالحة، طابع مستقبلي، نص غير مقروء) والأسماء والتقليم نجحت؛ و`BackupRuntime.Use`/`Reset` يعملان.
- **اختبار الإعدادات (مشروع مؤقت يشير إلى `Adawat.Core.dll` بملف تعريف `ADAWAT_PROFILE_DIR` مؤقت):** قراءة `BackupIncludeModels=false` و`BackupAutoEnabled=true` من JSON، وتطبيع `BackupAutoDays=99→7` و`BackupAutoKeep=0→5` و`BackupLastAutoUtc=null→""`، وتجاهل `Settings.Save()` أثناء `BackupRuntime.IsRestoring=true` ثم الكتابة بعد إلغائه، وحفظ القيم المطبَّعة، وقيم `new Settings()` الافتراضية؛ نجحت كل الفحوص.
- **اللقطة:** `Adawat.exe --snapshot-window settings-backup` بـ`ADAWAT_PROFILE_DIR` مؤقت أنتج `settings-backup.png` (214,519 بايت) وأظهر صفحة Backup بعنوانها وملخص الفئات ومربع تضمين النماذج وزرَّي الإنشاء/فتح المجلد وقسمي Restore وAutomatic backups (التمرير للأسفل يكمل Frequency/Keep/الحالة). لم تُكتب `settings.json` في ملف التعريف المؤقت للقطة.
- **عدم المساس بالحي:** لم تُجرَ أي كتابة على `%APPDATA%\Adawat` من أدوات الاختبار/اللقطة؛ بقيت بصمة `settings.json` الحية `B7E08DF3414FE12EDA4B8CD4CED142DF840A9522228EDED8E6EA8DB61E079B0B` ووقت تعديله `2026-12-17T20:51:44Z` دون تغيير منذ بدء العمل على الميزة (لاحظ أن نسخة Adawat الحية العاملة كانت قد حدّثت الملف في ذلك الوقت قبل لقطتنا) ولم يُغلق/يُعاد تشغيل Adawat.
- **بانتظار المستخدم:** T-51 (إنشاء نسخة كاملة واستعادتها والتأكد من عودة البيانات وبقاء السجلات/الكاشات ونسخة الأمان وإعادة التشغيل، نسخة بلا نماذج، رفض الأرشيف التالف، تفعيل النسخ التلقائي والتكرار والتقليم والاحتفاظ، وإعادة الإعدادات الافتراضية).

---

## [إضافة] — فحص الإملاء دون إنترنت في العجلة السريعة بقواميس عربية وإنجليزية قابلة للتنزيل (2026-12-17) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-17. أُضيفت أداة **Spell Check** إلى العجلة السريعة (الأداة الثالثة عشرة، المعرف `spellcheck` في آخر الترتيب، وأيقونة ✓ `\uE73E`). تعمل دون إنترنت بالقواميس المضمّنة (العربية والإنجليزية)، وتفحص النص مقابل اللغات المفعّلة التي تطابق نظام كتابة الكلمة فقط، وتتجاهل الروابط والبريد الإلكتروني ومسارات الملفات والرموز والأرقام والشفرة داخل \`...\` والسياج \`\`\`…\`\`\` والكلمات المختلطة بالأرقام وcamelCase. تعرض الكلمات المشبوهة في بطاقات مع حتى 5 اقتراحات مرتّبة بمسافة تحرير Damerau-Levenshtein، وإجراءات Replace (بالنقر على الاقتراح)، Replace All، Ignore للجلسة، Add to User Dictionary، وCopy Result؛ الاستبدال يدوي دائماً ويحفظ المسافات وعلامات الترقيم وفواصل الأسطر وحالة الأحرف. يمكن تنزيل 23 قاموساً إضافياً من مستودع wooorm/dictionaries عند التزام مثبّت مع التحقق من الحجم وSHA-256 وترخيص كل ملف وتخزينه في `%LOCALAPPDATA%\Adawat\SpellCheck`، أو استيراد أي زوج Hunspell ‎.aff/.dic محلي، وإدارة المثبّت في نافذة Dictionaries وإظهار اللغات في Settings ← Tools. المحرك هو المنفذ النقي بلغة C# لمكتبة Hunspell `WeCantSpell.Hunspell` 1.1.0 المستوردة مصدرياً. البناء نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، ونجحت اختبارات النواة والواجهة الآلية ولقطات `spellcheck` و`spellcheck-dictionaries` و`settings-tools` و`quick-wheel` و`quick-wheel-hover-spell`. التعديلات غير ملتزمة ولم يُغلق/يُعاد تشغيل Adawat ولم يُمس `settings.json` الحي.

### أُضيف

- **`windows/lib/WeCantSpell.Hunspell/` (مستورد):** المنفذ النقي بلغة C# لمكتبة Hunspell 1.1.0 (70 ملف `.cs` + `license.txt` + `readme.md`) مع `WeCantSpell.Hunspell.csproj` (net10.0، ثوابت `HAS_SEARCHVALUES;HAS_THROWNULL;HAS_THROWOOR;HAS_SPANCULTUREPARSE_INT;HAS_FROZENDICTIONARY`)؛ يُحمَّل قاموس en (65,202 جذراً) في ~488ms وar (290,032 جذراً) في ~1,074ms.
- **`windows/lib/Dictionaries/{ar,en}/`:** قاموسا Hunspell المضمّنان (`index.aff` و`index.dic` و`license.txt`): العربية (ar_AE، ترخيص ثلاثي GPL/LGPL/MPL) والإنجليزية (en_US، قائمة كلمات LGPL من Aspell/كينيث أتكينسون + affix برخصة BSD من Geoff Kuenning).
- **`windows/src/Adawat.Core/SpellCheck/` (جديد):** `SpellCheckCatalog.cs` و`SpellDictionaryData.cs` (بيانات القاموسين المضمّنين و23 حزمة قابلة للتنزيل مع الحجم وSHA-256 لكل من `index.aff` و`index.dic` و`license`)، `SpellScripts.cs` (تصنيف Latin/Arabic/Cyrillic/Greek/Hebrew/Hangul وكشف النظام من الثقافة)، `SpellTokenizer.cs` (تجاهل الشفرة والروابط والبريد والمسارات والأرقام والمعرّفات مع الحفاظ على مواضع UTF-16 الدقيقة)، `SpellText.cs` (`ApplyCase` و`ReplaceAt` و`ReplaceAll` ومسافة Damerau-Levenshtein)، `SpellCheckStore.cs` (جرد المثبّت والكتالوج، تنزيل الملفات إلى مجلد مؤقت والتحقق من الحجم وSHA-256 قبل النقل الذري وإلغاء نظيف عند الإلغاء/الخطأ، استيراد `.aff/.dic` بعد التحقق منه عبر Hunspell ووصفه تلقائياً من اسم الثقافة/النص، حذف غير المضمّن، وملفات قاموس المستخدم `User\<id>.txt` سطراً لكل كلمة مع تعليقات `#`)، `SpellCheckEngine.cs` (فحص فقط بقواميس تطابق نظام الكتابة، تجميع اقتراحات جميع المزوّدين المطابقين وترتيبها بالمسافة×10 + رتبة×0.6 + ترتيب المزوّد×0.5 ثم أول 5، وكلمات المستخدم مقبولة ومقترحة، وتطبيع الفاصلة العليا المنحنية `’` إلى `'`)، و`SpellCheckRuntime.cs` (المخزن والمحرك المشتركان وحدث `Changed` بعد تغيّر القواميس).
- **`SpellCheckWindow.cs` (جديد):** نافذة الأداة (660px): مربعات اختيار اللغات المثبّتة المفعّلة، مربع نص متعدد الأسطر، Check/Clear/Copy Result/Dictionaries…، شريط تقدّم وحالة، بطاقات لكل كلمة مشبوهة فيها الاقتراحات كأزرار استبدال فوري وReplace All (بأفضل اقتراح) وIgnore (للجلسة) وAdd to User Dictionary (لغة الكلمة)، ومربع نتيجة للقراءة فقط يُحدَّث مع كل استبدال؛ الفحص غير متزامن عبر `Task.Run` مع إلغاء عند الإغلاق، Ctrl+Enter يفحص، إعادة فحص صامتة بعد Replace All لضبط المواضع عند تغيّر الطول، تحديث اللغات عند تغيّر القواميس، ولا يُحفظ أي إعداد بمجرد الفتح.
- **`SpellCheckDictionariesWindow.cs` (جديد):** مدير القواميس (700px): بطاقات للقاموسين المضمّنين و23 حزمة قابلة للتنزيل والقواميس المستوردة مع الحجم والترخيص والكود، زر Download لكل حزمة وشريط تقدّم ونسبة وحالة تحقق وزر إلغاء، حذف بتأكيد (غير المضمّن فقط)، استيراد زوج `.aff/.dic` عبر مربع حوار ملفات مع دعم اختيار ملف واحد والعثور على شريكه، وتفعيل القاموس المنزَّل/المستورد تلقائياً وإشعار النوافذ المفتوحة.

### تغيّر

- **`Adawat.Core.csproj`:** مرجع مشروع إلى `WeCantSpell.Hunspell`، ونسخ ترخيصه إلى `Licenses\WeCantSpell.Hunspell-LICENSE.txt`، ونسخ `Dictionaries\ar\*` و`Dictionaries\en\*` إلى مجلد الخرج.
- **`Settings.cs`:** `SpellCheckLanguages` (الافتراضي `["ar","en"]`) مع `IsSpellCheckLanguageEnabled`/`SetSpellCheckLanguage` وتنظيف التكرار عند التحميل، وإضافة `"spellcheck"` إلى `EnabledQuickTools` الافتراضية وإلى ترحيل `QuickToolsVersion < 3` (الترحيل إلى 3)، وتجاوز `Settings.Folder` عبر متغير البيئة `ADAWAT_PROFILE_DIR` لعزل اللقطات والاختبارات.
- **`Wheel/QuickWheelWindow.cs`:** إضافة `new("spellcheck", L10n.T("Spell Check"), "\uE73E", () => SpellCheckWindow.Present())` في آخر `LoadActiveItems()` (فهرس 12، فبقي فهرس التأشير 11 على Screen Translation) وتحديث التعليق إلى ثلاثة عشر tool.
- **`SettingsWindow.cs`:** إضافة «Spell Check» إلى قائمة أدوات العجلة السريعة، وقسم **Spell check** في صفحة Tools فيه مربعات تفعيل القواميس المثبّتة (تتحدث تلقائياً عند تغيّر القواميس) وزر **Manage Dictionaries…**، وتصفير `SpellCheckLanguages` إلى `["ar","en"]` في Restore Defaults.
- **`Snapshots.cs`:** إضافة `spellcheck` و`spellcheck-dictionaries` و`settings-tools` (صفحة الأدوات) و`quick-wheel-hover-spell` (تأشير الفهرس 12).

### ما جُرّب

- **البناء:** `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release` نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط) بعد استعادة الحزم لإدراج `WeCantSpell.Hunspell` في `Adawat.deps.json`.
- **اختبار النواة (مخزن مؤقت):** تحميل القاموسين المضمّنين؛ توكنة نص فيه كلمة إنجليزية وعربية وURL وبريد ومسار وشفرة و`snake_case` و`version2` و`getValue` مع التأكد من تخطيها وتطابق المواضع؛ `Helo wrld, teh adress` → أربع كلمات مشبوهة بحد أقصى 5 اقتراحات تشمل Hello/the/address؛ `ReplaceAt` و`ReplaceAll` يحفظان التنسيق وحالة الأحرف ويتخطيان الشفرة والروابط؛ خلط `Helo الكتااب hello` يفحص كل كلمة بقاموس نظام كتابتها ويقترح الكتاب؛ قاموس المستخدم (إضافة/منع التكرار/قبول/اقتراح) وقائمة التجاهل غير الحساسة لحالة الأحرف؛ استيراد زوج en-GB الحقيقي (50,001 جذر) والتحقق من الاسم/الفحص/الاقتراح/الحذف ورفض حذف المضمّن؛ تنزيل حزمة `fa` فعلياً من الشبكة (2.58MB في ~3.4s) مع التحقق من SHA-256 والحجم والترخيص ثم فحص «سلاام» → «سلام» ثم حذفها؛ رفض معرف حزمة غير معروف.
- **اختبار الواجهة الآلي (WPF حقيقي بملف تعريف مؤقت):** فتح `SpellCheckWindow.Make()` وفحص: تفعيل العربية والإنجليزية افتراضياً وعدم حفظ الإعدادات عند الفتح؛ نص فارغ يعرض الإرشاد؛ لصق نص فيه 4 أخطاء وفحصه (4 possible typos in 18 words و4 بطاقات)؛ النقر على Hello يستبدل Helo فقط ويحفظ التنسيق (3 متبقية)؛ Replace All يستبدل wrld→weld ويُنشئ إعادة فحص صامتة تُبقي خطأين ويترك `wrld` داخل الشفرة و`world` الصحيحة؛ Ignore يتخطى الكلمة للجلسة دون تغيير النص؛ وجود زر Add to User Dictionary؛ Copy Result يضع النص المعدَّل في الحافظة؛ نص عربي/إنجليزي مختلط يعرض الكلمة العربية بقاموس Arabic ويستبدلها بالنقر على الاقتراح؛ تعطيل اللغتين يعرض رسالة تفعيل لغة ويحفظ الإعدادات في الملف المؤقت فقط؛ Clear يعيد ضبط الكل؛ `speling` يقترح `spelling`؛ نافذة القواميس تعرض 23 زر Download والمضمّنين وبيانات الترخيص وزرَّي الاستيراد والتحديث.
- **اللقطات (بملف تعريف مؤقت):** `spellcheck` (النافذة الرئيسية بمربعي اللغتين والمربعات والأزرار)، `spellcheck-dictionaries` (القاموسان المضمّنان ثم الحزم مع أحجامها وتراخيصها وأزرار التنزيل)، `settings-tools` (خيار Spell Check وقسمه في صفحة Tools)، `quick-wheel` و`quick-wheel-hover-spell` (13 بتلة والأيقونة ✓ وتأشير Spell Check يظهر اسمها في المنتصف).
- **عدم المساس بالحي:** بقيت بصمة `%APPDATA%\Adawat\settings.json` ووقت تعديله دون تغيير، ولم يُغلق/يُعاد تشغيل Adawat.
- **بانتظار المستخدم:** T-50 (فتح الأداة من العجلة السريعة، فحص نص عربي وإنجليزي مختلط وتجربة الاقتراحات وReplace/Replace All/Ignore/Add to User Dictionary/Copy Result، تنزيل لغة إضافية وإلغاء التنزيل وحذفها، استيراد زوج Hunspell محلي، تعطيل/تفعيل اللغات من النافذة ومن Settings، وثبات النتيجة بعد إعادة الفحص).

---

## [إصلاح وإضافة] — صندوق الترجمة الحي بلا التقاط ذاتي وترجمة بالفقرات، وشاشة Translate تبدأ باختيار الوضع مع ترجمة منطقة محددة (2026-12-17) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-17. عُولجت ثلاثة أمور في شاشة Translate: (1) سبب ترجمة الصندوق الحي الخاطئة كان التقاطه لنفسه: `SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)` يفشل على نافذة WPF ذات `AllowsTransparency=true` (يعيد False بخطأ 8)، والبديل السابق `Opacity=0; DwmFlush` لم يكن يخفي النافذة قبل `BitBlt`؛ ثم تبيّن أن الإخفاء/الإظهار الدوري كل 700ms يسبب رعشة دائمة، وأن Acrylic عبر `SetWindowCompositionAttribute` مع `SetWindowRgn` على Windows 10 جعل الصندوق أبيض معتمًا وعلّق الواجهة، فحُوِّل الصندوق إلى نافذة **غير طبقية معتمة** (`AllowsTransparency=false`، خلفية `Theme.Surface`) يُلتقط سطح المكتب تحتها عبر `SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)` ويُرسم كخلفية داخلية (`ImageBrush`) تحت طبقة تظليل شبه شفافة، فيبدو شبه شفاف بتركيب ألفا داخلي فوق خلفية معتمة دون الاعتماد على شفافية النافذة الطبقية أو DWM Acrylic؛ فاختفت الرعشة والالتقاط الذاتي ومعها مشكلة الأبيض/التعليق؛ ويُستخدم الإخفاء المتزامن `ShowWindow` كبديل فقط إذا فشل استثناء الالتقاط. كما فُرض حد أدنى لحجم الصندوق 220×96 DIP مع تقييده داخل الشاشة الافتراضية، فلا يختفي النص عند تحديد مستطيل صغير. (2) الصندوق لا يعيد القراءة/الترجمة باستمرار: حلقة 700ms تقارن بصمة شبكية فقط، ويعاد OCR/الترجمة عند تغيّر فعلي في المحتوى أو بعد انتهاء سحب/تحجيم الصندوق (تصفير البصمة)، وتُجمع أسطر OCR المتجاورة في فقرات عبر `GroupIntoParagraphs` (محاذاة RTL/LTR) قبل `TranslateBatchAsync` فتُترجم الأسطر الملتفة بسياق واحد، وتُقارن النصوص المصدرية المطبَّعة قبل إعادة الترجمة. (3) شاشة Translate تفتح الآن على بطاقة اختيار الوضع: **Full Screen** أو **Live Box** أو **Select Region** الجديد، دون بدء OCR/ترجمة تلقائياً؛ الخيار الثالث يتيح سحب مستطيل واحد فقط تُقصّ لقطته وتُقرأ وتُترجم وحدها، ثم تُغلق شاشة الترجمة وتظهر نافذة `RegionTranslateWindow` المبسطة قرب المستطيل باتجاه تلقائي RTL/LTR مع Copy وClose/Esc وسحب من الرأس. الحالة تُظهر Choose a mode حتى الاختيار، واللغات تُختار من الشريط العلوي، وEsc/النقر الأيمن يرجعان خطوة (إلغاء التحديد ثم الإغلاق). البناء نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، ولُقطت `screen-translate-modes` و`region-translation` و`live-box`. التعديلات غير ملتزمة ولم يُغلق/يُعاد تشغيل Adawat ولم يُمس `settings.json` الحي.

### تغيّر

- **`LiveTranslateBoxWindow.cs`:** نافذة غير طبقية معتمة (`AllowsTransparency=false`، `Background=Theme.Surface`) يستثنيها `WDA_EXCLUDEFROMCAPTURE` مباشرة فيُلتقط ما تحتها ويُرسم كخلفية داخلية (`ImageBrush`) تحت تظليل `Surface` شبه الشفاف (`0xD2`) لتأدية مظهر شبه شفاف دون Acrylic أو `SetWindowRgn` ودون إخفاء/إظهار دوري ولا رعشة؛ تُفرَّغ الخلفية الداخلية أثناء السحب/التحجيم وتُحدَّث من الالتقاط التالي؛ الإبقاء على إخفاء متزامن `ShowWindow(SW_HIDE)`/`ShowWindow(SW_SHOWNOACTIVATE)` كبديل فقط عند فشل WDA؛ رفع الحد الأدنى إلى 220×96 DIP وفرضه في `PlaceWindow` مع تقييد الموضع داخل الشاشة الافتراضية عبر DPI الفعلي؛ ضبط الحلقة على 700ms مع إعادة ضبط `_lastGrid` عند انتهاء السحب/التحجيم؛ استخدام `ScreenTextExtractor.GroupIntoParagraphs` و`NormalizeForCompare` قبل `TranslateBatchAsync`، وعرض الفقرات المترجمة بفاصل سطرين، وتفريغ الناتج عند غياب النص.
- **`ScreenTextExtractor.cs`:** إضافة `GroupIntoParagraphs(regions, sourceRtl)` و`SameParagraph` لتجميع الأسطر الملتفة المتجاورة رأسياً والمتقاربة في حافة البداية (يسار لـLTR ويمين لـRTL) في فقرة واحدة.
- **`ScreenTranslateOverlayWindow.cs`:** مراحل `Choose/FullScreen/LiveSelect/RegionSelect/RegionBusy`؛ بطاقة اختيار الوضع عند الفتح (`BuildChooser`) بلا OCR؛ خيار **Select Region** يسحب مستطيلاً (حد أدنى 30×20) ويقصّ `CroppedBitmap` من اللقطة المأخوذة قبل فتح الشاشة ثم يترجم المنطقة فقط؛ `TranslateRegionAsync` يعرض `RegionTranslateWindow` عند النجاح أو رسالة ويعيد وضع التحديد عند الفشل/غياب النص؛ إلغاء عمل Full Screen الجاري عند بدء التحديد واستئنافه عند إلغاء التحديد دون نتائج؛ إخفاء البطاقة أثناء رسالة الحزمة وإعادتها عند تغيير الزوج؛ بقاء وضع Full Screen وصناديق الترجمة وCopy All وLive Box.
- **`RegionTranslateWindow.cs` (جديد):** بطاقة نتيجة بسيطة فوق النوافذ بلا إطار، رأس قابل للسحب يعرض الزوج وزرَّي Copy/Close، مربع نص للقراءة باتجاه تلقائي حسب الهدف مع تمرير، إغلاق بـEsc، و`Preview()` للقطات.
- **`Native.cs`:** إضافة `SW_SHOWNOACTIVATE = 8`. (أُضيفت `EnableAcrylic` و`RoundWindowRegion` ثم أُزيلتا بعد ظهور الصندوق أبيض معتمًا وتعليقه على Windows 10.)
- **`Snapshots.cs`:** إضافة `screen-translate-modes` و`region-translation`.

### ما جُرّب

- **اختبار سبب الالتقاط الذاتي والرعشة:** برنامج WPF/WinForms مستقل أظهر أن `SetWindowDisplayAffinity` يعيد False على نافذة WPF شفافة، وأن النافذة غير الطبقية تعيد True له وأن `BitBlt` يلتقط ما تحتها (لون الخلفية الأزرق `#0078FF`) رغم ظهورها، فلا حاجة لإخفاء/إظهار دوري؛ كما أثبت أن `ShowWindow(SW_HIDE)`/`ShowWindow(SW_SHOWNOACTIVATE)` يخفيان ويعيدان فوراً كبديل عند فشل WDA. وأظهر اختبار `SetWindowCompositionAttribute` (Acrylic) مع `SetWindowRgn` أن المحتوى شبه الشفاف على نافذة غير طبقية يُسوَّى إلى لون فاتح معتم على Windows 10 وأن المسار عُلِّق، فأُزيل وأُبقيت النافذة المعتمة مع الخلفية الداخلية الملتقطة تحت التظليل.
- **البناء:** `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط).
- **اللقطات (بـAPPDATA مؤقت):** `screen-translate-modes` أظهرت بطاقة Translate Screen بالخيارات الثلاثة، و`region-translation` أظهرت بطاقة النتيجة بالعربية RTL والزوج اللغوي وأزرار Copy/Close، و`live-box` بقيت سليمة.
- **بانتظار المستخدم:** T-49 (اختيار الوضع عند الفتح، ترجمة منطقة محددة، ودقة الصندوق الحي وعدم التقاطه لنفسه وتحديثه فقط عند الحركة/تغيّر المحتوى) وT-48/T-46/T-47 المحدّثة.

---

## [إضافة] — صندوق ترجمة حي عائم فوق الشاشة، تصحيح اتجاه مربع الناتج، أيقونات مميزة للعجلة، وإعادة تصميم قائمة الحساسات (2026-12-17) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-17. أُضيف **Live Box** إلى شاشة Translate: زر في شريط الأدوات يبدّل الوضع إلى تحديد منطقة بالسحب (Esc أو النقر الأيمن يلغي)، ثم تُغلق الشاشة وتُفتح نافذة `LiveTranslateBoxWindow` شبه شفافة وفوق كل النوافذ عند حدود التحديد الفعلية. الصندوق قابل للسحب من شريطه العلوي وتغيير الحجم من المقبض السفلي، وزراه Copy وClose، ونصه يتبع اتجاه اللغة الهدف تلقائياً (RTL). يستثني نفسه من الالتقاط عبر `SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)` مع بديل إخفاء لحظي (حُدِّث لاحقاً إلى إخفاء متزامن؛ راجع الإدخال الأحدث أعلاه)، ويلتقط منطقته عند الحاجة فقط فلا يعيد قراءة نفسه ولا يستهلك المعالج بلا تغيير (بصمة شبكية ومقارنة فروق)، ثم يترجم عبر المحرك المحلي دون إنترنت بعد تسخين الحزمة، ويتوقف تلقائياً عند إغلاق الصندوق. أُصلح اتجاه الناتج ليقلب مربع الناتج كاملاً (الحاوية والتفاف الأسطر والمحاذاة وشريط التمرير) لا النص وحده. صارت أيقونات العجلة السريعة مميزة: Extract Text بإطار مسح `\uEE6F` وTranslate بـ`A字` وFix Layout بلوحة مفاتيح، بلا تكرار. في شريط المهام، النقر الأيسر بلا سحب على مستطيل الحساسات أو على Smart Focus يفتح قائمة قيم الحساسات كاملة، مع بقاء السحب للتمرير الأفقي، ويمين Smart Focus يعيد التدوير التلقائي، والتحويم ولوحة التركيز كما هي. أُعيد تصميم `SensorPopup` ببطاقة بلا عنوان «Sensors» ولا فاصل، وصفوف أيقونة/تسمية/قيمة على خلفية `Surface2` مع تحديث كل ثانية وبقاء الإغلاق بالنقر خارجها أو Escape. البناء نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، ولُقطت `quick-wheel` و`quick-wheel-hover` (الأيقونة الجديدة واضحة) و`sensor-popup` و`live-box` و`translation` و`settings-translation`، وجُرّب اتجاه RTL على TextBox. التعديلات غير ملتزمة ولم يُغلق/يُعاد تشغيل Adawat.

### أُضيف

- **`LiveTranslateBoxWindow.cs` (جديد):** نافذة `WindowStyle=None` و`AllowsTransparency=true` و`Topmost` وغير مفعِّلة (`MakeToolWindow`)، بخلفية شبه شفافة وحد بلون التمييز وزوايا مستديرة؛ شريط علوي للسحب يعرض الزوج والحالة ومؤشر Live وزرَّي Copy/Close، ومقبض تغيير حجم أسفل اليمين؛ مربع نص للقراءة مع تمرير ومحاذاة واتجاه تلقائي حسب الهدف؛ حلقة تحديث غير متزامنة (~700ms) تلتقط منطقة النافذة من سطح المكتب، وتقارن بصمة شبكية مخففة للتفاصيل، وتتجاهل الفروق الصغيرة، فلا تعيد OCR/الترجمة إلا عند تغيّر فعلي؛ تسخين الحزمة مرة واحدة؛ إلغاء نظيف عند الإغلاق؛ يمكن فتح عدة صناديق مستقلة.
- **`ScreenTranslateOverlayWindow.cs`:** زر **Live Box** في شريط الأدوات يدخل وضع التحديد (يُعطَّل التقاط النقرات عن صناديق الترجمة، يتغير المؤشر إلى Crosshair وتظهر حالة إرشادية)، مع مستطيل تحديد بلون التمييز؛ السحب أقل من 140×64 يلغي التحديد، وEsc/النقر الأيمن يخرجان من الوضع دون إغلاق الشاشة؛ يتحقق من وجود الحزمة المثبتة قبل الإطلاق (وإلا يظهر زر Get language pack)؛ يحوّل التحديد من DIP إلى بكسلات لقطة الشاشة الفعلية مع إزاحة الشاشة الافتراضية ثم يغلق الشاشة ويفتح الصندوق الحي بحدوده الفيزيائية الدقيقة.
- **`Native.cs` و`ScreenCapture.cs`:** `SetWindowDisplayAffinity` مع `WDA_EXCLUDEFROMCAPTURE=0x11` و`DwmFlush`، ودالة `CaptureRegion(x,y,w,h)` تلتقط مستطيلاً من شاشة سطح المكتب عبر `BitBlt` و`CAPTUREBLT`.
- **`TranslationWindow.cs`:** تغليف مربع الناتج بـ`outputFrame` وتطبيق `FlowDirection` على الحاوية والمربع معاً حتى ينعكس المربع كاملاً (المحاذاة والالتفاف وشريط التمرير) عند الضغط على RTL/LTR، واعتماد `TextAlignment.Left` كحافة بادئة لتتم محاذاة العربية يميناً والإنجليزية يساراً؛ مربع المصدر يتبع لغة المصدر فقط.
- **`Catalog.cs` و`Wheel/QuickWheelWindow.cs`:** إضافة أيقونة `TextScan` (`\uEE6F` إطار مسح) لأداة Extract Text، وتغيير Fix Layout إلى لوحة مفاتيح `\uE765`، مع بقاء Translate `\uE8C1` وTranslate Screen `\uE774` — كل أيقونة مميزة.
- **`TaskbarMonitorView.cs`:** النقر الأيسر على `_sensorHost` (Unified Dock وGlyph Pills) يفتح `SensorPopup.Show()` إن لم يتجاوز السحب حدّ السحب القياسي، مع بقاء السحب للتمرير والمقبض للتحكم بشريط التمرير والعجلة؛ النقر الأيسر على Smart Focus يفتح القائمة، ويمين الفأرة يعيد التمرير التلقائي، والعجلة تدوّر وتثبّت، والتحويم يعرض لوحة التركيز؛ تحديث التلميح.
- **`SensorPopup.cs`:** إزالة عنوان «Sensors» والفاصل؛ قائمة منسدلة بلا صفّ أيقونات القوائم الافتراضي، وصفوف بطاقات `Surface2` مستديرة فيها شارة أيقونة 30×30 بلون التمييز وتسمية صغيرة وقيمة بارزة قابلة للالتفاف، مع تحديث كل ثانية، وإغلاق بالنقر خارجها أو Escape؛ إضافة `Preview()` للقطات.
- **`Snapshots.cs`:** إضافة `sensor-popup` و`live-box`.

### ما جُرّب

- **البناء:** `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط).
- **اللقطات (بـAPPDATA مؤقت):** `quick-wheel` و`quick-wheel-hover` (600×600) أظهرت Extract Text بإطار المسح الجديد وTranslate بـA字 بلا تكرار، و`sensor-popup` أظهرت البطاقات الست بلا عنوان مع أيقونات وتسميات وقيم، و`live-box` أظهرت الصندوق الشبه شفاف بزوايا مستديرة وشريط علوي وحالة Live ونصاً عربياً RTL ومقبض الحجم، و`translation` و`settings-translation` بقيتا سليمتين بعد تغليف مربع الناتج.
- **اتجاه الناتج:** اختبار WPF مستقل أكّد أن `TextAlignment.Left` مع `FlowDirection=RightToLeft` يظهر يميناً فعلياً (البداية البادئة)، ما يضمن أن RTL/LTR يقلب الموضع الفعلي للنص مع الحاوية.
- **بانتظار المستخدم:** T-48 (تجربة الصندوق الحي بالسحب/تغيير الحجم/الترجمة المستمرة وتحديث المحتوى وثباته، النقر مقابل السحب على الحساسات، قلب اتجاه الناتج بصرياً، والأيقونات الجديدة) وT-46/T-47 المحدّثان.

---

## [تحسين] — تبسيط نافذة الترجمة: أصغر وأكثر إحكاماً، اتجاه تلقائي لمربع الناتج، ولغات مشتقة من المصدر (2026-12-17) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-17. بُسِّطت نافذة Translate: أُزيل النص التوضيحي الطويل وزر **Manage languages…**، وصُغِّرت النافذة إلى عرض 480px بمحتوى أكثر إحكاماً، وبقي عنوانا **From/To** عائمين على حافة المنتقيين دون حجز مساحة إضافية. أصبح مربع الناتج RTL تلقائياً حسب لغة الهدف مع زر RTL/LTR يقلبه ولا يؤثر في مربع المصدر ولا في منتقي اللغة المصدر. صارت قوائم اللغات والاتجاهات تُشتق مباشرة من manifest الحزم (الأسماء وRTL من بيانات الثقافة) بدل قائمة ثابتة، وقُصر منتقي الهدف على الاتجاهات الموجودة فعلاً في نافذة الترجمة وSettings وترجمة الشاشة. حُسِّن المحرك (إعادة استخدام كاش الانتباه المتصالب دون نسخه كل رمز، حد 8 خيوط، قراءة argmax أسرع، تحميل النموذج خارج خيط الواجهة، وتسخين مسبق عند فتح النافذة وتغيير الزوج). البناء نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، وأُعيد التحقق من en→ar بملفات النموذج الحقيقية (تسخين ~2.2s ثم 0.26–0.64s للسطر) ولُقطتا `translation` و`settings-translation`. التعديلات غير ملتزمة ولم يُغلق/يُعاد تشغيل Adawat.

### تغيّر

- **`TranslationWindow.cs`:** إزالة النص التوضيحي وزر Manage languages…؛ العرض 480px بحشوة جسم `(14,10,14,10)` ومربعا نص بارتفاع 100–160px؛ عنوانا From/To عائمان على الحافة العلوية للمنتقيين بلا أعمدة إضافية؛ زر RTL/LTR في الشريط السفلي يبدّل اتجاه مربع الناتج فقط (RTL تلقائي للعربية وLTR لغيرها)، بينما يتبع مربع المصدر لغة المصدر ولا يتأثر بالزر؛ إعادة بناء قائمة الهدف عند تغيير المصدر مع منع الأزواج غير المدعومة؛ تسخين الحزمة المثبتة عند الفتح أو تغيير الزوج أو التبديل.
- **`TranslationCatalog.cs`:** إزالة القائمة الثابتة؛ `Languages` و`SourceLanguages` و`TargetLanguages(source)` تُشتق من `TranslationPackData.Packs`، والأسماء وعلم RTL من `CultureInfo` مع بديل بالرمز الكبير؛ `NormalizePair`/`CanSwap` يحافظان على زوج صالح.
- **`SettingsWindow.cs` و`ScreenTranslateOverlayWindow.cs`:** منتقيا الزوج الافتراضي وفي شريط ترجمة الشاشة يستخدمان اللغات المصدرية والاتجاهات المشتقة من manifest، ويُعاد بناء منتقي الهدف عند تغيير المصدر/التبديل، ويُعطَّل التبديل إن لم يوجد الاتجاه المعاكس.
- **`OfflineTranslationProvider.cs` و`TranslationService.cs` و`TranslationContracts.cs`:** إضافة `WarmupAsync` وتحميل الجلسات داخل `Task.Run`؛ إعادة استخدام كاش الانتباه المتصالب من الخطوة 0 بدل نسخه في كل رمز؛ `ExecutionMode=ORT_SEQUENTIAL` و`IntraOpNumThreads=min(ProcessorCount-1,8)`؛ قراءة argmax من `DenseTensor` مباشرة؛ تسخين الحزمة المثبتة بعد فتح النافذة أو تغيير الزوج أو التبديل.
- **`UI.cs`:** إضافة `ToolWindow.BodyPadding` لضبط حشوة جسم النافذة المضغوطة.

### ما جُرّب

- **البناء:** `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط).
- **ترجمة en→ar بعد التحسين:** باستخدام ملفات النموذج الحقيقية المثبتة محلياً: "Hello world"→"العالم"، "The weather is nice today."→"الطقس لطيف اليوم"، "Where is the nearest hospital?"→"أين هو أقرب مستشفى؟"، "Please turn off the lights and open the window."→"من فضلك أطفئ الأنوار وافتح النافذة"؛ التسخين ~2205ms ثم 262–641ms للسطر، والنص متعدد الأسطر نجح، وإصابة الذاكرة المؤقتة 0ms.
- **الكتالوج المشتق:** طُبع من `Adawat.Core.dll` وتطابق مع manifest: 7 لغات (en, ar, fr, de, es, ru, tr) مع RTL للعربية فقط، والاتجاهات تظهر حسب المصدر (en→ar/fr/de/es/ru، وكل من ar/fr/de/es/ru/tr→en).
- **اللقطات:** `translation` (480px) أظهرت النافذة المضغوطة بلا شرح أو زر Manage languages، مع عنوانَي From/To العائمين وزر RTL؛ و`settings-translation` أظهرت الصفحة بمنتقي الزوج المشتقين. بانتظار المستخدم: T-46 المحدّث (تجربة الزر على الناتج، القوائم المشتقة، والأداء الحي).

---

## [إصلاح] — تبسيط العجلة السريعة: أيقونات بلا تسميات مع حشوة متوازنة (2026-12-17) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-17. أُزيلت التسميات النصية من أسفل أيقونات العجلة السريعة (كانت تلتف داخل البتلات عند تفعيل الأدوات الاثنتي عشرة مثل «Transla / te Screen» و«BlueToo / th») وبقيت الأيقونات وحدها في منتصف كل بتلة، مع اسم الأداة الذي تعرضه بالفعل كبسولة المنتصف عند التأشير. أُضيفت حشوة متوازنة حول الأيقونات وحول نص المنتصف. البناء نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، ولُقطتا `quick-wheel` و`quick-wheel-hover` أظهرتا أيقونات متمركزة وواضحة ومنتقي «Translate Screen» في المنتصف. التعديلات غير ملتزمة ولم يُغلق/يُعاد تشغيل Adawat.

### تغيّر

- **`wheel/QuickWheelWindow.cs`:** استُبدلت `RenderLabel` بـ`RenderIcon`: بلاطة `36×36` بحشوة `8` حول أيقونة بحجم متكيّف (`16.5` عند أكثر من 9 أدوات، `18` حتى 6، `20` لما دونها) متمركزة أفقياً وعمودياً في البتلة؛ تُحذف تسمية العنوان من تحت الأيقونة؛ تُزاد حشوة كبسولة المنتصف إلى `(10,7,10,7)` لتبقى أسماء الأدوات الطويلة مريحة؛ `Preview`/`Make` لرسم العجلة في اللقطات.
- **`Snapshots.cs`:** إضافة `quick-wheel` و`quick-wheel-hover` (تأشير على «Translate Screen»).

### ما جُرّب

- **البناء:** `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط).
- **اللقطات:** `quick-wheel` (600×600) أظهرت 12 بتلة بأيقونات فقط في المنتصف بلا قصّ أو التصاق بالحواف، وكبسولة المنتصف «TOOLS» بحشوة متوازنة؛ و`quick-wheel-hover` أظهرت تأشير البتلة بلون التمييز مع «Translate Screen» في سطرين داخل كبسولة المنتصف.
- **بانتظار المستخدم:** T-47 (العجلة الحية بالفأرة ولوحة المفاتيح، وضع الثيمين، والأيقونات عند تعطيل بعض الأدوات).

---

## [ميزة] — المراحل 9–11: ترجمة دون إنترنت بمحرك ONNX محلي وحزم لغة تُنزَّل عند الطلب ونافذة ترجمة وترجمة الشاشة (2026-12-17) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-17. نُفِّذت المراحل 9 و10 و11 بالخيار **A**: يُشحن محرك الترجمة في التطبيق دون أي نماذج لغوية مسبقة، وينزّل المستخدم حزمة اللغة التي يريدها عند الطلب ثم تعمل الترجمة دون إنترنت تماماً (لا يوجد مزود Online في المنتج). المحرك يعمل على OPUS-MT/MarianMT بصيغة int8 ONNX عبر ONNX Runtime داخل C# مع tokenizer SentencePiece/Unigram مكتوب داخلياً بلا Python. النطاق 7 لغات و11 اتجاهاً: العربية والإنجليزية والفرنسية والألمانية والإسبانية والروسية (بينها وبين الإنجليزية في الاتجاهين) والتركية→الإنجليزية، بحجم ~108–117 MiB للحزمة. أُضيفت صفحة Translation في Settings، ونافذة Translate، وترجمة الشاشة فوق لقطة OCR، وأدوات العجلة السريعة وقائمة Tray، وربط الإعدادات والهجرة والإغلاق واللقطات. البناء نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، وتحققت ترجمة en→ar فعلية بملفات النموذج الحقيقية ونظام إدارة الحزم (تنزيل/استكمال/تحقق/حذف) محلياً؛ التعديلات غير ملتزمة ولم يُغلق/يُعاد تشغيل Adawat.

### أُضيف

- **عقود الترجمة (`Adawat.Core/Translation/TranslationContracts.cs`, `TranslationService.cs`):** `ITranslationProvider` و`TranslationRequest` و`TranslationException` و`TranslationPackMissingException`، و`TranslationService` بواجهة موحدة `TranslateAsync`/`TranslateBatchAsync` مع ذاكرة مؤقتة 600 مدخلاً و`Shutdown`، و`TranslationRuntime` كنقطة وصول واحدة للمخزن والخدمة والمزود. لا يعرف أي كود واجهة تفاصيل ONNX.
- **الكتالوج والبيانات (`TranslationCatalog.cs`, `TranslationPackData.cs`):** 7 لغات (ar, en, fr, de, es, ru, tr) مع علم RTL للعربية، و11 حزمة اتجاهية في manifest مدمج يحمل لكل ملف رابطه على Hugging Face `Xenova/opus-mt-<src>-<dst>` وحجمه وبصمته (SHA-256 للملفات المرفوعة عبر LFS، وgit blob SHA-1 لملف `tokenizer.json`)، مع ترخيص ونسبة المؤلف لكل حزمة (`en-de` و`ru-en`: CC-BY-4.0، والبقية Apache-2.0).
- **مدير الحزم (`TranslationPackStore.cs`):** آلة حالات (NotInstalled/Downloading/Verifying/Installed/Failed)، تنزيل عند الطلب مع دعم Range واستئناف الملفات الجزئية تحت `.downloads\<id>\<file>.part`، تقدّم بالبايت، حدث `Changed` مخفف، تحقق SHA-256 وgit-blob-SHA1 قبل النقل الذري إلى `%LOCALAPPDATA%\Adawat\Translation\Models\<packId>` مع `installed.json` يحمل الترخيص والنسبة، وإلغاء/حذف/مسح الجزئيات، والاستخدام دون إنترنت بعد التثبيت.
- **المحرك (`OfflineTranslationProvider.cs`, `MarianTokenizer.cs`):** تنزيل جلسات ONNX Runtime كسول لكل حزمة، مشفر `input_ids`/`attention_mask` ← `last_hidden_state`، وفك تشفير مدمج `decoder_model_merged_int8.onnx` بحلقة جشعة مع كاش `past_key_values` و`use_cache_branch` والاحتفاظ بكاش الانتباه المتصالب من أول تمريرة، وترجمة سطراً بسطر مع تقسيم السطور الطويلة عند 384 رمزاً وحد 400 رمز جديد، وفحص الإلغاء؛ وtokenizer Unigram/Viterbi خالٍ من الاعتماديات يتعامل مع `▁` و`</s>`/`<pad>`/`<unk>` وتنظيف المسافات قبل الترقيم.
- **ONNX Runtime 1.20.1 مضمّن (`windows\lib\OnnxRuntime`):** `Microsoft.ML.OnnxRuntime.dll` و`onnxruntime.dll` لـwin-x64 وwin-arm64 مع `LICENSE.txt` و`ThirdPartyNotices.txt`، وأُضيفت مراجعته إلى `Adawat.Core.csproj` مع نسخ المكتبة الأصلية حسب `RuntimeIdentifier` ونسخ ملفَّي الترخيص إلى `Licenses\ONNX-Runtime-*.txt` في مخرجات البناء.
- **نافذة الترجمة (`TranslationWindow.cs`):** منتقيا اللغة المصدر والهدف، زر تبديل يعكس النصين ويعكس الاتجاه، مربعا إدخال/إخراج مع RTL للعربية وLTR لغيرها، أزرار Translate (وCtrl+Enter) وCopy وClear وCancel، شريط تقدّم/حالة، تنزيل الحزمة مع الاستئناف من داخل النافذة وإعادة الترجمة تلقائياً بعد التثبيت، رسالة واضحة عند غياب حزمة أو ازدواج اللغتين، وشرح أن الترجمة محلية بالكامل، وزر Manage languages… يفتح Settings ← Translation.
- **Settings ← Translation (`SettingsWindow.cs`، الصفحة 9):** منتقيا الزوج الافتراضي (TranslationSource/TranslationTarget)، قائمة الحزم الإحدى عشرة بحالة كل حزمة (غير مثبتة/تنزيل مع نسبة وحجم/تحقق/مثبتة مع الترخيص والنسبة/فشل) وأزرار Download/Resume وCancel وDelete مع تأكيد الحذف، ملخص عدد الحزم المثبتة والمساحة المخزنة، ومسار التخزين. أُضيفت أداتا Translate وScreen Translation إلى صفحة Tools، وأُضيف الزوج الافتراضي إلى Restore Defaults، مع إلغاء الاشتراك في `Changed` عند تفريغ الصفحة.
- **ترجمة الشاشة (`ScreenTranslateOverlayWindow.cs`):** تلتقط الشاشة بـ`ScreenCapture.CaptureVirtualScreen` بعد إغلاق العجلة، وتقرأ النص بـ`ScreenTextExtractor.ExtractAsync` مع دعم `CancellationToken` (لغة OCR تطابق لغة المصدر إن توفرت وإلا auto)، وتحوّل مواضع الأسطر إلى DIP، وتترجم دفعة واحدة عبر `TranslationBatchAsync`، وتعرض ترجمة كل سطر في مربع فوق/قرب موضعه الأصلي باتجاه RTL للعربية وLTR لغيرها، مع شريط أدوات (منتقيا الزوج، تبديل، حالة، نسخ الكل، إغلاق، إعادة الترجمة عند تغيير الزوج)، النقر على سطر ينسخه، وEscape/زر الإغلاق/النقر الأيمن يغلق دون تعديل الشاشة الأصلية، ودعوة لتنزيل الحزمة إن لم تكن مثبتة مع فتح Settings ← Translation.
- **الربط:** `Settings.cs` يحمل `TranslationSource="en"` و`TranslationTarget="ar"`، والأدوات الجديدة ضمن `EnabledQuickTools` افتراضياً، وهجرة `QuickToolsVersion<2` تضيف `translate` و`screen_translate` دون إعادة تفعيل ما أطفأه المستخدم، وتطبيع أكواد اللغات في `Migrate`؛ `QuickWheelWindow.LoadActiveItems` يضيف الأداتين؛ `Tray.AppMenu` يضيف Translate وTranslate Screen؛ `Program.OnExit` يستدعي `Step("translation", TranslationRuntime.Shutdown)`؛ `Snapshots.cs` يضيف `translation` و`settings-translation`.

### ما جُرّب

- **البناء:** `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، ونسخ `Microsoft.ML.OnnxRuntime.dll` و`onnxruntime.dll` وملفَّي ترخيص ONNX إلى مخرجات Release.
- **ترجمة فعلية دون إنترنت (en→ar):** باستخدام ملفات النموذج الحقيقية المنزَّلة مؤقتاً للاختبار (ليست مضمّنة ولا تُشحن): "Hello world"→"العالم"، "The weather is nice today."→"الطقس لطيف اليوم"، "Where is the nearest hospital?"→"أين هو أقرب مستشفى؟"، "Please turn off the lights and open the window."→"من فضلك أطفئ الأنوار وافتح النافذة"؛ أول تحميل ~3.4s ثم ~0.3–0.7s للسطر، والذاكرة المؤقتة ~1ms، والإلغاء يرفع `OperationCanceledException`، والحزمة غير المثبتة ترفع `TranslationPackMissingException`، و`Shutdown` نظيف.
- **إدارة الحزم فعلياً:** عبر خادم محلي يدعم Range وملفات en-ar الحقيقية: الإلغاء عند ~20MB يترك حالة NotInstalled وجزئياً ~20MB؛ الاستئناف يكمل إلى 117,229,234 بايت ويتحقق من SHA-256 لـonnx/config وgit-blob-SHA1 لـtokenizer.json ويكتب `installed.json` ثم يحذف مجلد التنزيل المؤقت؛ الترجمة من الحزمة المثبتة نجحت؛ الحذف أزال المجلد؛ وبصمة SHA-256 خاطئة فشلت برسالة Checksum mismatch وحذفت الملف الجزئي. كما طابقت بصمات manifest الملفات الحقيقية.
- **اللقطات:** `translation` أظهرت نافذة الترجمة بمنتقيي اللغة وزر التبديل ومربعي النص ورسالة عدم تثبيت الحزمة وزر Download English to Arabic؛ و`settings-translation` أظهرت صفحة الترجمة بالزوج الافتراضي وملخص 0 of 11 وقائمة الحزم بأزرار Download مع أيقوناتها. أُصلح خطأ في التقاط نص الزر (كان يستبدل أيقونة الخط بدل نص العنوان فظهرت مربعات).
- **بانتظار المستخدم:** T-46 (تنزيل حزمة فعلياً من Hugging Face عبر الواجهة، تجربة نافذة الترجمة والاتجاهين، ترجمة الشاشة على سطح المكتب، وأدوات العجلة/Tray). لم يُعدَّل `settings.json` الحي ولم يُغلق/يُعد تشغيل Adawat.

### ملاحظات معروفة

- لا يوجد مزود Online ولا كشف تلقائي للغة (بقرار الخيار A)؛ الاتجاهات المتاحة هي الـ11 المذكورة فقط.
- الترجمة سطراً بسطر فلا سياق بين الأسطر؛ النماذج int8 مضغوطة وقد تختلف جودة الصياغة حسب النص.
- ترجمة الشاشة تحتاج حزمة OCR الخاصة بلغة المصدر مثبتة في Windows؛ وإن غابت تُستخدم لغة الملف الشخصي/العربية كبديل.
- ملفات النماذج الكبيرة نُزّلت في هذه الجلسة إلى مجلد مؤقت للاختبار فقط؛ المنتج لا يحمل أي نموذج ولا يتصل بالشبكة إلا عند ضغط المستخدم Download.

---

## [ميزة] — قائمة قيم الحساسات السريعة من قائمة Tray (2026-12-17) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-17. أُضيف زر **Sensor values** في قائمة Tray بجوار Settings يفتح قائمة صغيرة تعرض القيم الحية لجميع الحساسات (CPU، Memory، GPU، FPS، Storage، Network)، وتُحدَّث كل ثانية أثناء فتحها وتختفي تلقائياً بمجرد النقر خارجها أو الضغط على Escape. البناء نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)؛ التعديلات غير ملتزمة ولم يُغلق/يُعد تشغيل Adawat.

### أُضيف

- **`SensorPopup.cs` (جديد):** قائمة `ContextMenu` صغيرة (`MinWidth=280`, `MaxWidth=380`) بصفوف غير تفاعلية لعرض CPU (الحمل + الحرارة إن وُجدت)، Memory (المستخدم/المتاح/النسبة)، GPU (الحمل + الحرارة أو `—`)، FPS، Storage (اسم الوحدة/القرص الكامل مع R/W والنسبة)، Network (تنزيل/رفع). تُفتح بعد إغلاق قائمة Tray عبر `Dispatcher.BeginInvoke`، وتحدّث القيم بمؤقّت ثانية واحد أثناء فتحها، وتُغلق تلقائياً بـ`StaysOpen=false`.
- **`Tray.cs`:** إضافة `Sensor values` بأيقونة `\uE9D9` قبل `Settings` مباشرة.

### ما جُرّب

- **البناء:** `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط).
- **بانتظار المستخدم:** فتح القائمة من زر النقطة، تحديث القيم حياً، الإغلاق بالنقر خارجها/بـEscape، وسلامة العرض في الثيمين.

---

## [تحسين] — إخفاء الخيارات التابعة، تنعيم حواف تمرير الحساسات، وخيار وحدة التخزين الفيزيائية كاملة (2026-12-16) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-16. ثلاثة تحسينات متابعة: (1) **إخفاء الخيارات التابعة:** كل مجموعة خيارات لا معنى لها قبل تفعيل المفتاح/الوضع المتحكم بها تُخفى وتظهر فوراً عند تفعيله — لغة OCR وخيارات استخراج النص حتى يُفعَّل Extract Text (OCR)، وقسم Smart Focus Slot (التدوير والأساسي) إلا في تخطيط Smart Focus، وMemory readout حتى يُفعَّل Memory، ومنتقي Storage drive وشرحه حتى يُفعَّل Storage read/write، وقائمة وحدات النافذة العائمة حتى تُفعَّل النافذة العائمة، وأقسام التنبيهات ومقاييسها حتى يُفعَّل Show Adawat alerts. لا يوجد في الإعدادات خيار يعتمد على ثيم حرفي، ففُهم الطلب على أنه إخفاء الخيارات المعتمدة على تفعيل وضع/مفتاح. (2) **تنعيم حواف التمرير:** بدل القطع الحاد للكبسولة الجزئية عند حافتي منفذ الحساسات، أُضيف تلاشٍ شفاف ناعم (10dip) على الحافة التي يوجد خلفها محتوى مخفي فقط (يسار عند التمرير، ويمين قبل النهاية)، ويختفي عند عدم وجود فائض؛ ووُضع الشريط داخل `Canvas` داخل المنفذ المقصوص حتى يحتفظ بعرضه الكامل ولا يتحرك القص مع المحتوى. (3) **وحدة التخزين الفيزيائية كاملة:** عند احتواء القرص الفيزيائي على أكثر من وحدة جاهزة يظهر في منتقي Storage drive خيار **Whole disk** لكل قرص (`PHYS0`، `PHYS1`…) يجمع سعات الوحدات ومتاحها وسرعات القراءة/الكتابة، ويعرض على الكبسولة/الخلية شارة `NVMe` أو `SSD` أو `DISK` بدل الحرف، مع قبول `Migrate` لمعرفات `PHYS<n>` وتسمية تنبيهات التخزين بها. البناء نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، واللقطات أكدت التلاشي على الحافتين في التخطيطين، وظهور `NVMe` لـ`PHYS0` على النافذة العائمة؛ التعديلات غير ملتزمة ولم تُنشر ولم يُغلق/يُعد تشغيل Adawat.

### أُضيف

- **خيار وحدة التخزين الفيزيائية (`StorageMetrics.cs`):** `StorageVolume` يحمل `DeviceNumber` و`Parts` و`Badge`، و`StorageMonitor.PhysicalIdPrefix = "PHYS"` و`IsPhysicalId` و`PhysicalVolumes()` التي تجمع الوحدات الجاهزة حسب رقم الجهاز الفيزيائي وتُدرج فقط الأقراص التي تحتوي أكثر من وحدة (مع جمع `Total`/`Free` وأخذ الطراز من أول وحدة ذات اسم، والشارة `NVMe`/`SSD`/`DISK` عبر `ShortBadge`). `Selected()` و`Live()` يفهمان `PHYS<n>`، و`DisplayName(volume)` يعيد الشارة إن وُجدت وإلا المعرف، و`PhysicalInfo(root)` يستبدل `DeviceName` ويخزن `(Model, Number)`.
- **منتقي Settings ← Taskbar:** تُضاف خيارات `Whole disk · model · C: + D: · total · free` بعد الوحدات المفردة وقبل `All drives`، ويقبل `Settings.Migrate()` معرفات `PHYS<n>` بصيغة قانونية ويصفّر غير الصالح. تسمية تنبيهات التخزين في `AlertMonitor` تتبع الاسم الجديد مثل `Storage NVMe (C:, D:)`، وخلية `StorageCell` في النافذة العائمة والتلميحات تستخدم `DisplayName` وتذكر «whole disk».
- **إخفاء الخيارات التابعة (`SettingsWindow.cs`):** `ocrOptions` تظهر مع تفعيل Extract Text (OCR)؛ `focusOptions` تظهر فقط عند اختيار Smart Focus Slot؛ `ramOptions` مع تفعيل Memory؛ `storageOptions` (المنتقي والشرح) مع تفعيل Storage read/write؛ `overlaySensors` مع تفعيل النافذة العائمة؛ و`alertsBody` (كل أقسام المقاييس) مع تفعيل Show Adawat alerts. التبديل يتم بتغيير `Visibility` للمجموعات القائمة دون إعادة بناء الصفحة.

### أُصلح

- **قصّ/قطع الكبسولات أثناء التمرير (`TaskbarMonitorView.cs`):** صار `_sensorStrip` داخل `Canvas` داخل `Border` المقصوص (`_sensorClip`) حتى لا يضغط التخطيط عرض الشريط ولا ينتقل قصّه مع `TranslateTransform`، وأصبح `UpdateSensorMask` يبني `LinearGradientBrush` جديداً كل تحديث على `_sensorStrip` بإحداثياته المحلية مع تعويض الإزاحة: شفافية 0→255 خلال ~10dip على الحافة اليسرى فقط عند `_sensorOffset > 0.5` وعلى اليمنى فقط قبل نهاية المحتوى، ويُمسح القناع عند عدم وجود فائض. تحقّق فحص البكسلات من تدرّج الشفافية على الحافتين في `taskbar-dock-scrolled` و`taskbar-glyph-scrolled`.

### ما جُرّب

- **البناء:** `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط).
- **اللقطات:** `taskbar-dock-scrolled` و`taskbar-glyph-scrolled` أظهرتا تلاشياً ناعماً على الحافتين مع بقاء الشبكة/الموسيقى خارج المنطقة؛ واختبار `PHYS0`/`PHYS1` في الذاكرة عبر متغير بيئة للقطة (دون حفظ في `settings.json`) أظهر `NVMe` على خلية النافذة العائمة وشريط المهام، ووجود القرصين الفيزيائيين (Disk 0: C:+D: وDisk 1: E:+F:+G:+I:) في البيانات.
- **بانتظار المستخدم:** تأكيد T-42/T-43 السابقين إضافةً إلى التحقق الحي من إخفاء/ظهور الخيارات التابعة، وملمس التلاشي أثناء التمرير الفعلي، واختيار Whole disk ورؤية الشارة والسرعات المجمّعة والتنبيه.

---

## [ميزة] — Smart Focus باختيار حساس أساسي، تمرير أفقي للحساسات، وتنبيهات العتبات (2026-12-16) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-16. أُضيف في **Smart Focus Slot** اختيار الحساس الأساسي (CPU/Memory/GPU/FPS/Storage) مع مفتاح **Auto-rotate every 4 seconds**؛ الأساسي يظهر أولاً عند التدوير ويثبت وحده عند تعطيله، والنقر يفتح اللوحة فقط في الوضع الثابت، وإذا عُطّل الأساسي يحل محله أول حساس مفعّل. وفي **Unified Dock** و**Glyph Pills** صار مستطيل الحساسات وحده **قائمة تمرير أفقية** عند ضيق الشريط مع شريط تمرير رفيع (3px) يظهر فقط عند الفائض ودعم عجلة الفأرة والسحب، بينما تبقى الشبكة والموسيقى خارج المنطقة وتُطوى في `⋯` كملجأ أخير، وبلا زيادة في الحجز. وأُضيفت **تنبيهات العتبات** في صفحة Settings ← Alerts الجديدة (حرارة CPU/GPU، حمل CPU/GPU، ذاكرة مستخدمة/حرة، مساحة تخزين مستخدمة/حرة، انخفاض FPS) تعرض بطاقة Adawat أعلى الشاشة بنفس لغة Hud، غير مفعِّلة ولا تسرق التركيز، مع طابور وبقاء 6s وإيقاف مؤقت عند المرور ونقر للإخفاء، وتفعيل بعد تجاوز مستمر ثانيتين وتهدئة 5 دقائق وإعادة تسليح بهامش، وتجاهل القراءات المفقودة، وزر Test alert. نجح البناء بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، وأُعيد رسم اللقطات للمقاطع والإعدادات وبطاقة التنبيه. التعديلات غير ملتزمة ولم تُنشر ولم يُغلق/يُعد تشغيل Adawat؛ التحقق الحي في T-42 وT-43.

### أُضيف

- **`Settings.cs`:** `SmartFocusSensor { Cpu, Ram, Gpu, Fps, Storage }`، و`TaskbarFocusRotate = true` و`TaskbarFocusSensor = Cpu`، وحقول التنبيهات: `AlertsEnabled = true`، حرارة CPU/GPU مفعّلة بحد 85° (ويحتاجان المساعد)، حمل CPU/GPU معطّل افتراضياً بحد 95%، ذاكرة مستخدمة مفعّلة 90%، ذاكرة حرة معطّلة 1.0 GB، تخزين مستخدم 90% وتخزين حر 5.0 GB معطّلان، وFPS منخفض 30 معطّل. أضيفت تحقق `Migrate` لكل حد عبر `Limit` (بما فيها الحد الأدنى لكل مقياس) وتصحيح قيمة `TaskbarFocusSensor` غير الصالحة.
- **`TaskbarMonitorView.cs` — Smart Focus:** `PrimaryFocusIndex()` يعيد الأساسي إن كان مفعّلاً وإلا أول حساس مفعّل، و`FocusOrder()` يرتّب التدوير بدءاً بالأساسي ثم بقية الحساسات المفعّلة. عند تغيير الأساسي/التدوير يعاد ضبط الموضع إلى الأساسي ورفع التثبيت؛ وعند تعطيل التدوير يبقى الموضع على الأساسي دائماً، والنقر يفتح لوحة التفاصيل فقط بلا تبديل، ويمين الفأرة يعيد الوضع التلقائي من الأساسي. تلميح الكبسولة يوضّح الحساس الأساسي وحالة التدوير.
- **`TaskbarMonitorView.cs` — مستطيل تمرير الحساسات:** `CreateSensorViewport` يضع `_sensorHost` (Grid بارتفاع الشريط) في الصف، داخله `_sensorClip` (يقصّ المحتوى) و`_sensorTrack`/`_sensorThumb` (شريط رفيع 3px بلون `Theme.Line`/`Theme.LineStrong` يتلون Accent عند المرور والسحب)؛ `_sensorStrip` يحمل كبسولة Unified Dock أو كبسولات Glyph Pills فقط. `FitSensors` يقلّص عرض المنفذ من العرض الطبيعي أولاً قبل أي طي، ويطوي الموسيقى ثم الشبكة فقط إذا هبط المتاح تحت `SensorMinWidth = 56`، ويعيد `DotWidth + غير الحساسات + viewport`؛ `ApplyVisibility` يخفي/يظهر الحساسات دون طي، ويستدعي `UpdateSensorViewport` التي تحسب الفائض وتظهر الشريط عند `content > viewport` فقط. عجلة الفأرة تحرّك بمقدار 35% من المنفذ بحد أدنى 24px، والسحب يحرّك المقبض أو المحتوى، ويُقصّ الإزاحة عند الحدود. لا يتأثر Smart Focus ولا الشبكة/الموسيقى/النقطة.
- **`AlertMonitor.cs` (جديد):** مؤقّت كل ثانية يفحص `SystemMonitor.Current` و`StorageMonitor.Selected()` مقابل الإعدادات. يتطلب تجاوزاً مستمراً ثانيتين (`Sustain`) قبل الإطلاق، ثم `Cooldown` 5 دقائق لكل مقياس، ولا يعيد التسليح إلا بعد التعافي بهامش (3° للحرارة، 5% للحمل، 3% للذاكرة، 0.25 GB للذاكرة الحرة، 3% لمساحة التخزين، 0.5 GB للتخزين الحر، 5 FPS للإطارات)، ويتجاهل القيم الفارغة/غير المنتهية (حرارة بلا مساعد، FPS بلا إطارات، تخزين بلا وحدات). رسائل التخزين تتبع القرص المختار أو «All drives» (مع اسمه)، والذاكرة تعرض المستخدم والمتاح والإجمالي بالجيجابايت.
- **`AlertNotifier.cs` (جديد):** `AlertNotifier.Show` يضيف التنبيه إلى طابور ويظهر بطاقة `AlertToast` واحدة تلو الأخرى بنفس لغة Hud (خلفية `HudBg` وحدود `LineStrong` وظل وزوايا `RadiusLarge` وأيقونة تنبيه بلون `Danger`). النافذة `Topmost` وبلا تفعيل (`MakeToolWindow(clickThrough:false)` تعطي `WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW`) وتظهر أعلى منتصف شاشة المؤشر، تبقى 6 ثوانٍ مع Fade 200ms، تتوقف عند مرور المؤشر وتُغلق بالنقر. فيها `ShowTest()` و`Preview()` للقطة، و`Shutdown()` يفرغ الطابور ويغلق البطاقة. `AlertToast` تتتبع `WindowLifecycle`.
- **`Program.cs`:** `AlertMonitor.Start()` بعد تشغيل الشريط والنافذة العائمة، و`AlertMonitor.Stop()` و`AlertNotifier.Shutdown()` ضمن خطوات `OnExit` المعزولة.
- **`SettingsWindow.cs`:** صفحة **Alerts** جديدة (التسلسل صار 9 صفحات: Appearance، Shortcuts، Tools، Taskbar، Alerts، Network، Results، Compression، General) فيها مفتاح التنبيهات وزر Test alert وشرح السلوك، ثم أقسام Temperatures وLoad and memory وStorage وFrame rate؛ لكل مقياس مربع تفعيل ومنزلق حد مع إعادة تعيين، وتُعطَّل عناصر الحد بصرياً عند إيقاف المقياس. أُضيف قسم **Smart Focus Slot** في صفحة Taskbar (مفتاح Auto-rotate ومنتقي Primary sensor)، وحُدّثت شروحات Layout وStorage، وأُضيفت كل الحقول الجديدة إلى Restore Defaults.
- **`Snapshots.cs`:** `"settings-alerts"` للصفحة 4 و`"settings-network"` للصفحة 5 بعد إزاحة الفهرس، و`"alert-toast"` لبطاقة التنبيه.

### ما جُرّب

- **البناء:** `dotnet build src\Adawat.App\Adawat.App.csproj -c Release --no-restore` نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط).
- **اللقطات:** `taskbar-dock` (760×80) و`taskbar-glyph` (760×80) أظهرتا المحتوى كاملاً داخل المنفذ مع شريط التمرير الرفيع ظاهراً على الحافة السفلية عند وجود فائض، و`taskbar-focus` (532×80) بقيت سليمة، و`settings-taskbar` (1640×1196) أظهرت قسم Smart Focus Slot ومفتاح Auto-rotate ومنتقي Primary sensor، و`settings-alerts` (1640×1196) أظهرت صفحة Alerts بكل أقسامها، و`alert-toast` أظهر بطاقة التنبيه بنفس أسلوب Hud (عنوان «CPU temperature» ورسالة 91° بحد 85° وأيقونة تحذير). لم يُعدَّل `settings.json` الحي ولم يُشغَّل/يُغلق Adawat المفتوح.
- **بانتظار المستخدم:** T-42 (اختيار الأساسي وتشغيل/إيقاف التدوير، وتعطيل الأساسي، والتمرير بالعجلة والسحب والمقبض في التخطيطين، وعدم كسر الشبكة/الموسيقى/`⋯`) وT-43 (ظهور التنبيه أعلى الشاشة بلا سرقة تركيز، تعدد التنبيهات في الطابور، الإيقاف عند المرور والنقر، وتحقق العتبة الحقيقية والتهدئة والإعادة).

---

## [ميزة] — حساس قراءة/كتابة القرص ودعم ملء الشاشة تلقائياً لكل الألعاب (2026-12-16) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-16. أُضيف حساس خامس **DISK** يقرأ سرعتي القراءة والكتابة للقرص المختار أو لمجموع كل الأقراص الثابتة (خيار «All drives (combined)») ويعرضهما بالميجابايت دائماً، ويظهر في شريط المهام (بالتخطيطات الثلاثة) وفي النافذة العائمة بجانب CPU/RAM/GPU/FPS، مع تلميح تفصيلي للسعات والاختيار من قائمة كل وحدات التخزين المتصلة (الأقراص الداخلية والخارجية والفلاشات وذاكرات SD) بطرازها وسعتها الكاملة والمتاحة. وصار دعم ملء الشاشة **دائماً ومشمولاً لكل الألعاب والبرامج** بدل خيار خاص بـGTA V: يحوّل GTA V إلى Borderless تلقائياً عند تفعيل النافذة العائمة، وعندما يكتشف Windows أي برنامج Direct3D في ملء شاشة حصري يضيف طبقة التوافق `DXMAXIMIZEDWINDOWEDMODE` لملفه التنفيذي لتُطبَّق عند تشغيله التالي، مع تسجيل ما أضافه Adawat فقط وإمكان إزالته من قائمة النافذة العائمة. لا حقن ولا خطّافات على عمليات الألعاب. نجح البناء بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، وتحقّقت عدّادات PDH حياً (كتابة 16MB ظهرت ≈7.8MB/s)، ورُسمت لقطات الشريط واللوحة والإعدادات. التعديلات غير ملتزمة ولم تُنشر ولم يُغلق/يُعاد تشغيل Adawat؛ التحقق الحي في T-40 وT-41.

### أُضيف

- **`StorageMetrics.cs` (جديد):** `StorageVolume` (حرف القرص والتسمية والسعة الكاملة والمتاح ونسبة الاستخدام وعلامة القابل للإزالة وطراز الجهاز)، و`StorageRate`، و`StorageMonitor` يقرأ `\LogicalDisk(*)\Disk Read Bytes/sec` و`\LogicalDisk(*)\Disk Write Bytes/sec` عبر `PdhAddEnglishCounter` (أسماء إنجليزية لا تتأثر بلغة Windows)، بلا صلاحيات مرتفعة ودون لمس القرص. سرد `Volumes()` يضم كل قسم جاهز من النوع Fixed أو Removable (القرص الداخلي والخارجي، الفلاشة، ذاكرة SD) ويستخرج الطراز الفعلي عبر `IOCTL_STORAGE_GET_DEVICE_NUMBER` ثم `IOCTL_STORAGE_QUERY_PROPERTY` بلا رفع صلاحية (ويفشل بهدوء إلى اسم فارغ)، وتُخزَّن القائمة 5s. أول جمع基线، والعيّنة تُحدَّث كل 400ms على الأكثر، و`Selected()` يتبع `Settings.StorageVolumeId` أو أول وحدة أو يعيد وحدة مجمّعة عند `AllVolumesId` (`ALL`) بجمع السعات والمتاح، و`Live("ALL")` يجمع سرعات كل الوحدات، و`Stop()` يغلق استعلام PDH ويصفّر الحالة والذاكرات.
- **اختيار القرص في Settings ← Taskbar:** مفتاح «Storage read/write» أفقي، ومنتقي «Storage drive» يعرض كل وحدة تخزين جاهزة مع حرفها وسعتها الكاملة والمتاحة وتسميتها والطراز الفعلي (مثل `C:  176 GB total · 2.2 GB free · PM981 NVMe SED Samsung…`، مع وسم removable للفلاشات)، والتلميح يحمل النص كاملاً، ثم خيار **«All drives (combined, …)»** في آخر القائمة يجمع كل وحدات التخزين المتصلة كوحدة واحدة (السرعتان مجموع، والسعات ونسبة الاستخدام مجموع). القيمة تُعرض **بالميجابايت دائماً** (`R 12.3M`فوق `W 3.2M`)، والاختيار الواحد يغذّي الشريط واللوحة معاً.
- **مقطع DISK في `TaskbarMonitorView.cs`:** الحساسات صارت خمسة عبر `SensorCount`، ولكل تخطيط مقطع/كبسولة خامسة، وسرعتا القراءة والكتابة تُعرضان **مكدّستين فوق بعضهما** (`R 12.3M` فوق `W 3.2M`) بالميجابايت الثابتة وبغضّ النظر عن وحدة الشبكة، مع إسقاط عنوان DISK في Unified Dock ليتّسع السطران داخل الكبسولة، وأيقونة قرص متجهية في Glyph Pills، وتلميح يعرض حرف القرص أو `ALL` وتسميته والسرعتين الدقيقتين بـMB/s والمستخدم/المتاح/الكل والنسبة. العرض يُحسب لكل مقطع من سطر واحد (`R 8888M`) فلا يضخّم القرص بقية المقاطع، و`DISK` يُطوى أولاً عند ضيق الشريط، ويُلوَّن السطران بلون Accent في الشريط ولوحة التفاصيل إذا تجاوز المستخدم 90%، وتدخل لوحة Smart Focus في صف ثالث بعرض العمودين.
- **`StorageCell` في `SensorOverlay.cs`:** خلية تعرض حرف القرص (`C:` أو `ALL`) ثم سطرَي القراءة والكتابة **مكدّستين** (`R 12.3M` فوق `W 3.2M`)، وتلميحها يحمل السرعتين الدقيقتين بـMB/s والسعات، وتُلوَّن Accent عند امتلاء القرص (أو مجموع الأقراص)، والنقر يفتح This PC. أُضيفت أداة `storage` إلى `OverlayWidgets.All` (مفعّلة افتراضياً) فتظهر في اللوحة ومفاتيح Settings تلقائياً.
- **`Settings.cs`:** `TaskbarStorage = true` و`SensorOverlayStorage = true` و`StorageVolumeId = ""` (فارغ = أول وحدة تخزين، و`ALL` = مجموع كل الوحدات)، وفحص `Migrate` يقبل `ALL` ويصفّر أي معرف قرص غير صالح، وحُذف `SensorOverlayGtaBorderless`.
- **`Tray.cs`:** عنصر «Storage read/write» في قائمة النقطة مع بقية وحدات الشريط.
- **`Program.cs`:** `StorageMonitor.Stop` ضمن خطوات `OnExit` المعزولة.

### تغيّر

- **دعم ملء الشاشة صار دائماً لا خياراً:** حُذف مفتاح «Keep GTA V borderless» وسطر `SensorOverlayGtaBorderless` من الإعدادات و`Restore Defaults`. متى كانت النافذة العائمة مفعّلة يعمل الدعم تلقائياً.
- **`GameOverlayCompat.cs` أُعيد بناؤه:** (1) يحوّل GTA V إلى `<Windowed value="2" />` مع نسخة `.adawat-backup` مرة واحدة والحفاظ على الترميز، ولا يكتب أثناء تشغيل `GTA5*` ويعيد المحاولة كل 5s. (2) يستدعي `SHQueryUserNotificationState`، وإذا كانت الحالة `QUNS_RUNNING_D3D_FULL_SCREEN` يحصل على ملف العملية الأمامية عبر `QueryFullProcessImageNameW` ويضيف `DXMAXIMIZEDWINDOWEDMODE` إلى `HKCU\...\AppCompatFlags\Layers` ويسجّل المسار في `%APPDATA%\Adawat\overlay-compat.json`. الطبقة تُقرأ عند بدء العملية، لذا تظهر عند التشغيل التالي بلا أي تدخّل في اللعبة الجارية.
- **إزالة آمنة:** عنصر «Undo fullscreen compatibility fixes» في قائمة النافذة العائمة بزر أيمن يزيل الرمز الذي أضافه Adawat فقط من المسارات المسجّلة ويحافظ على أي رموز أخرى لنفس الملف، ثم يحذف سجل التتبع.
- **وصف Settings:** شُرح الحساس الخامس في وصف Layout، وأُزيل مفتاح GTA، وأصبح شرح النافذة العائمة يوضح أن الدعم دائم ومشمول لكل برنامج Direct3D مع خطوة إعادة فتح اللعبة مرة واحدة بعد وسمها.

### أُصلح

- **زحام Unified Dock بعد الحساس الخامس (2026-12-16):** كان عرض المقطع يُحسب من أوسع نص بين كل الحساسات ويُطبَّق على المقاطع الخمسة بالتساوي، فزوج القرص `0.0M/0.0M` ضخّم مقاطع CPU/RAM/GPU/FPS وترك فيها فراغاً كبيراً ودفع الشريط إلى حجز مساحة أوسع من الحاجة. صار لكل مقطع عرضه المحسوب من نصوصه وحدها عبر `ComputeDockSegmentWidths` و`SegmentWidth`، ويُجمع عرض المقاطع الظاهرة فقط في `TotalFor` وفي `_dockPill.Width`، فبقي عرض القرص في عموده ولم يعد يؤثر في بقية المقاطع.
- **تكديس قراءة/كتابة القرص (2026-12-16):** بدل سطر واحد عريض `0.0M/0.0M`، تُعرض السرعتان فوق بعضهما (`R 0.0M` ثم `W 0.0M`) في Unified Dock (بلا عنوان DISK ليتّسع السطران في 32px) وفي كبسولة Glyph Pills وفي خلية النافذة العائمة وفي لوحة Smart Focus (بخط 8 وخلف اسم DISK)، وفي بطاقة DISK الممتدة في لوحة التفاصيل. القيمة المجمّعة تبقى في `_sensorValues[4]` للتلميح وملخّص الطي. انخفضت لقطة النافذة العائمة من 1248 إلى 1184 عرضاً (وارتفعت 156→176 لسطرين)، وضيقت Smart Focus من 444 إلى 364 بكسل، وبقي Unified Dock 656 بكسل مع خمسة حساسات وشبكة، وارتفعت لوحة التفاصيل 324→354 لسطرَي DISK.
- **تلميح DISK:** صار يقول «Choose one disk or all drives combined in Settings.» بدل ذكر وحدة قراءة لم تعد تخصّ القرص.
- **شمول جميع وحدات التخزين (2026-12-16):** كان سرد الأقراص يقصر على `DriveType.Fixed` بلا طراز، فلا تظهر الفلاشة أو الهارد الخارجي ولا يميّز المستخدم Samsung من غيره. صار `Volumes()` يضم Fixed وRemovable الجاهزين مع السعة الكاملة والمتاحة لكل وحدة والطراز الفعلي المستخرج بـIOCTL بلا رفع صلاحية، وعُرض ذلك في منتقي Settings وفي تلميحه، مع فتح مقبض وحدة التخزين عبر `\\.\C:` بدل `C:\` (الأخير مسار مجلد ويفشل بـERROR_PATH_NOT_FOUND). اختير «All drives (combined)» ليضم الآن كل الوحدات المتصلة لا الأقراص الثابتة وحدها، وتحدّثت نصوص «No storage drive found.».

### ما جُرّب

- **البناء:** `dotnet build src\Adawat.App\Adawat.App.csproj -c Release` نجح في 2026-12-16 بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط).
- **عدّادات PDH حياً:** برنامج تحقق صغير مرجع `Adawat.Core.dll` سرد الأقراص C:…I:، وبعد كتابة ملف 16MB ظهر `Disk Write Bytes/sec ≈ 7.8MB/s` مع `Available=true` وتحديث كل 500ms، وطابق `Live(ALL)` مجموع `Live` لكل قرص في العيّنة نفسها، وأعاد `Selected()` عند `ALL` سعة إجمالية 1.01 TB ونسبة استخدام 97.1%، ما يثبت صحة المسار وأسماء المثيلات والجمع.
- **اللقطات:** `taskbar-dock` أظهرت المقاطع الخمسة بكل مقطع بعرض نصه وبقاء الطي؛ `taskbar-glyph` أظهرت الكبسولات و`⋯` بعد طيّ DISK أولاً؛ `taskbar-focus-panel` أظهرت خمسة حساسات في 2×3 مع DISK بعرض العمودين وسطرَيه المكدّسين؛ `sensor-overlay` أظهرت `ALL` ثم `R 0.0M` فوق `W 0.0M` مع بقية الخلايا (1184×176 بدل 1248×156)؛ و`settings-taskbar` أظهرت مفتاح Storage وشرح Layout الخمسة. ظهرت السرعتان بالميجا مكدّستين في كل الأسطح بغضّ النظر عن وحدة الشبكة `Bytes`، وتلوّنتا باللون الساخن لأن القرص شبه ممتلئ (أكثر من 90%). لم يُعدَّل `settings.json` ولا `settings.xml` للعبة في هذه الجلسة، ولم يُشغَّل/يُغلق Adawat المفتوح.
- **بانتظار المستخدم:** T-40 (اختيار القرص أو مجموع كل الأقراص، ووحدة الميجا، ومطابقة السرعات الحقيقية، وتنبيه الامتلاء والطي) وT-41 (إضافة الطبقة لأول لعبة ملء شاشة حصري، تطبيقها عند التشغيل التالي، وإزالة Adawat لها فقط دون المساس بباقي الرموز).

---

## [إصلاح] — إغلاق Adawat ينهي كل المهام، وGTA 5 يعمل Borderless فوق النافذة العائمة (2026-12-16) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-16. عولجت ملاحظتان: (1) إغلاق Adawat كان يترك المساعد المرتفع ومهمته المجدولة وPresentMon وبعض النوافذ/الخطّافات تعمل، وصار `OnExit` ينفّذ تنظيفاً كاملاً معزولاً خطوة بخطوة، والمساعد يراقب الواجهة (PID الأب أو كائن المثيل الواحد) ويتوقف عند خروجها أو انهيارها، وJob Object يقتل PresentMon/مثبّت PawnIO إن قُتل المساعد. (2) GTA 5 بوضع Fullscreen الحصري لا يقبل أي نافذة عائمة عادية، فأُضيف خيار افتراضي يحوّل `settings.xml` إلى `<Windowed value="2" />` (Borderless) مع نسخة `.adawat-backup` مرة واحدة، ويحافظ على ترميز الملف، ولا يكتب أثناء تشغيل اللعبة، ويعيد التطبيق بعد إغلاقها؛ لا حقن ولا لمس لعملية اللعبة. نجح البناء بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). التعديلات غير ملتزمة ولم تُنشر ولم يُغلق/يُعد تشغيل Adawat؛ التحقق الحي في T-38 وT-39.

### أُضيف

- **`GameOverlayCompat.cs` (جديد):** يحوّل GTA V إلى Borderless بأمان عبر `%USERPROFILE%\Documents\Rockstar Games\GTA V\settings.xml` (يستبدل `<Windowed value="0|1" />` بـ`2`)، مع نسخة `.adawat-backup` مرة واحدة، والحفاظ على UTF‑8/UTF‑16 وBOM، وتخطي الكتابة أثناء تشغيل `GTA5*` وإعادة المحاولة كل 5s بعد إغلاقها، ورسائل نجاح/فشل واضحة.
- **خيار «Keep GTA V borderless for the overlay»** في Settings ← Taskbar ← Sensor overlay، افتراضياً `true` ويُطبَّق فقط حال تفعيل النافذة العائمة، ويُعاد في Restore Defaults، ويظهر أيضاً في قائمة النافذة العائمة بزر أيمن.
- **`SensorOverlayGtaBorderless`** في `Settings.cs`، ومؤقّت صيانة في `SensorOverlayWindow` يعيد التطبيق بعد إغلاق اللعبة.
- **`SensorBridge.LinkAlive`/`WaitForLinkClosed`:** قياس حياة الأنبوب نفسها لانتظار خروج المساعد عند الإغلاق بدل الاعتماد على حداثة آخر قراءة.
- **Job Object في `SensorHelperRuntime`:** `JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE` يُسند إلى PresentMon ومثبّت PawnIO، فيُقتلان تلقائياً عند إغلاق مقبض المهمة أو موت المساعد.
- **`QuickWheel.Shutdown`:** إغلاق نافذة العجلة السريعة الوحيدة وتفريغ مرجعها عند الخروج.

### أُصلح

- **تنظيف الخروج:** `Program.cs` يغلق Floats والعجلة السريعة وشريط المهام والنافذة العائمة والموسيقى ونافذة العجلة والمفاتيح العامة والمراقبات، ثم يطلب `quit` من المساعد وينتظر 3s ويوقف الجسر وينهي المهمة عند الحاجة، ثم يفكّ خطّاف السحب؛ كل خطوة داخل `Step` كي لا يُسقط فشلٌ واحدٌ بقية التنظيف.
- **حراسة المساعد:** `WatchMainApp` يراقب PID الأب في مسار UAC أو كائن `Local\Adawat.SingleInstance` في مسار المهمة، فيتوقف عند خروج الواجهة أو انهيارها، ويتوقف وحده بعد دقيقتين بلا واجهة، ويوجد مؤقّت خروج قسري بعد 8s إن علقت مكتبة الحساسات.
- **`quit` مقابل `shutdown`:** `quit` يوقف المساعد ويبقي تعريف مهمة `Adawat Sensors` لتسجيل الدخول التالي، بينما `shutdown` (زر Disable) يحذف المهمة كما كان؛ ويمنع علم `_exiting` أي إعادة تشغيل أثناء الخروج.
- **سباق إغلاق الأنبوب:** فحص `_shutdown` بعد إنشاء خادم الأنبوب يمنع تعليق `WaitForConnection` إذا وصل طلب الإغلاق بين الإنشاء والإسناد.

### ما جُرّب

- **البناء:** `dotnet build src\Adawat.App\Adawat.App.csproj -c Release` نجح في 2026-12-16 بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط).
- **تحقق ساكن (S-148…S-151):** تغطية مسار `OnExit` كاملاً، وحراسة المساعد بمسارَي PID/المثيل، وJob Object، وتحويل GTA V مع الحفاظ على الترميز والنسخة الاحتياطية وعدم الكتابة أثناء اللعب.
- **الحالة:** لم يُعدَّل ملف `settings.xml` للعبة في هذه الجلسة (بقي `<Windowed value="0" />`) ولم يُشغَّل/يُغلق Adawat المفتوح عند المستخدم. **بانتظار المستخدم:** T-38 (لا بقاء لأي عملية/مهمة بعد الإغلاق أو إنهاء الواجهة) وT-39 (ظهور اللوحة فوق GTA 5 بعد إعادة تشغيل اللعبة مرة واحدة).

---

## [إصلاح وتحسين] — تسريع زر مساعد الحساسات، إضافة الشبكة والموسيقى للنافذة العائمة، وتثبيتها فوق الألعاب (2026-12-15) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-15. عولجت أربع ملاحظات من الاستخدام الحي: (1) زر «Enable temperature & FPS…» كان يجمّد واجهة Settings أثناء انتظار `schtasks` وUAC ثم يتأخر الاتصال بالمساعد؛ صار التفعيل والتعطيل يعملان في الخلفية مع حالة «Starting…/Stopping…» فورية، وتُفتح أنبوب المساعد قبل تهيئة العتاد، ويستقصي الجسر الاتصال كل 200ms، ومهمة `Adawat Sensors` تُنشأ عبر XML بلا قيود البطارية. (2) أُضيفت خليتا **Network** و**Music** (مع أزرار السابق/التشغيل/التالي والنقر لفتح النوافذ) إلى النافذة العائمة، وأُنشئ سجل `OverlayWidgets` يولّد خلايا النافذة ومفاتيح Settings معاً فأي أداة تُضاف لاحقاً تظهر تلقائياً. (3) أُضيف حارس `ForceTopmost` كل 500ms يعيد `HWND_TOPMOST` وأسلوب النافذة دون سرقة التركيز فوق الألعاب ذات النافذة، مع معالجة تغيير العرض/DPI. (4) بقي حدّ Windows المعروف: الألعاب بوضع exclusive fullscreen الحصري تتجاوز أي نافذة عائمة عادية، والشرح في Settings يوصي بـborderless. نجح البناء بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، ورُسمت لقطة `sensor-overlay` بالخلايا الست وباختيار جزئي يُخفي GPU وNetwork، ثم استُعيد `settings.json` الأصلي حرفياً. التعديلات غير ملتزمة ولم تُنشر ولم يُغلق/يُعد تشغيل Adawat؛ التحقق الحي في T-37.

### أُضيف

- **`OverlayWidgets.cs` (جديد):** سجل موحّد للأدوات القابلة للعرض العائم (`cpu/ram/gpu/fps/network/music`) يحمل التسمية ودالّتي القراءة/الكتابة في `Settings`؛ تبني `SensorOverlayView` خلاياها من السجل وتُبنى قائمة مفاتيح Settings منه، فإضافة أداة جديدة إلى السجل (مع حالة عرضها) تُظهرها تلقائياً في الإعدادات والنافذة افتراضياً.
- **خليتا Network وMusic في `SensorOverlay.cs`:** `NetworkCell` تعرض سرعتي التنزيل/الرفع المضغوطتين حسب وحدة القراءة والقاعدة المختارتين مع سهمين وتلميح تفصيلي، والنقر يفتح `NetworkWindow`. `MusicCell` تعرض أزرار السابق/التشغيل-الإيقاف/التالي واسم المقطع الحالي مع اقتطاع أنيق وتلميح بالحالة والقائمة، والنقر على الخلية يفتح `MusicWindow`؛ أحداث الأزرار تمنع بدء السحب.
- **إعدادات:** `SensorOverlayNetwork` و`SensorOverlayMusic` (افتراضياً `true`) في `Settings.cs`، وملفات الإعدادات الأقدم تحصل عليهما تلقائياً؛ و`Restore Defaults` يمرّ على كل عناصر `OverlayWidgets.All` بدل الحقول الثابتة.
- **حارس البقاء فوق الألعاب:** مؤقّت 500ms في `SensorOverlayWindow` يستدعي `ForceTopmost` الذي يعيد `SetWindowPos(HWND_TOPMOST, SWP_NOMOVE|SWP_NOSIZE|SWP_NOACTIVATE)` وأسلوب `WS_EX_TOPMOST|NOACTIVATE|TOOLWINDOW` دون تركيز، ويتوقف عن رفع اللوحة فوق قائمة النقر الأيمن المفتوحة؛ وأُضيف خطّاف `HwndSource` ليعيد التثبيت والتقييد عند `WM_DISPLAYCHANGE`/`WM_DPICHANGED`، مع ثابت `Native.HWND_TOPMOST`.

### أُصلح

- **تأخر زر Enable:** `SensorHelper.Enable/Disable` صارا غير حاجزين لواجهة المستخدم: عمليات `schtasks` وانتظار الاتصال وطلب UAC تجري في `Task.Run`، مع خصائص `Starting/Stopping/LastError` وعرض حالة فورية وزر معطّل «Starting…/Stopping…». `SensorBridge` يستقصي الأنبوب بفواصل 200ms مع عدّاد جيل يمنع تسرّب حلقات قديمة عند إعادة التشغيل. `SensorHelperRuntime` يفتح أنبوب الـpipe فوراً ثم يهيّئ المهمة/PawnIO/LibreHardwareMonitor في خيط خلفي (حالة `starting sensors` حتى الجهوزية) لتظهر القراءات بأسرع ما يمكن.
- **مهمة `Adawat Sensors`:** تُنشأ الآن عبر XML (UTF-16) يضبط `DisallowStartIfOnBatteries=false` و`StopIfGoingOnBatteries=false` و`ExecutionTimeLimit=PT0S` و`RunLevel=HighestAvailable`، فلا تمنع حالة البطارية تشغيل المساعد الصامت عند الضغط أو تسجيل الدخول.

### ما جُرّب

- **البناء:** `dotnet build src\Adawat.App\Adawat.App.csproj -c Release` نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط).
- **لقطة `sensor-overlay` بالإعدادات الأصلية (بلا مفاتيح نافذة):** ظهرت الخلايا الست CPU/RAM/GPU/FPS/NET/MUSIC مع أزرار الموسيقى، ما يثبت أن الشبكة والموسيقى تُفعّلان افتراضياً وتُضافان للوحة تلقائياً.
- **لقطة اختيار جزئي:** بإيقاف GPU وNetwork مؤقتاً في `settings.json` ثم رسم اللقطة ظهر CPU/RAM/FPS/MUSIC فقط بفواصل صحيحة وبلا فراغ، ثم أُعيد الملف الأصلي حرفياً (`settings_restored=True`).
- **تحقق ساكن:** مراجعة مسارات التفعيل/التعطيل غير الحاجزة، وحارس `ForceTopmost`، وخطّاف الرسائل، وسجل الأدوات. **بانتظار المستخدم (T-37):** سرعة الزر الحقيقية مع UAC/المهمة، عمل أزرار الموسيقى وفتح نافذتي الشبكة/الموسيقى من النافذة العائمة، وظهورها فوق GTA 5 (بوضع Borderless/Windowed Fullscreen).

---

## [ميزة] — نافذة الحساسات العائمة وإصلاح إخفاء وحدات Unified Dock (2026-12-15) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-15. أُضيفت نافذة حساسات عائمة شفافة دائمة البقاء فوق النوافذ (`SensorOverlay.cs`) تُفعَّل من Settings ← Taskbar ← Sensor overlay، وتُعرض فيها الحساسات المختارة (CPU وRAM وGPU وFPS كلها محدّدة افتراضياً) داخل لوحة HUD داكنة شبه شفافة بحافة مستديرة وشريط لوني رفيع. النافذة بلا إطار، بلا مهمة في شريط المهام، لا تسرق التركيز عند الفتح، وتُسحب بالماوس وتُحفظ إحداثياتها، وتُعاد إلى أعلى يمين الشاشة إن لم يكن موضعها صالحاً. تُظهر حرارة CPU/GPU حين يعمل المساعد وإلا نسبة الحمل، وتعرض FPS أو `—`، وتتبع وضع قراءة الذاكرة، وتُحدَّث كل نصف ثانية. كما أُصلح خطأ إخفاء وحدات الشبكة/الموسيقى في تخطيط Unified Dock حيث كانت تبقى ظاهرة وتقتطع من كبسولة الحساسات. نجح `dotnet build -c Release` بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، ورُسمت لقطة `sensor-overlay` بالثيمين وباختيار جزئي، وأُثبت إصلاح الإخفاء بلقطة تُظهر النقطة والكبسولة الموحّدة فقط، ثم استُعيد `settings.json` الأصلي حرفياً. التعديلات غير ملتزمة ولم تُنشر ولم يُعد تشغيل Adawat؛ الاختبار الحي للنافذة والألعاب في T-37.

### أُضيف

- **`SensorOverlay.cs` (جديد):** ثلاث وحدات داخل ملف واحد: `SensorOverlay` (المدير: `Refresh`/`Stop`/`Preview` والتحكم بدورة حياة النافذة)، و`SensorOverlayView` (لوحة HUD: شريط Accent ثم خلايا CPU/RAM/GPU/FPS بفواصل عمودية ولمسات حرارية وتلميحات تفصيلية)، و`SensorOverlayWindow` (نافذة WPF شفافة بلا إطار، `Topmost`، بأسلوب `WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TOPMOST`، حجم تلقائي للمحتوى، سحب من أي مكان مع مراعاة DPI، تثبيت داخل الشاشة الافتراضية، قائمة سياق، وتحديث حيّ للثيم بعد `Theme.Publish`). تحديث القيم كل 500ms.
- **إعدادات النافذة في `Settings.cs`:** `SensorOverlayEnabled` (افتراضياً `false`)، و`SensorOverlayCpu/Ram/Gpu/Fps` (كلها `true` افتراضياً)، و`SensorOverlayLeft/Top` (موضع محفوظ بوحدة dip، `null` يعني الزاوية العلوية اليمنى). فحص `Migrate` يتجاهل أي إحداثي غير منتهٍ ويعيده `null`، وملفات الإعدادات القديمة الخالية من المفاتيح تحصل على القيم الافتراضية تلقائياً.
- **قسم Sensor overlay في Settings ← Taskbar:** مفتاح «Show always-on-top sensor overlay» ثم أربعة مفاتيح فرعية (CPU / Memory / GPU / FPS) بمسافة بادئة، وشرح يوضّح السحب، وقائمة النقر الأيمن (إعدادات النافذة، إعادة الموضع، إخفاؤها)، وأن الحساسات الأربعة تبدأ مختارة وأن الحرارة وFPS يحتاجان مساعد الحساسات وأن الذاكرة تتبع اختيار قراءتها. تغيير قراءة الذاكرة أو أي مفتاح للحساسات يستدعي `SensorOverlay.Refresh()` فوراً.
- **قائمة سياق النافذة:** «Sensor overlay settings…» يفتح Settings على صفحة Taskbar (أُضيف `SettingsWindow.Present(int page)`)، و«Reset position» يعيد النافذة إلى الزاوية العلوية اليمنى ويمسح الإحداثيات المحفوظة، و«Hide sensor overlay» يطفئ الخيار ويغلق النافذة ويحدّث طلب FPS. إغلاق النافذة من المستخدم (مثل Alt+F4) يطفئ `SensorOverlayEnabled` أيضاً، بينما الإغلاق المدار من التطبيق (تعطيل الخيار أو إلغاء كل الحساسات) لا يغيّر الإعداد.
- **`SensorBridge.SyncFps`:** يرسل `fps:on` متى احتاجته واجهة شريط المهام أو النافذة العائمة، و`fps:off` فقط عند تعطيل المصدرين، ويُستدعى عند تغيير مفاتيح FPS في الإعدادات وعند إخفاء/تعطيل النافذة.
- **دورة الحياة:** `Program.cs` يستدعي `SensorOverlay.Refresh()` بعد تركيب شريط المهام عند الإقلاع، و`SensorOverlay.Stop()` عند الخروج. `Snapshots.cs` يدعم `--snapshot-window sensor-overlay` عبر `SensorOverlay.Preview()` الذي يبدأ `SystemMonitor` لعرض قيم حقيقية.

### تغيّر

- **Restore Defaults:** يشمل الآن حقول النافذة العائمة الستة (الإظهار والحساسات والموضع) ويعيد النافذة إلى حالتها المطفأة مع الحساسات الأربعة محدّدة، ويزامن طلب FPS ويعيد بناء النافذة/الشريط.
- **شرح Settings:** تحديث وصف النافذة ليقول إنها تبقى فوق النوافذ وألعاب ملء الشاشة بإطار بلا حدود (borderless) ولا تسرق التركيز، مع تنبيه أن الحرارة وFPS يعتمدان على مساعد الحساسات.

### أُصلح

- **إخفاء وحدات الشبكة/الموسيقى في Unified Dock:** كان فرع `TaskbarMonitorView.ApplyVisibility` لتخطيط Unified Dock يضبط ظهور مقاطع الحساسات وكبسولة `⋯` فقط، ولا يخفي `_networkPill` و`_musicPill` عند إيقاف مفاتيحهما أو طيّهما؛ فتبقى الوحدات ظاهرة بينما لا يحسبها `TotalFor`، فتضيق المساحة وتظهر كبسولة الحساسات مقصوصة. صار الفرع يمرّ على كل وحدة غير تابعة للكبسولة الموحّدة ويضبط ظهورها حسب `Enabled && !Folded` مثل بقية التخطيطات.

### ما جُرّب

- **البناء:** `dotnet build src\Adawat.App\Adawat.App.csproj -c Release` نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط، وأُزيل تحذير nullable الذي ظهر مؤقتاً في `SensorOverlay.cs`).
- **لقطة النافذة (Graphite Pro Light، الإعدادات الأصلية الخالية من مفاتيح النافذة):** `--snapshot-window sensor-overlay` أظهرت اللوحة بأربعة أقسام CPU/RAM/GPU/FPS كاملة والذاكرة بوضع FreeGb، ما يثبت أن الحساسات الأربعة مفعّلة افتراضياً عند غياب المفاتيح.
- **لقطة النافذة (Paper & Ink Dark، اختيار جزئي وPercent):** أظهرت CPU وRAM وFPS فقط مع إخفاء GPU تماماً، وألوان الثيم الداكن صحيحة، ثم استُعيد `settings.json` الأصلي (`restored=True`).
- **إصلاح الإخفاء:** بإيقاف `TaskbarNetwork` و`TaskbarMusic` مؤقتاً في `settings.json` ثم `--snapshot-window taskbar-dock` ظهرت النقطة وكبسولة Unified Dock فقط بلا أثر للشبكة أو الموسيقى وبلا قصّ، ثم أُعيد الملف الأصلي مطابقاً.
- **لقطة صفحة الإعدادات:** `--snapshot-window settings-taskbar` رُسمت بنجاح بعد إضافة القسم (القسم الجديد أسفل الطيّة الأولى في التمرير).
- **بانتظار المستخدم (T-37):** تفعيل النافذة من Settings، السحب وحفظ الموضع، النقر الأيمن وقائمة السياق، الإخفاء/الإظهار، تبديل الثيمات والـ DPI، ظهورها فوق لعبة بوضع نافذة بلا حدود، ووصول FPS من المساعد المرتفع.

---

## [ميزة] — ثلاثة تخطيطات لشريط المهام: Unified Dock وGlyph Pills وSmart Focus Slot (2026-12-15) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-15. صار لشريط المهام ثلاثة تخطيطات يختار المستخدم بينها من Settings ← Taskbar ← Layout، والتخطيط الافتراضي الموصى به هو **Unified Dock** (كان يسمّى في التصميم Unified Telemetry Dock): نقطة، وشبكة مضغوطة بسطرين، وموسيقى مضغوطة بثلاثة أزرار وخط تقدّم، وكبسولة واحدة بأربعة مقاطع متساوية CPU/RAM/GPU/FPS تفصل بينها خطوط شعرية، ولكل مقطع تلميحه المستقل. **Glyph Pills** يستبدل أسماء الحساسات بأيقونات متجهية مرسومة محلياً (12px بلون Accent) ويعرض القيمة فقط، مع اختصار قيمة الذاكرة بالغيغابايت (`15.9G`) وكبسولة موسيقى منفردة بزر التشغيل وخط التقدّم يظهر عليها السابق/التالي عند التحويم. **Smart Focus Slot** كبسولة واحدة تعرض اسماً وقيمة ونقاط ترقيم (النقطة النشطة ممطولة بلون Accent)، وتتبدّل تلقائياً كل 4 ثوانٍ بين الحساسات المفعّلة إلا إذا ثُبِّتت أو وُجد حساس يستحق التنبيه (حرارة CPU/GPU ≥80° أو حملهما ≥90% أو RAM ≥90% أو FPS <30)، والنقر يدوّر ويثبّت، والنقر الأيمن يعيد التدوير التلقائي، والتحويم أو النقر يفتح لوحة عائمة 2×2 لكل الحساسات (216 عرضاً) فوق الشريط دون حجز عرض إضافي. أُضيف منتقي التخطيط الثلاثي أعلى صفحة Taskbar ووصفه، وأُدرج `TaskbarLayout` في Restore Defaults. نجح `dotnet build -c Release` (0 أخطاء، وبقيت `NU1900` و`Hud.Style` فقط)، ورُسمت لقطات لكل تخطيط ولوحة التركيز بالثيمين والوضعين وبأحجام خط 8/12/13 وبوضعي Percent/FreeGb، وظهر الطي التلقائي عند 13pt باحتساب عرض `⋯` داخل قرار الاتساع. التعديلات غير ملتزمة ولم تُنشر ولم يُعد تشغيل Adawat؛ تفاعلات Smart Focus الحية واختبار المستخدم في T-36.

### أُضيف

- **`TaskbarLayout`:** `UnifiedDock` (0، الافتراضي)، `GlyphPills`، `SmartFocus` في `Settings.cs` مع خاصية `TaskbarLayout`، وفحص `Enum.IsDefined` في `Migrate` يعيد أي قيمة غير معروفة إلى UnifiedDock. وجود القيمة 0 افتراضياً يجعل ملفات الإعدادات القديمة الخالية من المفتاح تُحمَّل على Unified Dock.
- **`TaskbarMonitorView.cs` (جديد):** أُخرج عرض الشريط كاملاً من `TaskbarMonitor.cs` إلى ملف مستقل: بناء التخطيط وإعادة بنائه عند تغييره، قياس النصوص وعروض الكبسولات، دوال الطي والقياس، تحديث الشبكة/الحساسات/الموسيقى، أيقونات SVG-شكل متجهية للحساسات، كبسولة Smart Focus ونقاط الترقيم واللوحة العائمة، إيماءات النقطة والسحب والإفلات والقائمة.
- **Unified Dock:** أربعة مقاطع داخل كبسولة واحدة (عرض المقطع يُقاس من نصوص `100%`/`100°`/`999` أو قيمة الغيغابايت الكاملة حسب الوضع) مع خط فاصل عمودي بين المقاطع وتلميح مستقل لكل مقطع يعرض النسبة مع الحرارة أو الذاكرة (المستخدم/المتبقي/الكل/النسبة). الشبكة بسطرين مضغوطين (`CompactRate`)، والموسيقى بثلاثة أزرار نقل وخط تقدّم. الطي يزيل المقاطع من الآخر (FPS ثم GPU ثم RAM ثم CPU) إلى كبسولة `⋯`.
- **Glyph Pills:** أربع كبسولات أيقونة + قيمة بأيقونات متجهية (CPU/ذاكرة/GPU/FPS)، قيمة الذاكرة في وضعي GB مختصرة بحرف `G` دون مسافة لتناسب العرض الضيق، وكبسولة موسيقى 54 عرضاً تعرض زر التشغيل/الإيقاف وخط التقدّم فقط، ويظهر السابق/التالي عند التحويم. التلميح يحمل الاسم الكامل والقيمة الكاملة.
- **Smart Focus Slot:** كبسولة بعرض 64 على الأقل (تتسع تلقائياً لقيمة `X.X GB`) تعرض الاسم والقيمة و4 نقاط ترقيم (النشطة 8px بلون Accent). تدوير تلقائي كل 4 ثوانٍ عبر مؤقّت الشريط، تثبيت بالنقر، عودة للتدوير بالنقر الأيمن، واختيار الحساس الأكثر خطورة عند تجاوز العتبات. لوحة `Popup` عائمة 2×2 (216 عرضاً) تفتح عند التحويم/النقر وتغلق بعد مهلة 180ms عند مغادرتها، وتُبرز القيم الساخنة بلون Accent دون أن تستهلك عرض الشريط.
- **منتقيات Settings:** قسم Layout أعلى صفحة Taskbar فيه `Segmented` بثلاثة خيارات (Unified Dock / Glyph Pills / Smart Focus Slot) وشرح أسفله، وتحديث شرح قراءة الذاكرة ليذكر اختصار Glyph Pills. تغيير التخطيط يحفظ ويستدعي `TaskbarMonitor.RefreshDeferred`، و`Restore Defaults` يعيد `TaskbarLayout` إلى UnifiedDock.
- **لقطات جديدة:** `taskbar-dock` و`taskbar-glyph` و`taskbar-focus` و`taskbar-focus-panel` في `Snapshots.cs`، و`TaskbarMonitor.Preview(layout?)` يقبل تخطيطاً بديلاً، و`PreviewFocusPanel` يلتقط اللوحة العائمة معزولة للفحص، مع بدء `SystemMonitor` في اللقطات لقياس قيمة الذاكرة الحقيقية.

### تغيّر

- **استبدال تخطيط الكبسولات المستقلة:** لم يعد الشريط يعرض CPU/RAM/GPU/FPS ككبسولات منفصلة؛ التخطيطات الثلاثة أعلاه تحلّ محلها، وتبقى النقطة ومفاتيح إظهار كل وحدة وقائمة `⋯` وإيماءات النقر/السحب/الإفلات وتلميحات الوحدات كما هي في كل تخطيط.
- **`TaskbarMonitor.cs`:** بقي حاوية ثابتة للمكان والحجز وإعادة بناء الثيم ونافذة `HwndSource`؛ أُضيف `Preview(TaskbarLayout?)` و`PreviewFocusPanel`، ولم يتغيّر منطق `Measure`/`TraySideEdge`/`ReserveTaskSpace`/`RestoreTaskSpace`.
- **`NetworkFormat.cs`:** أُضيف `CompactRate` (B/K/M/G بأرقام مختصرة) و`CompactNumber` لسطرَي الشبكة المضغوطين في التخطيطات الثلاثة.

### أُصلح

- **احتساب عرض `⋯` في الطي:** صار `MoreWidth` (38 = كبسولة 34 + هامشان 2/2) يُحسب داخل `TotalFor` أثناء قرار `Fit` بدل إضافته بعد الطي، فلا يتجاوز الشريط السقف (`maxDip`) عند طيّ وحدة، ولا تظهر كبسولة `⋯` خارج الحساب. في اختبار 13pt وضع FreeGb مع كل الوحدات، طُويت GPU وFPS وظهرت النتيجة 338 dip (CPU + RAM + `⋯`) بدل تجاوز 380.
- **عرض كبسولة الشبكة:** ثابت الهوامش `NetworkCompactChrome` صار 27 (حدود + حشوة + هامش داخلي + سهم + فراغ) مطابقاً للقياس الفعلي.

### ما جُرّب

- **البناء:** `dotnet build -c Release` في 2026-12-15 نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط).
- **اللقطات:** Graphite Pro وPaper & Ink بوضعي Light/Dark لـUnified Dock وGlyph Pills وSmart Focus Slot ولوحة Focus؛ العروض: Unified Dock 380 dip (FreeGb، خط 12، كل الوحدات)، Glyph Pills 369 dip (و380 عند خط 13، و368 في Percent)، Smart Focus 266 dip. ظهرت الأيقونات المتجهية وخطوط الفصل وتلميحات/تخطيطات النقاط واللوحة 2×2 بلا قصّ.
- **ثبات التخطيط:** أُدخل `TaskbarLayout` مؤقتاً في `settings.json` بقيم GlyphPills وSmartFocus وUnifiedDock ثم استُعيد الملف الأصلي (تحقق التطابق true)؛ رسم `taskbar` العروض المتوقعة 369/266/380 على التوالي، ما يؤكد قراءة القيمة من الإعدادات وافتراضية UnifiedDock عند غيابها.
- **بانتظار المستخدم (T-36):** تبديل التخطيطات من Settings على شريط المهام الحي، تحويم/نقر Smart Focus وفتح اللوحة العائمة وتثبيت الحساس والتدوير التلقائي، واختبار الثيم/DPI والسحب والإفلات في كل تخطيط. لم يُشغَّل الشريط الحي في هذه الجلسة حفاظاً على نسخة Adawat المفتوحة عند المستخدم.

---

## [ميزة] — خيارات قراءة الذاكرة، وحرارة CPU/GPU وFPS عبر مساعد مرتفع الصلاحية (2026-12-14، محدَّث 2026-12-15) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-14. صار للذاكرة في الشريط ثلاثة أوضاع (نسبة مئوية، مستخدمة بالغيغابايت، متبقية بالغيغابايت)، وصارت حرارة CPU/GPU وFPS تأتي من مكوّنات مضمّنة في التطبيق نفسه بلا HWiNFO ولا أي تطبيق خارجي: مكتبة `LibreHardwareMonitorLib` 0.9.6 مع درايفر PawnIO الموقّع، و`PresentMon` 2.6.1 لقياس إطارات النافذة الأمامية. تعمل هذه المكوّنات داخل مساعد صغير مرتفع الصلاحية (`Adawat.exe --sensor-helper`) يتواصل مع Adawat غير المرتفع عبر أنبوب مسمّى، بينما يبقى التطبيق الرئيسي كامل الصلاحيات العادية (السحب والإفلات، Bluetooth، C-03، دورة الحياة، الحافظة، المفكرة، PDF، E-01). زر Enable في Settings يطلب صلاحية المدير مرة واحدة، ويثبّت PawnIO إن كان غائباً، وينشئ مهمة الدخول `Adawat Sensors` بمستوى HIGHEST، فيبدأ المساعد بعدها صامتاً مع كل تسجيل دخول. تحقّق فعلي غير مرتفع: الأنبوب يتلقّى 5 رسائل متتالية، حرارة GPU 39–41°، FPS لنافذة أمامية متحركة 40–65، والإيقاف النظيف خلال نصف ثانية. لم يُختبر بعد مسار طلب المدير ولا قراءة حرارة CPU من داخل المساعد المرتفع (سبق أن أكّدها مسبار LHM مرتفع: 41–42°). نجح `dotnet build -c Release` (0 أخطاء، وبقيت `NU1900` و`Hud.Style` فقط). وفي 2026-12-15 أُصلحت ثلاث ملاحظات بعد أول تشغيل حقيقي: صار قياس FPS يطابق اسم التطبيق الأمامي وعملياته الفرعية بدل PID الواحد، ونُقلت كل خيارات شريط المهام إلى صفحة Settings ← Taskbar جديدة وغادرت صفحة Network، وصار موضع الشريط وحجز مساحته يُشتقّان من حافة الـ tray الظاهرة وقت التشغيل فيبقى الشريط بجوار الصينية عند إخفاء NetBalancer أو ظهوره. أُعيد اختبار FPS فعلياً (60–61 لنافذة Edge أمامية) وتحقّق الحجز حياً في الحالتين (شريط 262–393 عند الإخفاء و343–474 عند الظهور، والأزرار 399–1047 و481–1047 بلا تراكب)، ورُسمت لقطتا الصفحتين.

### أُضيف

- **خيارات الذاكرة:** `TaskbarRamMode { Percent, UsedGb, FreeGb }` في `Settings.cs`، صفّ اختيار ثلاثي في Settings ← Taskbar (النسبة هي الافتراضية)، و`TaskbarMonitor.cs` يعرض النسبة أو «X.X GB» بمنزلة عشرية واحدة. كبسولة الذاكرة تتسع إلى 68 dip في وضعي الغيغابايت وتبقى 54 في النسبة، والتلميح يعرض المستخدم والمتبقي والكل والنسبة مهما كان الوضع.
- **قسم «Temperature and FPS (administrator)» في Settings ← Taskbar:** سطر حالة حيّ كل ثانية (CPU/GPU/FPS ورسالة الخطأ وسبب التوقف)، وزر Enable يطلب المدير مرة واحدة أو يستدعي المهمة المجدولة إن وُجدت، وزر Disable يوقف المساعد ويحذف المهمة. مفتاح FPS في الشريط يرسل `fps:on`/`fps:off` إلى المساعد فوراً.
- **جسر الأنبوب:** `SensorBridge.cs` يعمل في الخلفية بلا تعطيل الواجهة، يتصل بالأنبوب `Adawat.Sensors.v1`، يعيد المحاولة كل 1.2 ثانية، يقرأ أسطر JSON ويغذّي `SystemMonitor.TemperatureProvider`/`FpsProvider`، ويعتبر القراءة صالحة فقط إن وصل سطر حديث (أقل من 3.5 ثوانٍ).
- **المساعد المرتفع:** `SensorHelperRuntime.cs` يفتح `LibreHardwareMonitor` (CPU وGPU)، يختار حرارة CPU من `CPU Package` ثم `Core Max` ثم `Core Average` ثم أعلى قيمة صالحة، وحرارة GPU من `GPU Core` ثم `GPU Temperature` ثم أعلى قيمة (مع تفضيل المحوّل المنفصل على Intel)، ويشغّل `PresentMon.exe` بالجلسة `AdawatFps` والمعاملات `--stop_existing_session --output_stdout --no_console_stats`، ويقرأ CSV من المخرجات (أعمدة `Application` و`ProcessID` و`TimeInMs`)، ويطابق النافذة الأمامية عبر اسم تطبيقها (مع عملياتها الفرعية لنوافذ UWP، ثم PID الدقيق كاحتياط) ويجمع إطارات كل عمليات PresentMon المطابقة في آخر ثانية، ويعيد `null` إن لم تكن هناك إطارات. وأُضيف سجل تشخيصي محدود التكرار يعرض أعمدة الترويسة عند بدء PresentMon.
- **مثبّت PawnIO التلقائي:** إن غاب المفتاح `HKLM\SYSTEM\CurrentControlSet\Services\PawnIO` يشغّل المساعد `PawnIO_setup.exe -install -silent` ثم يتحقق من الخدمة، ولا يعيد التثبيت إن كانت موجودة.
- **التحكم:** `SensorHelper.cs` ينشئ مهمة `Adawat Sensors` (`ONLOGON`، `RL HIGHEST`، تأخير 15 ثانية) ويعيد إدخال نفس البناء في وضع `--sensor-helper`، ويتعامل مع `dotnet.exe` + مسار DLL في نسخ التطوير.
- **منتجات مضمّنة:** `windows/lib/LibreHardwareMonitor/` (DLLs وترخيص MPL) و`windows/tools/` (`PresentMon.exe` وترخيص MIT، `PawnIO_setup.exe` وترخيص GPL-2)، وتُنسخ إلى مجلد الإخراج عبر `Adawat.App.csproj`.
- **مدخل البرنامج:** `Program.cs` يعترض `--sensor-helper` قبل قفل النسخة الواحدة وقبل أي واجهة، يبدأ الجسر عند الإقلاع إن كان الخيار مفعّلاً، ويوقف الجسر عند الخروج.

### تغيّر

- **كبسولتا CPU وGPU:** تعرضان الحرارة (مثل `41°`) حين يعمل المساعد، وتعودان إلى نسبة الحمل حين لا يعمل، والتلميح يذكر النسبة مع الحرارة أو يرشد إلى تفعيل الخيار.
- **كبسولة FPS:** تعرض عدد الإطارات المقيسة للنافذة الأمامية أو `—` إن لم تكن هناك إطارات (نافذة ساكنة لا تقدّم إطارات)، والتلميح يوضح المصدر.
- **نصوص المفاتيح:** صارا «CPU» و«GPU» بدل «CPU load» و«GPU load» لأن الكبسولتين قد تعرضان حرارة.
- **إعادة تنظيم Settings (2026-12-15):** صفحة `Taskbar` جديدة (الترتيب 3 بأيقونة `\uE7F4`) تضم مفاتيح الوحدات و`RAM readout` وقسم «Temperature and FPS (administrator)»، وبقيت صفحة `Network` لمحوّل الشبكة وسجل الاستخدام فقط. `Restore Defaults` يشمل `TaskbarRamMode` أيضاً. أُضيفت لقطة `settings-taskbar` وأُزيح `settings-network` إلى الصفحة 4.
- **تثبيت الشريط على جهة الصينية (2026-12-15):** `TaskbarMonitor.Measure` لم يعد يعتمد على العرض المحفوظ للأزرار ولا يختار `MSTaskSwWClass` كجارة؛ صار `TraySideEdge` يقيس أول جارة على جهة الـ tray مع تجاهل قائمة الأزرار، واتجاه RTL/LTR يُراعى في الطرفين. `ReserveTaskSpace`/`RestoreTaskSpace` تحسبان العرض الكامل من تلك الحافة عند كل تحديث، فلا يبقى عرض قديم بعد إخفاء NetBalancer Deskband أو استعادته.

### أُصلح (2026-12-15)

- **سبب فراغ FPS:** PresentMon يسجّل الإطارات تحت عملية التصيير أو GPU process (مثل `msedge.exe` PID 30892) بينما النافذة الأمامية PID آخر (30448)، فمطابقة `ProcessID` الدقيقة أعطت صفر إطارات. صار المطابقة باسم `Application` (من دون `.exe`) مع إضافة أبناء النافذة الأمامية (UWP)، ثم PID الدقيق احتياطاً، وتُجمع إطارات كل العمليات المطابقة. اختبار فعلي بنافذة Edge أمامية أعاد `fps` = 60–61 و`fpsSource=true` مع بقاء `status="helper is not elevated"` وGPU 36–37°.

### ما جُرّب (تكملة 2026-12-15)

- **FPS بمطابقة الاسم:** مساعد غير مرتفع + Edge أمامية + `fps:on` عبر الأنبوب: 8 قراءات متتالية بفارق ثانية، `fps` فيها 60–61، وترويسة السجل أظهرت `appColumn=0` ثم أُوقف المساعد بـ`shutdown` وخرج بالرمز 0 ونُظّفت جلسات ETW وملفات الاختبار.
- **موضع الشريط حياً:** مع NetBalancer ظاهراً: النقطة 343–474 والأزرار 481–1047؛ بعد إخفاء Deskband: النقطة 262–393 والأزرار 399–1047؛ بعد استعادته: عادت 343–474 و481–1047؛ وبعد خروج الاختبار عادت الأزرار 346–1047. لا تراكب ولا فراغ زائد على جهة الصينية.
- **اللقطات:** `--snapshot-window taskbar` و`settings-taskbar` و`settings-network` بُنيت ونجحت (150KB و102KB للصفحتين، 6KB للشريط)، و`dotnet build -c Release` بلا أخطاء.

### ملاحظات هندسية

- **الأنبوب يجب أن يكون غير متزامن:** تجربة `PipePatternTest` أثبتت أن مقبض أنبوب متزامن (`PipeOptions.None`) يبقي الكتابة معلّقة ما دامت قراءة معلّقة على الطرف الآخر، فتوقفت الرسائل بعد أول سطر. الحل إنشاء الخادم بمقبض متداخل (`FILE_FLAG_OVERLAPPED` عبر `CreateNamedPipeW`)، فبقيت القراءة والكتابة المتزامنتان تعملان معاً بلا تعليق، وصار الأنبوب يسلّم سطراً كل ثانية.
- **صلاحيات الأنبوب:** أُنشئ الخادم بواصف أمني صريح يمنح SYSTEM وAdministrators ومستخدم الجهاز، مع تسمية إلزامية متوسطة `S:(ML;;NW;;;ME)`، لأن Windows يمنع الكتابة من عملية عادية إلى أنبوب يملكه مساعد مرتفع الصلاحية مهما كان DACL.
- **ملكية مفتاح FPS:** كان `StartPresentMon` يستدعي `StopPresentMon` الذي يصفّر `_fpsOn` بعد ضبطه، فبقي FPS فارغاً دائماً؛ صار `StopPresentMon` يوقف العملية فقط، والمفتاح يملكه `SetFps` والمؤقّت.
- **بلا HWiNFO:** لا قراءة من ذاكرة HWiNFO المشتركة ولا تشغيل لأي أداة خارجية؛ كل شيء من نسخ مضمّنة مع التطبيق.
- **دورة حياة المساعد:** يبقى المساعد حياً بعد إغلاق Adawat ليعيد الاتصال عند التشغيل التالي، ويوقف PresentMon بعد دقيقة بلا واجهة إن كان مفعّلاً. زر Disable يرسل `shutdown` فيحذف المساعد المهمة بنفسه (لأنه المرتفع) ثم يخرج.

### ما جُرّب

- **الذاكرة:** لقطات `--snapshot-window taskbar` للأوضاع الثلاثة؛ «Used»/«Free» بمنزلة عشرية واحدة وكبسولة أوسع (68 dip)، و«Percent» بالنسبة.
- **المساعد (غير مرتفع):** 5 رسائل JSON متتالية في 5.8 ثوانٍ، حرارة GPU 39–41°، حالة «helper is not elevated»، FPS فارغ ثم 40–65 لنافذة WPF متحركة في المقدمة، وإيقاف كامل بعد 0.5 ثانية من `shutdown` مع إيقاف جلسة PresentMon. ثم في 2026-12-15 أعاد الاختبار نفسه FPS 60–61 لنافذة Edge أمامية بعد مطابقة اسم التطبيق.
- **البناء واللقطات:** `dotnet build -c Release` بلا أخطاء، ولقطة قسم الحرارة وFPS في Settings تعرض الحالة والأزرار والشروح بلا قصّ.
- **بانتظار المستخدم:** تفعيل الخيار من Settings (موافقة UAC واحدة)، تحقق مهمة `Adawat Sensors` في Task Scheduler، قراءة حرارة CPU من داخل المساعد المرتفع، ثم تعطيل الخيار والتأكد من حذف المهمة.

---

## [إصلاح] — شريط المهام يتلوّن فوراً مع تبديل الثيم (2026-12-14) 🟢 مُتحقَّق

> **الحالة:** 2026-12-14. شريط الوحدات يعيش في `HwndSource` مجرّدة (طفل `Shell_TrayWnd`) لا في نافذة WPF، فلا يصله إشعار تغيّر موارد التطبيق. لذلك بقيت كبسولاته وأيقوناته ونقطته بألوان الثيم القديم بعد التبديل إلى داكن/مضيء أو بين Paper & Ink وGraphite Pro، حتى يعيد Explorer بناء الشريط. صار الشريط يعيد بناء نفسه بعد نشر لوحة الثيم الجديدة فيتلوّن فوراً. جُرّب على شريط المهام الفعلي بتركيب الشريط ثم `Theme.Apply(GraphitePro, Dark)` أثناء عمله، وتحوّلت كل عناصره إلى اللوحة الداكنة بلا إعادة تشغيل Explorer. نجح `dotnet build -c Release` (0 أخطاء، وبقيت `NU1900` و`Hud.Style` فقط).

- **إعادة بناء الشريط عند تبديل الثيم:** `TaskbarMonitor.cs` يشترك في `Theme.Changed` ويؤجّل العملية إلى ما بعد `Theme.Publish` (لأن الحدث يسبق نشر اللقطات)، ثم يستبدل `RootVisual` بنسخة جديدة من `TaskbarMonitorView` ويعيد `Refresh`. فتتلوّن الكبسولات والأيقونات والنقطة فوراً، وتبقى إعادة حجز مساحة أزرار المهام كما هي.

---

## [غير مُصدَر] — شريط وحدات داخل شريط المهام ومشغّل موسيقى (2026-12-13) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-13. توسّع مراقب الشبكة إلى شريط وحدات دائم داخل شريط المهام: بطاقة الشبكة، ومشغّل موسيقى بثلاثة أزرار نقل سريع (السابق/تشغيل-إيقاف/التالي)، وحمل CPU، والذاكرة RAM، وحمل GPU، وFPS، ونقطة الثيم. لكل وحدة مفتاح إظهار مستقل من الإعدادات ومن قائمة النقطة، وإخفاء الوحدات كلها يُبقي النقطة وحدها. أُزيلت أيقونة صينية النظام نهائياً وأُخرج `H.NotifyIcon` من المشروع، فصارت النقطة هي المدخل الوحيد (مع نسخة عائمة احتياطية إن غاب Explorer). نافذة الموسيقى صارت أصغر، وتدعم إعادة تسمية القوائم، وصورة الغلاف المدمجة أو صورة المجلد، وتشغيل الفيديو كصوت فقط. نجح `dotnet build -c Release` وبقيت تحذيرات `NU1900` و`Hud.Style` السابقة فقط، ورُسمت لقطات الشريط والنافذة والقائمة والإعدادات، وقِيست CPU/GPU/RAM فعلياً (نحو 6% و0.2% و64.6%) وتحقّقت قوائم الموسيقى وحفظها وإعادة تسميتها واستخراج الأغلفة ببرنامج اختبار مؤقت. لم تُنشر النسخة ولم تُجرَّب الأصوات أو السحب والإفلات يدوياً بعد.

### أُضيف

- **شريط وحدات:** `TaskbarMonitor.cs` صار حاوية أفقية داخل نفس نافذة `HwndSource` الطفلة لـ`Shell_TrayWnd`، تعرض كبسولات مستقلة (الشبكة، الموسيقى، CPU، RAM، GPU، FPS) بترتيب ثابت وخط وحواف من الثيم. عرض النافذة = مجموع عروض الوحدات المفعّلة + النقطة، ويُعاد الحجز عند كل تغيير.
- **النقطة وحدها:** عند إخفاء كل الوحدات تبقى كبسولة النقطة (9 نقاط بلون `Accent`) وحدها. النقر يفتح القائمة، والزر الأيمن كذلك، والسحب للأعلى 18 نقطة يفتح Quick Wheel، وإفلات الملفات يفتح عجلة الملفات.
- **طي تلقائي:** إن تجاوز الشريط 30% من عرض الشريط (بحد أقصى 380 نقطة) تُطوى الوحدات الأقل أولوية (FPS ثم GPU ثم RAM ثم CPU ثم الموسيقى) في كبسولة `⋯` تفتح قائمة بقيمها ووصلة إلى الإعدادات؛ لا تُطوى الشبكة إلا إذا لم يبقَ لها مكان، ولا تُسحق أزرار المهام.
- **الموسيقى:** `MusicLibrary.cs` في Core يدير قوائم انتظار متعددة في `%APPDATA%\Adawat\music.json`: الاسم، ترتيب المقاطع والقوائم، القائمة والمقطع النشطان، مستوى الصوت، العشوائي والتكرار. يدعم إضافة ملفات أو مجلدات صوتية (MP3/WAV/WMA/M4A/AAC/FLAC/OGG/OPUS) وفيديو (MP4/M4V/MOV/WMV/AVI/MKV/WEBM/MPG/MPEG/3GP)، الإدراج في موضع محدد، الحذف، النقل، إعادة التسمية، والتبديل بين القوائم.
- **التشغيل:** `MusicPlayer.cs` يستخدم `MediaPlayer` المدمج في WPF (بلا WebView2 ولا حزمة صوت جديدة)، ويتابع نهاية المقطع تلقائياً، ويتخطى الملفات غير المدعومة بدل إيقاف القائمة، ويطبّق مستوى الصوت المحفوظ. مقاطع الفيديو تُفتح للتشغيل لكن لا تُرسم أبداً، فتُعامل كصوت فقط.
- **نافذة الموسيقى:** `MusicWindow.cs` نافذة مدمجة (620×524 بدل 880×690): الغلاف والعنوان، شريط تقدّم مع الوقتين، السابق/تشغيل/التالي، العشوائي والتكرار، مستوى الصوت، قائمة القوائم مع إنشاء وحذف وإعادة ترتيب بالسحب وإعادة تسمية، وقائمة المقاطع مع السحب لإعادة الترتيب والإفلات للإضافة، وقائمة سياق لكل صف.
- **الغلاف:** `MusicArt.cs` يقرأ صورة الغلاف من داخل الملف نفسه (إطار APIC في MP3، وPICTURE في FLAC، و`covr` في MP4/M4A) وإن لم يجدها يستخدم صورة المجلد (`cover.jpg`/`folder.png` ونظائرها)، ويعرضها بحواف الثيم المستديرة، ويخزّنها مؤقتاً بحد 64 صورة.
- **أزرار الشريط:** كبسولة الموسيقى تحمل السابق والتشغيل/الإيقاف والتالي مباشرة، وعدّاد `المقطع/الكل`، وخط تقدّم رفيعاً في الأسفل، وتُفتح نافذة اللاعب بالنقر على الكبسولة.
- **الحساسات:** `SystemMetrics.cs` في Core يقرأ حمل CPU من `GetSystemTimes`، والذاكرة من `GlobalMemoryStatusEx`، وحمل GPU من عدّادات PDH نفسها التي يستخدمها Task Manager (`\GPU Engine(*)\Utilization Percentage`)، ويحدّث عيّنة كل ثانية. الوحدات تعرض النسبة مع تلميح تفصيلي، وتعرض `—` لما لا يتوفر مصدره.
- **الإعدادات:** ستة مفاتيح (Network speeds، Music player، CPU load، Memory، GPU load، FPS) في Settings ← Network، ومثلها في قائمة النقطة بتأشير `✓`، ويشملها Restore Defaults. الافتراضي: الشبكة والموسيقى وCPU والذاكرة ظاهرة، وGPU/FPS مخفيان.

### تغيّر

- **حذف أيقونة الصينية:** حُذف `TaskbarIcon` ومسارات `TryRemove`/`ForceCreate` و`ShowTaskbarMonitor` نهائياً، وأُخرجت حزمة `H.NotifyIcon.Wpf` من `Adawat.App.csproj`. `Tray.cs` صار مصنع القائمة المشتركة فقط (`Tray.AppMenu`) بلا أيقونة أو حالة.
- **القائمة:** أُضيفت Music وقسم «Taskbar widgets» بمفاتيح الوحدات، وأُزيلت Hide/Show Taskbar Monitor. النقر على أي كبسولة يفتح نافذتها، والنقطة تحتفظ بالقائمة الكاملة.
- **دورة الحياة:** `Program.cs` يبدأ `SystemMonitor` ويوقفه، ويغلق `MusicPlayer` عند الخروج، ولم يعد ينشئ `Tray`.
- **اللقطات:** `--snapshot-window taskbar` يرسم الشريط بالوحدات المفعّلة، وأُضيفت لقطة `music`، وأُزيل خيار `monitor` من `--snapshot-menu`.
- **ترميز السجل:** أُصلح `CHANGELOG.md` بالكامل؛ كان محفوظاً بترميز UTF-8 مُضاعف (نص عربي قُرئ كـLatin-1 ثم أُعيد ترميزه)، فصار عربياً سليماً.

### أُصلح

- **الصوت بعد حذف القائمة:** حذف القائمة التي تحتوي الملف المفتوح أثناء التشغيل كان يترك `MediaPlayer` مفتوحاً يُكمل الصوت بلا قائمة أو صف يتحكم به، فتبدو النافذة معلّقة. صار الفحص يعتمد على مسار الملف المفتوح لا على القائمة النشطة وحدها (فيكفي تبديل القائمة ثم حذف قائمة التشغيل)، ويُستدعى `MusicPlayer.Stop()` قبل الحذف. وأُجّل الحذف وإعادة بناء الصفوف إلى `DispatcherPriority.Background` حتى تُغلق قائمة السياق أولاً ولا يبقى نافذة منبثقة معلّقة. وتُحصَّن أحداث `MediaOpened`/`MediaEnded`/`MediaFailed` المتأخرة بعد الإغلاق بفحص `_open` فلا تعيد تشغيل ملف مغلق. وحذف المقطع الحالي أثناء التشغيل ينتقل إلى التالي إن وُجد وإلا يتوقف.
- **سحب النقطة للعجلة:** كان التقاط الفأرة على حاوية الشريط بينما معالجات الحركة والإفلات على النقطة، فلا تصل أحداث الحركة إلى النقطة ولا تُكتشف السحبة. صار الالتقاط على النقطة نفسها، ويُقاس اتجاه السحب بإحداثيات المؤشر على الشاشة لا بإحداثيات العنصر (فشريط المهام RTL قد يعكس المحور)، مع احتياط من موضع الإفلات، فلا يُخفى عند أول تبديل تركيز بعد الفتح، فتظهر عجلة Ctrl+Space عند سحب النقطة 18 نقطة للأعلى.

### قيود معروفة

- **حرارة CPU/GPU:** Windows لا يمنح عملية عادية حرارة المعالج أو كرت الشاشة؛ `MSAcpi_ThermalZoneTemperature` يرجع Access denied بلا صلاحيات مدير، وLibreHardwareMonitor يحتاج درايفر ومديراً. تعرض الوحدتان الحمل الآن، وتظهر الحرارة تلقائياً إن أُضيف مصدر مرتفع الصلاحية لاحقاً.
- **FPS:** لا واجهة Windows بسيطة لقياس FPS لأي لعبة؛ يحتاج ETW/PresentMon عادةً بصلاحيات مدير. الوحدة تعرض `—`، وفي `SystemMonitor.FpsProvider` وصلة جاهزة لأي مصدر إطارات لاحق.
- **حيز الشريط:** كل الوحدات معاً تستهلك نحو 380 نقطة من عرض الشريط (475 بكسل عند 125%)، والطي التلقائي يحمي أزرار المهام. من يريد مساحة أكبر يخفي وحدة أو أكثر من الإعدادات أو من قائمة النقطة.

---

## [غير مُصدَر] — مراقب السرعة داخل شريط المهام (2026-12-04) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-04، محدَّث 2026-12-12. أُضيف مراقب سرعة ثنائي الأسطر داخل شريط مهام Windows كنافذة طفل حقيقية لـ`Shell_TrayWnd`، مع فتحه من الإعدادات، والنقر وزر الفأرة الأيمن، وسحب النقطة للأعلى، وإفلات الملفات، وتبديل العجلات بعجلة الفأرة أو بأزرار المفاتيح فوقها. يحجز المراقب حيزاً فعلياً من شريط المهام ويحل محل أيقونة صينية النظام أثناء ظهوره، وتعود الأيقونة فور إخفائه. نجح `dotnet build -c Release` (بقيت تحذيرات `NU1900` وتحذير `Hud.Style` السابقان فقط)، وتحقّق حجز الحيز حياً (549–679 للمراقب و687–1328 للأزرار ثم عاد 551–1328)، وقِيست العيّنات السريعة فعلياً، وتحقّق مسار إخفاء/إعادة أيقونة الصينية بلا استثناء. لم تُنشر النسخة ولم تُختبر التفاعلات يدوياً بعد.

### أُضيف

- **مراقب شريط المهام:** `TaskbarMonitor.cs` ينشئ نافذة WPF طفلاً لـ`Shell_TrayWnd` (وليست نافذة عائمة فوق الشريط) بالعرض 104 نقاط وارتفاع الشريط، ويعيد بناءها تلقائياً إن أُعيد تشغيل Explorer أو تغيّر مقبض الشريط. يعرض سطرين كـNetBalancer: نقطة أكبر (10 نقاط) بلون الثيم مع فراغ واضح بينها وبين المعدل، وسهم رفع بلون `Accent`، وسهم تنزيل بلون `Accent2`، والمعدل بجانب كل سهم.
- **حجز الحيز:** يقلّص المراقب عرض `MSTaskSwWClass` من الجهة الملاصقة له بمقدار المساحة التي يشغلها (مع حد أدنى لعرض الأزرار)، ويعيد العرض الأصلي عند إخفائه. يُعاد الحجز كل ثانية إذا أعاد Explorer تخطيط الشريط، فلا تُرسم أزرار المهام تحت المراقب. تحقق حياً: المراقب 549–679، الأزرار 687–1328، وبعد الإخفاء عادت إلى 551–1328.
- **التفاعل:** النقر يفتح نافذة Network Usage، وزر الفأرة الأيمن يفتح القائمة الكاملة نفسها التي تقدمها أيقونة الصينية (Network Usage، Quick Wheel، New Float، Close All Floats، Welcome Guide، Settings، Exit Adawat) مع Hide Taskbar Monitor، وسحب النقطة للأعلى 18 نقطة يفتح Quick Wheel عند الإفلات، وإفلات الملفات على النقطة يفتح عجلة السحب بالوضع الأخير ثم تُختار زهرة بالنقر.
- **دمج أيقونة الصينية:** أثناء ظهور المراقب تُزال أيقونة `TaskbarIcon` بـ`TryRemove` وتُعاد بـ`ForceCreate` (المسار المدعوم في H.NotifyIcon) بدل تغيير `Visibility` الذي كان يرمي `UpdateState failed.` ويقطع تحديث المراقب؛ ويقوم المراقب بدور الأيقونة بقائمته الكاملة. لا تبقى نقطة وصول مزدوجة ولا يفقد التطبيق منفذاً للخروج، وتعود الأيقونة فور إخفاء المراقب أو فشل تركيبه.
- **نصوص قائمة كاملة:** `UI.MenuEntry` يعرض العنوان في `TextBlock` بلا `TextTrimming`، وأُزيلت نقاط الحذف من عناوين شريط النظام (Welcome Guide، Settings)؛ تُرسم القائمة الآن كاملة حتى مع «Hide Taskbar Monitor»، وتحقّق ذلك بلقطة `--snapshot-menu`.
- **تبديل العجلات بعجلة الفأرة:** `WheelWindow` يستقبل دوران العجلة ويعيد بناء العجلة على الوضع التالي/السابق (Convert/Tools/Actions)، ويعرض الموضع في المركز مثل `TOOLS 2/3`، ويحفظ الوضع في `Settings.LastWheelMode` بعد توقف التبديل (مهلة 600ms) بدل كتابة ملف عند كل نقرة. عجلة الملفات المُسقطة تبقى بعد الإفلات وتُنشَّط لتستقبل دوران العجلة، ويُغلقها النقر خارجها أو زر `Escape`.
- **دوران العجلة أثناء سحب Shell:** خطّاف فأرة منخفض المستوى في `DragMonitor` يلتقط `WM_MOUSEWHEEL` طالما العجلة ظاهرة، فيعمل التبديل داخل Quick Wheel وعجلة الإفلات وحتى أثناء سحب ملف من Explorer (حيث لا تصل الرسائل إلى نافذتنا). يُجمَّع دلتا العجلة عالية الدقة إلى نقرة واحدة كل 120، ويُبتلع الحدث كي لا تتمرر النافذة خلف السحب.
- **أزرار المفاتيح فوق العجلة:** أثناء سحب ملف لا يستطيع Shell إيصال دوران العجلة إلى النافذة، لذا تظهر فوق العجلة ثلاث كبسولات Shift/Ctrl/Alt (بحسب مفاتيح Convert/Tools/Actions في الإعدادات). تمرير المؤشر فوق كبسولة أثناء السحب يبدّل إلى عجلتها فوراً، والنقر عليها يبدّلها في وضع النقر بعد الإفلات، مع إبراز الوضع النشط. كُبِّرت الكبسولات في 2026-12-12 إلى خط 11.5 وحشوة 10×5 وعرض أدنى 46، فصارت أوضح وأسهل إصابة بالمؤشر.
- **إعداد:** خيار «Show upload and download speeds inside the taskbar» في Settings ← Network، ومعه `ShowTaskbarMonitor` في `Settings.cs` (افتراضياً مغلق) ويشمله Restore Defaults.
- **عيّنات أسرع:** `NetworkMonitor.SetFastSampling(true)` يجعل العيّنة كل نصف ثانية أثناء ظهور المراقب (وترجع إلى 3 ثوانٍ عند إخفائه)، ويعرض المراقب بنفس الإيقاع، فتقترب الأرقام من NetBalancer بدل متوسط ثلاث ثوانٍ. قِيست فعلياً أثناء حركة شبكة: تغيّر كل 500ms تقريباً (8–11 KB/s ثم 4.7 KB/s).

### تغيّر

- `QuickWheel.ShowAt` يتيح فتح عجلة Ctrl+Space برمجياً من النقطة دون المرور بالاختصار.
- `WheelWindow.ShowFiles` يعرض العجلة بقائمة الملفات بعد الإفلات مباشرة، ويُنشّطها لاستقبال عجلة الفأرة والنقر خارجها، مع بقائها مفتوحة حتى يُنقر زهرة أو المركز للإلغاء.
- آخر وضع للعجلة يُحفظ أيضاً عند فتحها باختصار أثناء السحب، فيكون هو الافتراضي في الإفلات والمراقب.
- عجلة الملفات بعد الإفلات لا تُغلقها نهاية سحب Shell؛ تبقى للاختيار بالنقر، ويُنشّطها Adawat بعد الإفلات حتى يعمل تبديل Convert/Tools/Actions بعجلة الفأرة، ويُغلقها النقر خارجها.
- سحب النقطة للأعلى يفتح Quick Wheel عند الإفلات لا أثناء السحب، حتى لا تُغلق العجلة فوراً برفع الزر نفسه.

### أُصلح في 2026-12-12

- **بطء التبديل بين وضع أيقونة الصينية ووضع القياس:** كان كل تبديل يرمي `UpdateState failed.` من `TrayIcon.UpdateVisibility`، فيقطع `Refresh` قبل تشغيل العيّنات السريعة ومؤقّت الحجز، ويظهر Hud، ويهدم نافذة WPF ويعيد بناءها. الآن تُزال الأيقونة وتُعاد بـ`TryRemove`/`ForceCreate` داخل `try/catch`، وتبقى نافذة المراقب حيّة تُخفى وتُظهر بـ`ShowWindow` بدل الهدم، ويُبدأ المؤقّت والعيّنات قبل أي عمل على الأيقونة. النتيجة: تبديل بلا استثناء وبلا رسالة، وحجز يعود خلال ثانية.
- **ترتيب التحديث:** `Tray.SyncMonitor` صار آخر خطوة في `Refresh`، وفشل الأيقونة لا يمنع بدء المتابعة أو العيّنات أو حجز الحيز.
- **الرجوع السريع للقياس:** أُضيف «Show Taskbar Monitor» إلى قائمة أيقونة الصينية، فلا حاجة لفتح Settings للعودة من وضع الأيقونة.
- **تخزين مؤجّل:** حفظ `LastWheelMode` لا يحدث عند كل نقرة عجلة، بل بعد توقف التبديل بـ600ms وعند إغلاق العجلة/الخروج.

### حدود معروفة

- المراقب نافذة طفل داخل الشريط وليس Deskband COM: لا يحجز مساحة رسمية، ولا يتطلب تسجيل COM أو إعادة تشغيل Explorer. يظهر في الفراغ بجوار صينية النظام/NetBalancer، وإذا امتلأ الشريط تماماً فقد يغطي زر المهمة الأيسر.
- يدعم شريط المهام الأساسي فقط (الشاشة الواحدة الحالية)؛ أشرطة المهام الثانوية في الشاشات الإضافية غير مدعومة بعد.
- ألوان المراقب تتبع ثيم Adawat (Paper & Ink أو Graphite Pro، Light/Dark) لا ثيم شريط Windows، وقد يبدو سطحه فاتحاً على شريط داكن.

---

## [غير مُصدَر] — تسمية نوافذ Float وقوائم سياق أوضح (2026-12-04) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-04. أُضيفت تسمية مباشرة لنافذة Float، وأُصلحت قوائم السياق التي كانت تُقصّ عند حدود الشاشة أو لا تُغلق بالنقر خارجها. نجح `dotnet build -c Release` (بقيت تحذيرات `NU1900` وتحذير `Hud.Style` السابقان فقط)، ولم تُنشر النسخة بعد.

### أُضيف

- **تسمية نافذة Float:** زر قلم صغير بجانب اسم النافذة أعلى Float يفتح تحريراً مباشراً في المكان نفسه. `Enter` أو النقر خارج الحقل يحفظ الاسم، و`Escape` يلغي، والاسم الفارغ يعود إلى «Float». يظهر الاسم في رأس النافذة ويُضبط كعنوان للنافذة، ويبقى طوال فتحها.
- **تحسين قوائم السياق:** `UI.Menu()` تفرض عرضاً أدنى مريحاً (220px) وسقف ارتفاع حسب الشاشة، وقالب القائمة صار يحتوي `ScrollViewer` حتى تتمرر القوائم الطويلة بدل قصّ آخر عناصرها. كُبِّرت حشوة العناصر والخط قليلاً، ووُسِّعت مسافة الأيقونة عن النص.

### تغيّر

- **الإغلاق عند النقر خارج القائمة:** كل قوائم السياق المبنية عبر `UI.Menu()` صارت `StaysOpen = false`، فتُغلق عند النقر خارجها (قائمة شريط النظام، وقوائم Float والحافظة والمفكرة وغيرها).
- القوائم الأطول من الشاشة تعرض شريط تمرير رأسياً بدل الاقتصاص، والقوائم القصيرة تبقى بعرضها المريح الجديد.

---

## [غير مُصدَر] — دفعة الشبكة وقارئ النصوص الافتراضي (2026-12-03) 🟡 بانتظار تحقق المستخدم

> **الحالة:** 2026-12-03. اكتمل تنفيذ نافذة استهلاك الشبكة (B-01/B-02/B-03) واستبدال عرض النصوص الكبيرة في العارض والمعاينة بقارئ افتراضي. نجح `dotnet build -c Release` بلا أخطاء (بقيت تحذيرات NU1900 وتحذير `Hud.Style` السابقان فقط)، وقيست الاستجابة بلقطات آلية. لم تُنشر النسخة ولم تُشغَّل نافذة الشبكة بعد؛ التحقق النهائي عند المستخدم.

### أُضيف

- **مراقبة الشبكة (B-01/B-02/B-03):** `Adawat.Core/NetworkUsage.cs` يقرأ عدادات المحولات عبر `GetIfEntry2` الأصلي لكل `NetworkInterface`، ويعيّن كل 3 ثوانٍ استمرارياً دون سؤال النظام عن قائمة المحولات في كل مرة (تُخزَّن مؤقتاً خارج خيط الواجهة). تُحفظ الإجماليات لكل محول ولكل يوم في `%APPDATA%\Adawat\network.json`، ويُكتب الملف خارج قفل البيانات.
- **نافذة `NetworkWindow`:** إجمالي الرفع والتنزيل لليوم، أمس، هذا الأسبوع (يبدأ الاثنين)، هذا الشهر، الشهر الماضي، وفترة مخصصة من/إلى؛ رسم بياني للنشاط، واختيار المحول من النافذة نفسها. المحول الفارغ يعني **Automatic**. النافذة تُفتح من قائمة أيقونة التطبيق («Network Usage…») ومن إعدادات الشبكة.
- **إعدادات الشبكة:** اختيار المحول في تبويب الشبكة داخل `SettingsWindow`، مع الإنجليزية في الواجهة والعربية في التوثيق، وثيمَي Paper & Ink وGraphite Pro بوضعَي Light/Dark فقط.
- **قارئ النصوص الافتراضي `Documents/FlowChunksView.cs`:** يستبدل مستند `FlowDocument` واحداً ضخماً بقائمة مقسّمة إلى شرائح صغيرة (نحو 4–5 كتل أو 2500–5000 حرف للشريحة) تُبنى كسولاً عند دخولها مجال الرؤية فقط. التمرير بالبكسل مع `VirtualizingStackPanel` وإعادة تدوير الحاويات، والبحث ينتقل إلى الشريحة المناسبة ثم يبحث داخلها، والتكبير وRTL والنسخ تعمل على الشرائح الظاهرة.
- **تقطيع Markdown والمستندات:** `MarkdownFlow.Chunk` يحلّل Markdown مرة واحدة في الخلفية ثم يبني الشرائح عند الطلب، ويقسّم الكود الطويل عند أسطر، والفقرة الطويلة عند حدود الأسطر. `DocFlow.Chunk` يفعل الأمر نفسه لمستندات HTML/Word/EPUB. يبقى TeX شريحة واحدة كما كان، ومسار PDF دون تغيير.

### تغيّر

- `DocumentViewer` و`MarkdownViewer` يستخدمان `FlowChunksView` بدل `FlowDocumentScrollViewer` للملفات النصية؛ البحث والتمرير والتكبير وRTL والثيم أُعيد ربطها بالقارئ الجديد، وبقيت شاشات التحميل والأخطاء وPDF كما هي.
- `MarkdownFlow.SplitParagraphs` أُعيدت كتابتها بمرور خطّي واحد بدل إعادة تقطيع النص المتبقي في كل مرة (كانت تربيعية على سجل 7.2MB بسطر واحد)، والتقطيع يتم عند حدود الأسطر كلما أمكن فلا تُقطع أسطر السجل في منتصفها.
- فاصل المستندات في العارض صار يُبنى فقط حول الشاشة؛ فتح ملف 6.4MB لم يعد يجمّد الواجهة ثوانٍ، والتنقل بعيداً في البحث لا يقيس الشرائح السابقة.

### قياسات آلية (Release، لقطات نافذة العارض)

| الملف | الحجم | أقصى توقف لواجهة المستخدم | زمن القفز إلى 50% |
|---|---|---|---|
| `medium.md` | 132KB | ~0.2s | ~0.05s |
| `big.md` | 6.4MB | ~0.2s | ~0.1s |
| `huge-log.txt` | 7.2MB | ~0.15s | ~0.07s |

قبل التغيير كان مستند 900KB يستغرق نحو 3.5 ثوانٍ في قياس واحد، و803KB Markdown كان يظل يُبنى بعد 40 ثانية عند إرفاقه بالعارض. القياسات الحالية تعني أن التكلفة صارت محصورة في الشريحة الظاهرة.

---

## [غير مُصدَر] — دفعات المرحلة 4 النهائية: تجميد اللقطة، استعادة النوافذ، العارض بتبويبات، PDF، وLaTeX الموسّع 🟡 مراجعة ساكنة

> **الحالة:** 2026-11-25. خمس دفعات متتابعة (A–E) أكملت طلب المستخدم: لقطة شاشة مجمّدة كأداة القص النظامية، إصلاح النوافذ المصغّرة عند استعادتها، فصل معاينة الحافظة/المفكرة عن عارض بعجلات بتبويبات، عارض صفحات PDF بحد ذاكرة 256MB، وقارئ LaTeX أشمل. لا Build ولا تشغيل ولا اختبار واجهة في هذه الجلسة.
>
> **تحديث 2026-11-26:** متابعة طلب المستخدم: تسريع تمرير PDF، إزالة ازدواج زر «Open»، وإضافة طبقة نص/بحث داخل صفحات PDF (بلا WebView2 وبلا حزم جديدة).

### أُضيف

- **الدفعة A — تجميد الشاشة أثناء اللقطة:** `SnippingOverlayWindow` يرسم الصورة الملتقطة كأول عنصر في اللوحة (`Image`، `Stretch.Fill`، `HighQuality`، بلا تفاعل) خلف قناع التعتيم، وتُعاد مطابعتها عند `SizeChanged`. فما يظهر داخل التحديد هو اللحظة التي ضُغط فيها الاختصار، لا شاشة تتغير تحت المؤشر.
- **الدفعة B — استعادة النوافذ المصغّرة:** `WindowLifecycle.ActivateIfOpen` يعيد النافذة من التصغير قبل `Activate`، و`BringToFront` جديد يعرض المخفية ويعيد المصغّرة ويمنح التركيز. `ToolWindow.Present` يستخدمه، فنوافذ العجلة والحافظة والمفكرة والإعدادات تعود سليمة من شريط المهام. محرر المفكرة ونافذة المعاينة صارا `ShowInTaskbar = false` لأنهما تابعان لنافذة أخرى.
- **الدفعة C — فصل المعاينة عن العارض:**
  - `MarkdownViewer` بقي **معاينة بسيطة فقط** لما هو أمام الحافظة أو المفكرة: قراءة فقط، بلا زر Open وبلا سحب ملفات أخرى، مع التكبير وRTL والنسخ والتصدير.
  - `Documents/DocumentViewer.cs` نافذة جديدة متعددة التبويبات تُفتح من العجلتين ومن عملية `action.open`: شريط تبويبات أعلى، زر Open، سحب وإفلات، تبويب مستقل لكل ملف، إغلاق تبويب، واختصارات `Ctrl+W`/`Ctrl+Tab`/`Ctrl+O`.
  - `Documents/PreviewTabsStore.cs` يحفظ المسارات والترتيب والتبويب النشط ونسبة التمرير والتكبير في `%APPDATA%\Adawat\preview-tabs.json` (حد 20 تبويباً)؛ التبويبات لا تُمحى عند إغلاق النافذة، والملفات المفقودة تُتجاهل عند الفتح.
  - `Catalog.Actions(files)` يضيف `action.open` عندما تكون كل الملفات قابلة للعرض، و`FileKinds.Viewable` = المستندات + `pdf` + `tex/latex`. سُجّل العارض باسم `documents` في `Windows/Catalog`، وأُضيف إلى عجلة **Ctrl+Space** وإلى قائمة أدوات العجلة السريعة في الإعدادات، مع ترحيل `QuickToolsVersion` لإظهاره للمستخدمين الحاليين.
- **الدفعة D — عارض صفحات PDF:**
  - `PdfOps.PageSizes` يقرأ أبعاد الصفحات دون فتحها في الذاكرة، و`PdfOps.RenderPagePng` يرسم صفحة واحدة عند الطلب.
  - `Documents/PdfView.cs`: كل صفحة تبدأ مكاناً فارغاً بمقاسها الحقيقي، ولا تُرسم إلا عند دخولها مجال الرؤية (بحد 6 صفحات لكل مسح)، ويُفتح الملف ويُغلق لكل صفحة.
  - **حد الذاكرة 256MB:** ذاكرة LRU للصفحات المرسومة؛ عند تجاوز الحد تُنسى أقدم صفحة أولاً. يبقى المسار ونسبة التمرير دائماً، فإعادة الفتح تقفز إلى الموضع نفسه.
  - تكبير 40–250% يعيد ضبط مقاسات الصفحات ويرسم الظاهر من جديد؛ التبويبات غير النشطة من نوع PDF تُفرَّغ فوراً حتى لا تجتمع عدة ذاكرات 256MB. النسخ والتصدير مخفيان لتبويب PDF.
- **الدفعة E — قارئ LaTeX موسّع (`Documents/TexFlow.cs`):** يزيل التعليقات ويقرأ `\begin{document}` وبيانات `title/author/date`، ثم يرسم: أقساماً حتى `subparagraph`، قوائم متداخلة، اقتباساً و`verse`، `verbatim/lstlisting/minted`، جداول بخطوطها و`multicolumn/multirow`، صوراً وتعليقات، روابط و`\url`، حواشي ومراجع، بيئات النظريات، أوامر التنسيق والألوان والتحجيم، الحروف المشكّلة والرموز النصية. بيئات الرياضيات تمر عبر `MathText`، والأمر المجهول يحتفظ بنص وسيطه بدل أن يختفي.
- **تحسينات PDF (بعد الدفعة E):** شريط «Page» في تذييل العارض مع حقل انتقال مباشر (`Ctrl+G`)، وزرّا **Fit** (ملاءمة العرض) و**Page** (ملاءمة الصفحة كاملة)، وتنقل بلوحة المفاتيح (`PageUp/PageDown/Home/End`) دون الحاجة لتركيز الصفحة، وزر **Open in app** لفتح الملف في التطبيق الافتراضي، ورسالة واضحة لملف PDF المحمي بكلمة مرور، وتكبير يبدأ من 40% ويرسم حتى 250 DPI عند التكبير العالي.
- **تحديث 2026-11-26 — تمرير PDF أسرع:** `PdfView` يؤخّر فحص الصفحات الظاهرة بـ `DispatcherTimer` (~90ms) حتى يتوقف التمرير، ويخفّض الرسم إلى 3 صفحات لكل مسح، ويستخدم `BitmapScalingMode.Linear`، ويحسب الصفحة الحالية ببحث ثنائي بدل المرور على كل الصفحات.
- **تحديث 2026-11-26 — زر Open واحد:** أُزيل زر «Open...» من التذييل؛ بقي زر `+` في شريط التبويبات عندما توجد تبويبات، وبقي زر «Open...» الكبير في الواجهة الفارغة عندما لا توجد تبويبات. ظهور زر التبويب صار يتبع عدد التبويبات فعلياً.
- **تحديث 2026-11-26 — طبقة نص PDF/بحث:** `PdfOps` يقدّم `PageWords`/`FindPageAsync` مع إحداثيات عرض (أعلى-يسار) تراعي دوران الصفحة؛ `PdfView` يرسم طبقة كلمات شفافة للتحديد/النسخ (`Ctrl+C` أو قائمة السياق) ولتمييز نتائج البحث والانتقال إليها، مع كاش كلمات محدود (~40 صفحة) وإلغاء بحث عند الطلب. `DocumentViewer` يضيف شريط بحث PDF (`Ctrl+F`, `F3`, Enter/Shift+Enter, Escape) وزر Find للتبويبات PDF فقط.
- **تحديث 2026-11-26 — متابعة تفاعل الحافظة/المفكرة والعارض:** أُزيل زر **Export** من `DocumentViewer`. سلوك بطاقات الحافظة والمفكرة صار موحّداً: نقرة مفردة = تحديد بصري فقط، نقرة مزدوجة = فتح نافذة التعديل/التفاصيل (الصورة في الحافظة تفتح معاينة الصورة)، والنقر بالزر الأيمن يفتح قائمة سياق (نسخ/تثبيت أو إلغاء تثبيت/فتح في العارض المؤقت/تعديل التفاصيل/تصدير أو حفظ الصورة/حذف حسب النوع). أزيلت أزرار الوظائف (نسخ/تثبيت/حذف/معاينة/حفظ) من بطاقات الحافظة والمفكرة لأنها متاحة في قائمة السياق، ويُضاء الكارد نفسه عند النقر بالزر الأيمن ليكون واضحاً أن القائمة تتبعه. «فتح في العارض» من الحافظة/المفكرة يفتح معاينة مؤقتة (`MarkdownViewer.OpenPreview`) ولا يضيف تبويباً دائماً إلى `DocumentViewer`.
- **تحديث 2026-11-26 — تكافؤ المعاينة المبسطة:** نافذة `MarkdownViewer` صارت تملك شريط بحث (`Ctrl+F`, `F3`, Enter/Shift+Enter, Escape) وزر Find، وتمريراً أكثر سلاسة عبر `PreviewMouseWheel` على الـ`ScrollViewer` الداخلي، مع تحديد نص ونسخ، إضافة إلى التكبير وRTL والنسخ والتصدير الموجودة سابقاً — لتقترب من خصائص `DocumentViewer` مع بقاء المعاينة مؤقتة.
- **تحديث 2026-11-26 — كشف LaTeX/HTML في المعاينة:** `TexFlow.LooksLikeLatex` يميّز مستند/مقطع LaTeX عن Markdown والنص العادي (بوجود preamble أو بيئة أو أوامر بنيوية متعددة، مع عدم تحويل Markdown الذي يحوي رياضيات إلى LaTeX). و`MarkdownViewer` يستخدم `TexFlow.FromLatex` للنص المكتشف، و`HtmlReader`+`DocFlow` لكتل HTML، فيدعم المعاينة النصية LaTeX وHTML بنفس جودة عارض الملفات مع بقائها مؤقتة.
- **تحديث 2026-11-26 — تكافؤ حوار تعديل الحافظة:** صار حوار `Edit Clipboard Entry` يملك زرّي **Copy** و**Export...** مثل حوار `Edit Note`، وأُضيف خيار **Export...** إلى قائمة سياق عناصر الحافظة النصية ليصدّر النص إلى `.md`/`.txt` مباشرة من القائمة بلا المرور بالمعاينة. التصدير يستخدم النص الحالي في مربع التحرير أو نص العنصر، ويقترح اسماً زمنياً. واتساع الحوار صار 620 مثل حوار المفكرة بعد أن ضاق عرضه السابق (540) على الأزرار الستة وأخرج بعضها من النافذة.
- **تحديث 2026-11-26 — تأكيد الحذف وإعداداته:** حوار تأكيد مؤقت (`ConfirmDialog.Ask`) قبل حذف ملاحظة، أو حذف عنصر من الحافظة، أو «Clear History» لغير المثبّت. الحوار مملوك للنافذة، مودال، وأزراره Cancel/Delete مع `Escape` كإلغاء. وأُضيف في تبويب **General** قسم **Deleting** بخيارين مستقلين: «Confirm before deleting clipboard entries» و«Confirm before deleting notes»؛ إلغاء التحديد يجعل الحذف مباشراً. القيم الافتراضية مفعّلة، وتُحفظ في `settings.json`، ويعيدها «Restore Defaults».
- **تحديث 2026-11-27 — تحميل النصوص الطويلة على دفعات (أداء الفتح):** حوارا `Edit Note` و`Edit Clipboard Entry` يعرضان الآن أول 5000 حرف فوراً، وكل وصول إلى أسفل مربع النص يُلحق الدفعة التالية (5000 حرف) بدل تحميل النص كله في تمريرة تخطيط واحدة. القياس على نص 69152 حرفاً: ~30ms لكل دفعة مقابل ~330ms للتحميل الكامل. النص الكامل يبقى في الذاكرة، لذا الحفظ والنسخ والتصدير والمعاينة والبحث في القوائم تعمل على النص كامل لا على الظاهر فقط. وأي تحرير قبل اكتمال التحميل يُلحق البقية تلقائياً حتى لا يُفقد شيء، والاستيراد يُصفّر حالة التحميل الجزئي قبل استبدال النص.
- **تحديث 2026-11-27 — تسريع تخطيط FlowDocument:** `FlowKit.NewDocument` يعطّل مُحسِّن فاصل الأسطر (`IsOptimalParagraphEnabled = false`). القياس على مستند من 1075 فقرة: ~3.7 ثانية قبل مقابل ~0.2 ثانية بعد، بمظهر مطابق. هذا يزيل التجمد الطويل في المعاينة وعارض المستندات، مع إبقاء بناء المستند غير المتزامن والاحتفاظ بآخر 6 عروض في العارض.

### أُصلح

- **الرياضيات داخل الجداول:** `\\[2mm]` لم يعد يُفهم كبداية رياضيات عرض؛ تُعامل كفاصل أسطر.
- **النص الحرفي:** `$` داخل `verbatim/lstlisting/minted` و`\verb` يبقى حرفياً.
- **أوامر التنسيق:** `\noindent` و`\centering` وأمثالها لم تعد تبتلع بقية السطر، بل تُسقط وسائطها فقط.
- **PDF عند التكبير:** إذا أُبطل الرسم لتغيّر التكبير، يُعاد طلب مسح الصفحات الظاهرة فوراً بدل تركها فارغة.
- **صفحات PDF البيضاء:** كان `PdfView.Decode` يضبط `BitmapCreateOptions.IgnoreImageCache` مع `StreamSource`، فيطلب WPF مفتاح `Uri` غير موجود ويرمي `ArgumentNullException: Parameter 'key'` وتُعلَّم الصفحة فاشلة. أُزيل الخيار؛ `BitmapCacheOption.OnLoad` يكفي لفكّ الترميز من الذاكرة.
- **حالة العارض:** إغلاق نافذة قديمة لم يعد يمسح مرجع نافذة أحدث أُعيد فتحها.
- **ازدواج فتح الملف (2026-11-26):** إزالة زر «Open...» المكرر من التذييل، والإبقاء على مسار واحد واضح بحسب سياق العارض.
- **بطء تمرير PDF (2026-11-26):** تأخير المسح/الرسم أثناء التمرير وتقليل عدد الرسومات لكل مسح واستخدام بحث ثنائي لرقم الصفحة.
- **تصغير قائمة المفكرة/الحافظة عند إغلاق النافذة التابعة (2026-11-26):** السبب أن Windows يصغّر نافذة المالك عند إغلاق نافذة مملوكة، وأن `Owner = null` لا يفصل فعلاً نافذة `ShowInTaskbar = false` لأن WPF يعيد أبوتها إلى نافذة مخفية داخلية بدل إزالة المالك. صار `ToolWindow` يفصل المالك على مستوى Win32 (`SetWindowLongPtr` مع `GWL_HWNDPARENT = 0`) في `Closing`، ويخفي النافذة غير الظاهرة في شريط المهام قبل الفصل تفادي وميض زر، ويبقي استعادة سلسلة المالكين كشبكة أمان. وأضيف `WindowLifecycle.KeepRestored` لقائمتي المفكرة والحافظة: إن صغّرهما النظام كأثر جانبي تُعادان إلى `Normal` فوراً. وبما أن الحافظة تعمل بلا مشكلة، صار محرر الملاحظة بنفس شكل حوار تعديل الحافظة (`Owner` بلا `ShowInTaskbar = false`، أي يظهر في شريط المهام): هذا يجعل `Owner = null` فصلًا حقيقيًا عند الإغلاق ويزيل الفرق البنيوي الوحيد بين المسارين. وتُكتب في `adawat.log` سطور تشخيص عند أي استعادة فعلية.
- **تضليل بطاقتين للحظة (2026-11-26):** `Highlight` في الحافظة والمفكرة يمر الآن على كل بطاقات اللوحة بدل مرجع بطاقة واحد قد يصبح قديماً بعد `RefreshList`؛ فيُزال التضليل عن البطاقة السابقة فوراً بدل بقائه حتى يتحرك المؤشر. هذا خلل مرجعي لا بطء أداء.
- **إغلاق القائمة عند فتح حوار حفظ ملف (2026-11-26):** كانت قائمتا المفكرة والحافظة تُغلقان نفسيهما عند فقدان التركيز، و`SaveFileDialog` حوار Windows أصلي لا يظهر في `OwnedWindows`، فكانت القائمة تُغلق فور فتحه ويضيع التصدير. أُضيف `WindowLifecycle.HoldAutoClose` (عدّاد على خاصية مرفقة يفحصه `CanAutoClose`) ويُطبَّق حول `ShowDialog` فقط في: تصدير الملاحظة، حفظ صورة الحافظة، تصدير نص الحافظة، وتصدير المعاينة. سلوك الإغلاق عند فقدان التركيز باقٍ كما هو خارج هذه اللحظة.
- **فشل حذف عنصر الحافظة بعد التأكيد (2026-11-26):** عند تفعيل تأكيد الحذف، كان إغلاق الحوار يعيد تنشيط القائمة، و`Activated` يعيد تحميل `entries` من القرص؛ فيصبح العنصر الملتقط من البطاقة غير موجود بالمرجع في القائمة الجديدة، ويفشل `entries.Remove(item)` بصمت. وللصور كان ملف الصورة يُحذف أولاً فيبقى عنصر فارغ. صار الحذف يعيد تحميل القائمة ثم يزيل بالمعرّف (`RemoveAll(e => e.Id == item.Id)`) قبل حذف ملف الصورة، ثم يحفظ ويحدّث القائمة مثل المفكرة.
- **تلاصق السهم والنص في القوائم المنسدلة (2026-11-27):** في قالب `ComboBox` المشترك كان النص يصل إلى سهم القائمة بلا فاصل. أُضيف هامش 8px إلى يسار السهم، فيظهر فاصل ثابت في كل القوائم المنسدلة بما فيها الإعدادات، بلا تغيير في بقية القالب.
- **أزرار حوارَي الإضافة فقط (2026-11-27):** حوار `New Note` صار يعرض `Cancel` و`RTL / LTR` و`Import...` و`Preview...` فقط، وزرّه الأساسي `Add` بدل `Save`؛ وحوار `Add to Clipboard` صار بعرض 620 ويعرض `Cancel` و`RTL / LTR` و`Import...` و`Preview...` و`Add`. حُذف `Copy` و`Export` من حوار الإضافة، وبقيا في حوارَي التعديل. `Import...` يقرأ ملف `.txt`/`.md` ويستبدل المحتوى (ويملأ عنوان الملاحظة من اسم الملف إن كان فارغاً)، ويُثبَّت الإغلاق التلقائي حول منتقي الملفات مثل بقية حوارات الحفظ.
- **التنقل بالأسهم وEnter في الحافظة والمفكرة (2026-11-27):** `Up/Down` ينقلان التحديد بين البطاقات الظاهرة فقط بعد البحث والفلتر، بلا التفاف عند الطرفين، وتُمرَّر البطاقة المحددة إلى مجال الرؤية. `Enter` يفتح المحدد: الملاحظة → حوار التعديل، صورة الحافظة → معاينة الصورة، نص الحافظة → تفاصيل التعديل. بدون تحديد يبدأ `Down` من الأولى و`Up` من الأخيرة، وتبقى أزرار النافذة تحتفظ بمفتاح Enter الخاص بها.
- **تحديد متعدد وحذف بـDelete في الحافظة والمفكرة (2026-11-27):** النقر مع `Ctrl` يبدّل تحديد البطاقة دون إلغاء بقية التحديد؛ قائمة السياق تطبق الإجراءات المتاحة على المجموعة المحددة (نسخ/تثبيت/تصدير/حذف، مع تعطيل الإجراءات الخاصة بعنصر واحد عند تعدد التحديد). زر `Delete` يحذف العناصر المحددة بعد التأكيد المعتاد، ويحترم البحث/الفلتر لأن التحديد يُزال للعناصر غير الظاهرة.
- **E-01 تحميل تدريجي للحافظة والمفكرة (2026-11-27):** عرض جميع العناصر المثبتة دائمًا + أول 20 عنصرًا غير مثبت، مع زر `Load more` لكل 20 إضافية. المثبتون لا يُحسبون ضمن حد الـ20. ينطبق على القائمة والبحث مع الحفاظ على الترتيب/التثبيت/البحث؛ تغيير البحث يعيد الصفحة الأولى.
- **تحسين أداء الحافظة (2026-11-27):** التقاط الحافظة وانتظار 80ms يعملان خارج خيط الواجهة، قراءة/كتابة JSON تتم عبر كاش بالذاكرة مع حفظ مؤجل ذري، ونافذة الحافظة تُحمّل السجل في الخلفية وتحدّث نفسها من حدث `Changed` بدل إعادة قراءة القرص عند كل `Activated`.
- **تحسين أداء المفكرة وحدود الحافظة (2026-11-27):** المفكرة تستخدم كاشًا بالذاكرة وحفظًا ذريًا في الخلفية، وتُحمّل القائمة بشكل غير متزامن عند الفتح لتقليل التعليق عند فتح/حفظ ملاحظات كبيرة. الإعدادات gained خيارات حد تاريخ نص الحافظة (`100/500/1000/Unlimited`) وحد صور الحافظة (`10/20`) مع تطبيق الحد وحذف الأقدم غير المثبت عند الحفظ/الالتقاط.

### لم يُنفَّذ

- لا Build/تشغيل/اختبار واجهة. لا WebView2 ولا JavaScript ولا شبكة ولا حزم NuGet جديدة. لا تغيير على Bluetooth/C-03 أو دورة حياة Phase 1. لا تنضيد LaTeX حقيقي.
- تحديد/بحث نص PDF يعمل على النص المستخرج من PDF (نصي)؛ ملفات PDF الممسوحة ضوئياً بلا طبقة نص ستبقى بلا تحديد/بحث حتى إضافة OCR مستقبلاً.

---

## [غير مُصدَر] — المرحلة 4: عارض نصوص منسّق أصلي (Markdown وLaTeX وسحب الملفات) 🟡 مراجعة ساكنة

> **الحالة:** 2026-11-23. تنفيذاً لقرار المستخدم (2026-11-22) بإلغاء «محرك عرض المستندات» (WebView2) و«LaTeX وPDF والعرض المتقدم»: صار العارض الحالي يفهم Markdown وLaTeX ويعرضهما منسّقين، ويقبل سحب ملف مدعوم وفتحه في نفس الواجهة — بلا محرك ويب ولا حزم جديدة.
>
> **تحديث 2026-11-25:** هذا الوصف سابق للدفعات A–E. المعاينة الآن بسيطة بلا Open أو سحب ملفات، والعرض متعدد التبويبات في `DocumentViewer`، وPDF وLaTeX الموسّع أُضيفا. انظر الإدخال الأعلى.

### أُضيف

- **`Documents/FlowKit.cs`:** القطع المشتركة — إنشاء `FlowDocument` بفرش الثيم الحيّة، كتل كود بخط أحادي واسم لغة، خطوط فاصلة، روابط، ملاحظات، صور. `LoadImage` يقبل `data:` والمسارات النسبية **داخل مجلد المستند فقط** ويرفض أي مسار يخرج عنه.
- **`Documents/MathText.cs`:** قارئ LaTeX مبسّط. يعزل `$...$` و`$$...$$` و`\(...\)` و`\[...\]` قبل تحليل Markdown (حتى لا تفسد `*` و`_` التنسيق)، ثم يرسم: يونانية، عمليات وعلاقات وأسهم ومجموعات، كسوراً متراكبة، أسساً ولواحق، `\sqrt`، خطوطاً عليا/سفلى، `\text`/`\mathbf`/`\mathit`. الأمر المجهول يبقى باسمه بدل أن يختفي، والكتل البرمجية لا تُمسّ.
- **`Documents/MarkdownFlow.cs`:** Markdig AST ← `FlowDocument`: عناوين، غامق/مائل/حذف/تمييز، جداول، قوائم متداخلة ومهام، اقتباسات، كتل كود، footnotes، روابط، صور، HTML مضمّن كنص. ويضم `LooksLikeMarkdown` لكشف النص المنسّق دون تفسير النص العادي خطأً.
- **`Documents/DocFlow.cs`:** يرسم `Doc` القادم من `DocumentOps` (docx/doc/odt/rtf/html/epub) بنفس المظهر: عناوين، فقرات بمحاذاتها، قوائم متداخلة، جداول، اقتباسات، كود، صور، فواصل صفحات.
- **نافذة معاينة جديدة:** `MarkdownViewer.OpenFile(path)` بجانب `OpenPreview(title, text)`؛ أدوات فتح ملف، تكبير/تصغير، RTL/LTR، نسخ، تصدير نسخة، وإغلاق. سحب ملف مدعوم يُظهر تلميحاً ثم يفتحه في مكانه، وعدة ملفات تفتح نوافذ لكل منها، وغير المدعوم يُرفض.
- **`UI.ToolWindow.Header`:** لتمكين النافذة من تحديث عنوانها عند تحميل ملف مسحوب.

### أُصلح

- **كشف الصيغة:** النص العادي يحتفظ بأسطره ولا يُفسَّر كـ Markdown إلا عند وجود إشارات واضحة (`#`، `-`، `>`، جدول، كود، `**`، `](`...).
- **الأمان:** لا JavaScript ولا شبكة ولا تعقيم HTML لأن لا HTML يُنفَّذ؛ الصور مقيّدة بمجلد المستند، والروابط الخارجية تُفتح في المتصفح فقط بعد فحص البروتوكول.
- **الثيم:** العارض يستخدم فرش الثيم الحيّة وخطوطه، فيتبع تبديل الثيم والزوايا أثناء العرض.

### لم يُنفَّذ

- لا Build/تشغيل/اختبار واجهة. لا WebView2 ولا KaTeX ولا PDF.js ولا Mermaid ولا Highlight.js ولا حزم NuGet جديدة. لا تغيير على Bluetooth/C-03 أو دورة حياة Phase 1.

---

## [غير مُصدَر] — دفعة إصلاحات المرحلة 3 (القوائم الداكنة، شفافية التحديد، الزوايا الحيّة) 🟡 مراجعة ساكنة

> **الحالة:** 2026-11-22. استجابةً لثلاث ملاحظات: اختفاء نص قائمة أيقونة الشريط في الوضع الداكن، تحديد لقطة الشاشة غير الشفاف، وعدم تطبيق أنصاف أقطار الحواف حيّاً في كل النوافذ والأزرار.

### أُصلح

- **قوائم السياق:** أُضيف `UI.Menu()` و`UI.MenuEntry()` كمصنع موحّد يضبط لون النص والخط والأيقونة عبر `SetResourceReference` على **كل عنصر**، لا عبر الستايل الضمني وحده. استُخدما في قائمة أيقونة الشريط وقائمتي Float وقائمة بطاقات PDF. قائمة الشريط لم تعد تُسلَّم إلى `TaskbarIcon.ContextMenu`؛ تُفتح يدوياً بالزرين الأيسر والأيمن، وتُعاد بناؤها عند `Theme.Changed`، فيسقط مسار `H.NotifyIcon` الداخلي الذي كان يفقد الألوان.
- **شفافية التحديد:** صار خلفية مستطيل التحديد في `ScreenCapture` هي `Brushes.Transparent` بدل `Theme.AccentSoft` المعتم، مع إبقاء الإطار بلون الأكسنت وتعطيل `IsHitTestVisible` حتى لا يعترض السحب.
- **الزوايا الحيّة:** `Theme.Publish()` ينشر `Theme.RadiusSmall/Medium/Large/Xl/Card/Control/Pill` كموارد؛ و`CornerRadius` بنية لا تُجمَّد، فبقاؤها في `Application.Resources` آمن. حوّلنا المواضع الـ45 في 18 ملفاً من قيمة محسوبة وقت الإنشاء إلى `SetResourceReference`، فتتبع الزوايا تبديل الثيم فوراً حتى في النوافذ المفتوحة والقوالب المخزّنة. وأُضيف مسح `InvalidateVisual` لشجرة كل نافذة مفتوحة في `UI.RefreshOpenWindows` لإعادة رسم ما يرسم زواياه يدوياً (`MediaKit`/`AudioWindows`).
- **إطار النافذة:** `Native.RoundCorners(window, small)` يستخدم `DWMWCP_ROUNDSMALL` (≈4px) لـPaper و`DWMWCP_ROUND` (≈8px) لـGraphite، ويُعاد تطبيقه عند تبديل الثيم. هذا أقرب تقريب أصلي؛ لا يمكن لـDWM رسم 4/18px بدقة.

### لم يُنفَّذ

- لا Build/تشغيل/اختبار واجهة. لا تغيير على Bluetooth/C-03 أو دورة حياة Phase 1.

---

## [غير مُصدَر] — دفعة إصلاحات المرحلة 3 (التبديل الحيّ والتباعد) 🟡 مراجعة ساكنة

> **الحالة:** 2026-11-21. استجابةً لملاحظتين: تعطّل تبديل الثيم برسالة read-only، وأزرار/تبويبات ملتصقة في الإعدادات وفلاتر الحافظة.

### أُصلح

- **التبديل الحيّ:** `Theme.Publish()` صار ينشر **نسخاً مجمّدة** (`Clone` + `Freeze`) من الفرش تحت مفاتيح `Theme.*` بدل الفرش الحيّة؛ لأن `Application.Resources` يجمّد أي `Freezable` يُضاف إليه، وكان `Apply` يرمي `Cannot set a property ... read-only` ويتوقف قبل تحديث النوافذ. الفرش الحيّة بقيت خارج الموارد، فيتغيّر لونها في مكانه للعناصر ذات المرجع المباشر، بينما تحصل عناصر `DynamicResource` على النسخة الجديدة. أُضيفت حماية في `Theme.Set`: أي فرش مجمّد يُستبدل بنسخة جديدة بدل رمي استثناء. تغيير الوضع (Light/Dark) أو الثيم بالكامل يطبَّق فوراً دون إعادة تشغيل.
- **التباعد:** مقياس موحّد (4/8/12/16): `UI.Row` و`UI.FieldRow` صار لهما هامش رأسي، و`UI.Segmented` حشوة 3 px وهامش 4 px لكل خيار وارتفاع أدنى 30، وأزرار `UI.Button` حشوة `14,6` وارتفاع أدنى 30. في الإعدادات: عناصر التنقل 8 px حشوة و2 px هامش، وعناوين الأقسام 18/10. في الحافظة: صف البحث والفلاتر 12 px، وعدّاد العناصر 12 px، وأزرار البطاقات 6 px، والبطاقات 4 px. وأُضيفت هوامش لأزرار ترتيب الصور وأدوات الفيديو والتعليقات.

### لم يُنفَّذ

- لا Build/تشغيل/اختبار واجهة. لا تغيير على Bluetooth/C-03 أو دورة حياة Phase 1.

---

## [غير مُصدَر] — دفعة إصلاحات المرحلة 3 (تفاعل حي، تمرير موحّد، إعدادات مقسّمة) 🟡 مراجعة ساكنة

> **الحالة:** 2026-11-18. استجابةً لملاحظات المستخدم بعد البناء: الثيم لا يتبدّل فوراً، خطوط بيضاء في القوائم، سكرول بار غير منسجم، مربعات نص ضيقة، إعدادات أطول من الشاشة، وكلمات العجلة ملاصقة للحواف.

### أُصلح

- **التبديل الفوري:** أنماط `UI.cs` وقوالبها صارت تشير إلى فرش الثيم عبر `DynamicResource`/`SetResourceReference` بدل تخزين نسخة داخل `Style`/`ControlTemplate`؛ لأن WPF يجمّد أي `Freezable` داخل قالب، وكان ذلك سبب استثناء «read-only state». أُضيف `Theme.Publish()` لتسجيل الفرش والخطوط كمصادر حيّة، ويُستدعى بعد `Theme.Apply` وعند تثبيت الأنماط. تغيير الثيم/الوضع يطبَّق الآن فوراً على النوافذ المفتوحة.
- **الخطوط البيضاء:** نمط `Separator` الضمني يستخدم `Theme.Line`، وقوائم السياق لم تعد تعرض فواصل بيضاء.
- **السكرول بار الموحّد:** نمط `ScrollBar` جديد (10 px، مسار شفاف، مقبض مستدير، ألوان hover/drag) مع دعم أفقي/عمودي، مثبّت كافتراضي في `InstallThemeResources`. القالب مبني بـXAML لأن `Track` عنصر واجهة وليس لوحة ولا يقبل `AppendChild`.
- **مربعات النص:** `MinHeight = 32` وحشوة `9,4`، ومشغّل (trigger) في قالب `TextBox` يوسّط حامل النص رأسياً عندما يكون `VerticalContentAlignment=Center`، بينما تبقى المحررات متعددة الأسطر (المفكرة، الحافظة، محتوى QR، نتيجة QR) على `Top`. و`ComboBox` بارتفاع 32. أُضيف `UI.FieldRow` لصفوف النموذج الممتدة، واستُخدم في Add Shortcut وعنوان المفكرة، ونُقلت أزرار Browse أسفل حقل الهدف ليتسع له كامل العرض ولا يتمدد أثناء الكتابة. حقل الزمن في شريط الوسائط أبقى ارتفاعه 24 عبر `MinHeight` محلي.
- **الإعدادات:** نافذة 820 px بتقسيم أفقي: تنقّل أيسر (190 px) وصفحة يمنى قابلة للتمرير (`MinHeight 360`، `MaxHeight 468`) بستة تبويبات: Appearance/Shortcuts/Tools/Results/Compression/General. لم تعد تتجاوز الشاشة.
- **خطأ بناء (CS0165):** كان `SettingsWindow` يضع دوال بناء الصفحات داخل مصفوفة `Func<StackPanel>`، فيجبر المترجم على أسر `pages`/`nav`/`host`/`items`/`active` قبل إسنادها. صارت المصفوفة تحمل العنوان والأيقونة فقط، و`Show` يختار الصفحة بـ`switch`؛ لا مفوّضات ولا أسر.
- **العجلة:** عرض النص محسوب من قوس البتلة وعدد الخيارات، والخط يتقلّص تلقائياً للكلمات الطويلة، مع التفاف وحشوة 2 px؛ طُبّق على العجلة والعجلة السريعة فلا تلامس الحواف.
- **الخطوط الحيّة:** `UI.Text` يستخدم `Theme.Font` كمصدر ديناميكي، وPicker/Check لا يثبّتان الخط محلياً، فيتبع النص تغيير الثيم.

**ملاحظة على أنصاف الأقطار:** الألوان والخطوط تتبدّل فوراً في كل النوافذ المفتوحة. أنصاف الأقطار تُحسب عند إنشاء العنصر، فإن كانت نافذة أخرى مفتوحة أثناء التبديل أخذت زوايا الثيم الجديد عند إعادة فتحها؛ نافذة Settings تعيد بناء نفسها فوراً. لا حاجة لإعادة تشغيل التطبيق.

### لم يُنفَّذ

- لا Build/تشغيل/اختبار واجهة. لا تغيير على Bluetooth/C-03. Paper & Ink بقي بصرياً كما في العرض.

---

## [غير مُصدَر] — المرحلة 3 (تنفيذ الثيمين المعتمدين) 🟡 مراجعة ساكنة

> **الحالة:** 2026-11-18. اختار المستخدم **Paper & Ink** و**Graphite Pro**، ونُفِّذا كثيمين قابلين للاختيار. لا Build/تشغيل/اختبار واجهة ضمن الجلسة.

### أُضيف

- `Theme.cs`: لوحات ألوان مطابقة للعرض لكل من Paper & Ink وGraphite Pro بوضعي Light/Dark، فرش `SolidColorBrush` قابلة للتعديل، رموز مشتقة (حدود، بطاقات، HUD، عجلة، QR)، خطوط لكل ثيم، وأنصاف أقطار Paper 1–6 px وGraphite 6–20 px.
- `Settings.cs`: `AppTheme` (`PaperInk`, `GraphitePro`) و`AppThemeMode` (`Light`, `Dark`) مع `Settings.Theme` و`Settings.ThemeMode`.
- `SettingsWindow.cs`: قسم **Appearance** لتبديل الثيم والوضع فورياً، وإعادة بناء الجسم والتذييل والكروم عند التغيير، وتحديث نوافذ الأدوات المفتوحة.
- `UI.cs`: أنماط ضمنية لـ TextBox وCheckBox وRadioButton وComboBox وComboBoxItem وContextMenu وMenuItem وSeparator وToolTip، و`InstallThemeResources` و`RefreshOpenWindows`، و`ToolWindow.RefreshTheme`/`ClearLeading`/`ClearTrailing`، وعنوان بخط العرض.
- `Native.cs`: `DarkTitleBar` لشريط عنوان أصلي داكن.

### تغيّر

- استبدال الألوان والزوايا الثابتة في العجلة والعجلة السريعة وHUD وFloat والحافظة والمفكرة وWelcome وQR ومعاينة اللقطة والتقاط الشاشة وTextOverlay وFloatDialogs وMarkdownViewer وQuickLauncher ونوافذ PDF/الصوت/الفيديو/الصور/التعليقات برموز الثيم.
- `Program.cs` و`Snapshots.cs`: تطبيق الثيم وتثبيت الأنماط قبل إنشاء النوافذ.
- `Docs/design-preview/preview.css` و`preview.js`: تحديث Graphite Pro إلى زوايا 6–20 px وتصحيح وصفه، مع الحفاظ على ألوانه حرفياً.

### لم يُنفَّذ

- لا System mode (قرار سابق)، ولا تعديل على Bluetooth/C-03، ولا Build/تشغيل/اختبار واجهة. Paper & Ink بقي بصرياً كما في العرض.

---

## [غير مُصدَر] — المرحلة 2 (عرض التصاميم الخمسة) ✅ اعتُمد

> **الحالة:** 2026-11-17. العرض جاهز للمراجعة، وG-02 ينتظر اختيار المستخدم.

### أُضيف

- `Docs/design-preview/index.html`: صفحة عرض واحدة بشريط علوي للتبديل بين التصاميم ووضعي Light/Dark، وتفرش كل الأسطح: العجلة، العجلة المدمجة، HUD، الحافظة، المفكرة، الإعدادات، Float والقائمة، نتيجة QR، معاينة اللقطة، عناصر التحكم، الألوان، الخطوط، الأيقونات، وأسطح مستقبلية.
- `Docs/design-preview/preview.css`: رموز تصميم منفصلة لكل اتجاه (Light/Dark)، تخطيط متجاوب، وحركة خفيفة بلا تأثيرات ثقيلة.
- `Docs/design-preview/preview.js`: تبديل التصاميم والوضع، حفظ محلي، عجلة SVG تفاعلية، QR تجريبي، HUD، بحث الحافظة، واختصارات `1`–`5` و`L`.

### التصاميم

- **Fluent Calm:** أسطح محايدة متعددة الطبقات، أزرق واحد، كثافة مريحة، وإحساس Windows أصلي.
- **Paper & Ink:** ورق دافئ وحبر داكن وخطوط Serif للعناوين، بحدود صلبة وظلال شبه معدومة.
- **Soft Mint:** زوايا كبيرة، لمسات نعناعية، ظلال ناعمة، وأزرار Pill.
- **Graphite Pro:** داكن افتراضياً، كثافة عالية، إشارة كهرمانية، وتسميات Mono.
- **Violet Studio:** مساحات تحريرية، إشارة بنفسجية، وعمق ناعم مناسب للعمل الإبداعي.

### لم يُنفَّذ

- لا تغيير جديد في كود C# خلال هذه المرحلة، ولا Build/تشغيل/اختبار واجهة. المرحلة 2 تصميم فقط، والتوقف إلزامي حتى اختيار المستخدم.

---

## [غير مُصدَر] — المرحلة 1 (استقرار النوافذ والعجلة) ✅ متحققة

> **تحقق المستخدم:** 2026-11-17. اعتُمدت D-01/D-02/A-04 كمكتملة.

### أُضيف

- `windows/src/Adawat.App/WindowLifecycle.cs`: تتبع `Closing`/`Closed`، و`CloseOnce`/`HideOnce`/`CanAutoClose`/`ActivateIfOpen`.

### تغيّر

- **D-01:** كل معالجات `Deactivated` في الحافظة والمفكرة وQuick Launcher وQR ومعاينة اللقطة تستخدم `CanAutoClose` ثم `CloseOnce`؛ `ToolWindow` يتجاهل `Show/Activate` بعد بدء الإغلاق، وزر X وEscape يستخدمان `CloseOnce`.
- **D-02:** حماية `Runner` بعد `await` وعند بدء خروج التطبيق، و`Hud`، و`Floats.ShowResults/CloseAll/Add`، و`ToolWindows.Open`. إعادة فتح الإعدادات والضغط والإطار تحدث بعد `Closed` بدل الإغلاق ثم الفتح الفوري.
- **A-04:** `WheelWindow` و`QuickWheelWindow` أصبحا `EnsureHandle → Place → Draw → Show` مع عرض واحد فقط وبدء الأنيميشن بعد العرض. العجلة السريعة ما زالت تستحوذ على التركيز.
- C-03 (Bluetooth) أُخرج من الخطة الحالية بقرار المستخدم؛ لم يُعدَّل كوده.

### لم يُنفَّذ هنا

- لا Build / تشغيل / اختبار واجهة ضمن جلسة الوكيل. البناء والاختبار نفّذهما المستخدم وتم التحقق.

---

## [غير مُصدَر] — المرحلة صفر

### أُضيف

- `Docs/PROJECT_AUDIT.md`: تدقيق شامل وحالة كل متطلب وملفاتها ومخاطرها.
- `Docs/DEVELOPMENT_STATUS.md`: جدول حالة المتطلبات والمراحل.
- `Docs/PROJECT_ARCHITECTURE.md`: البنية الحالية والاعتماديات وقرارات التصميم.
- `Docs/DEVELOPMENT_ROADMAP.md`: خارطة المراحل والاعتماديات والمخاطر والقرارات المطلوبة.
- `Docs/CHANGELOG.md`: هذا الملف.
- `Docs/TEST_REPORT.md`: التحققات الساكنة وخطة اختبار المستخدم.

### تغيّر

- لا تغيير في الكود.
- لم يُنفَّذ Build أو تشغيل أو اختبار واجهة.

---

## [6e9749d] — 2026-11 — english interface only

### تغيّر

- تحويل واجهة التطبيق إلى الإنجليزية بالكامل.
- `L10n` أصبح تمريراً إنجليزياً.
- حذف ملفات الموارد العربية من الواجهة.
- إزالة `Settings.Language` وخيار `--lang` ومنتقيات اللغة.
- تثبيت الواجهة على LTR.
- تحديث المثبّت والتوثيق للواجهة الإنجليزية.

### حُفظ

- OCR العربي.
- الكشف التلقائي عن RTL في المحتوى.
- مصحح تخطيط لوحة المفاتيح العربية/الإنجليزية.
- مطابقة أسماء مجلدات Bluetooth العربية.
- معالجة المستندات العربية.

---

## [0281357] — clean code

### تغيّر

- تنظيف عام للكود قبل تحويل الواجهة.
- لا تفاصيل إضافية موثقة في هذا السجل.

---

## تغييرات غير ملتزمة بعد (Working Tree)

- نقل ملفات التوثيق من جذر المستودع إلى `Docs/`:
  - `PROJECT_ANALYSIS.md`
  - `README.md`
  - `README.ar.md`
  - `THIRD-PARTY-NOTICES.md`
- إضافة `Docs/MASTER_DEVELOPMENT_SPECIFICATION.md`.
- إضافة ملفات المرحلة صفر الستة.

> هذه التغييرات موجودة في working tree ولم تُلتزم بعد. لا تُعد جزءاً من تاريخ Git حتى تُ Commit.

---

## ملاحظات الإصدار

- الإصدار الحالي في `Directory.Build.props`: `1.1.0`.
- لا تغيير في الاعتماديات خلال المرحلة صفر.
- `Markdig` و`Microsoft.Web.WebView2` ما زالا مرجعين غير مستخدمين في كود المنتج.

