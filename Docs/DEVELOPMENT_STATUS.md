# حالة التطوير

> آخر تحديث: 2026-12-18 — **أداة ملتقط ألوان الشاشة (Color Picker) في العجلة السريعة**: أُضيفت أداة `color_picker` رابعة عشرة بأيقونة القطّارة `\uEF3C` (`Catalog.Icons.Eyedropper`) في `ColorPickerOverlay.cs` تلتقط الشاشة الافتراضية كاملة دون تعتيم وتعرض أثناء التحويم عدسة تكبير 7×7 حادة ومربع اللون و`#RRGGBB` و`RGB` في لوحة تتبع المؤشر وتنقلب/تُقيَّد عند الحواف مع مؤشّر تصويب مخصّص وشريط تلميح علوي، وتنسخ HEX بالنقر الأيسر أو Enter مع نغمة وإشعار نجاح وتلغي بيمين الفأرة أو Esc؛ وأُضيفت إلى العجلة وSettings ← Tools وOrder (`quickMeta`) و`Settings.QuickToolIds`/`QuickToolsOrder` مع ترحيل `QuickToolsVersion < 4` ولقطة `color-picker` ولقطة تأشير `quick-wheel-hover-color`؛ نجح البناء 0 أخطاء واختبار نواة مؤقت للترحيل وتعطيل/إعادة تفعيل الأداة وقراءة البكسلات وتحويل الألفا، ولُقطت `color-picker` و`quick-wheel` و`quick-wheel-hover-color` و`settings-tools` و`settings-order` بملف تعريف مؤقت (S-177، والتحقق الحي في T-60)؛ وقبلها في اليوم نفسه — **إعادة ترتيب تبويبات Settings وإصلاح Restore Defaults وإزالة سهم الشبكة**: أُعيد ترتيب تبويبات Settings إلى Appearance، Shortcuts، General، Tools، Taskbar، Order، Alerts، Network، Results، Compression، Translation، Backup (صار Order الفهرس 5 بعد Taskbar وTranslation 10 وBackup 11) مع تحديث `SettingsWindow.cs` و`Snapshots.cs` و`SensorOverlay.cs` و`ScreenTranslateOverlayWindow.cs` و`TaskbarMonitorView.cs`؛ ونُقلت إعادة التعيين إلى `Settings.ResetUserDefaults()` فأصبح زر Restore Defaults يعيد كل تفضيلات المستخدم بما فيها `FloatHotkey`/`QuickWheelHotkey`/`EnabledQuickTools`/`OcrLanguage`/`ImageQuality`/`ResizeMaxPixels`/`CompressImageMaxPixels`/`CompressVideoMaxHeight` ويستدعي `GlobalHotkeys.Update()` و`ClipboardHistory.Save(ClipboardHistory.Load())` مع إبقاء `TaskbarSensorsEnabled` و`HasSeenWelcome` و`LastWheelMode` و`QuickToolsVersion` وبيانات المستخدم الخارجية؛ وأُزيل سهم `\uE76C` من تذييل لوحة تحويم الشبكة (Open Network details) فلا يظهر `>` أثناء قياس الشبكة؛ نجح البناء 0 أخطاء واختبار `ResetUserDefaults` ولقطات `settings-*` و`taskbar-network-panel` (S-176، والتحقق الحي في T-59)؛ وقبلها في اليوم نفسه — **صفحة Order للترتيب بالسحب والإفلات للعجلة السريعة وشريط المهام والحساسات والطبقة العائمة**: أُضيفت صفحة Settings ← Order (الفهرس 11) بأربع قوائم `OrderList` تعرض المفعّل فقط وتُعيد الترتيب فوراً عبر `QuickToolsOrder`/`TaskbarOrder`/`TaskbarSensorOrder`/`OverlayWidgetOrder` في `Settings.cs` مع تطبيع يتجاهل المجهول/المكرر ويُلحق المفقود وإلحاق المعاد تفعيله بآخر الترتيب، وربط العجلة والطبقة وشريط المهام (ترتيب الجذور والحساسات الفردية) ومفاتيح Settings/Tray، و`FitSensors`/`ApplyVisibility` يُبقيان Network وMusic بعرضهما الكامل ولا يطويان إلا كتلة الحساسات إلى ⋯ عند ضيق المنفذ، ولقطة `settings-order` واختبار نواة مؤقت للترتيب والتطبيع والإلحاق، والبناء 0 أخطاء (S-175، والتحقق الحي من السحب في T-58)؛ وقبلها في اليوم نفسه — **دقة المعدلات الدقيقة وقائمة Tray الفرعية ودليل الترحيب المحدَّث**: استُبدل التنعيم في `NetworkProcessMonitor` بنافذة متدحرجة 1.0s تحتفظ بأي معدل موجب مهما صغر بدل تصفيره، وتضيف شرائح صفرية للبرامج المتوقفة لتتلاشى سرعتها، وتحتسب بايتات اتصال TCP الجديد عند أول ظهور وتتجاهل الفواصل الأقصر من 20ms وتقيس فجوات ESTATS الممتدة؛ أُضيف تتبّع مستقل لخطوط أساس IPv4/IPv6 فتبقى خطوط الأساس والسجل عند فشل عائلة وحدها، ويعيد فشل العائلتين `ready=false` دون تقديم آخر طابع زمني. أُضيف في `NetworkFormat` عرض `<1 B/s` و`<0.01 KB/s`/`<0.01 MB/s` (و`KiB`/`MiB`) و`<1B`/`<0.1K`/`<0.1M` للقيم الموجبة الدقيقة مع بقاء الصفر `0 B/s`/`0B`. اشترك `TaskbarMonitorView` في `NetworkMonitor.Sampled` وحدّث الكبسولة ولوحة التحويم عبر `Dispatcher` بعد كل عيّنة. أُضيف `UI.MenuSubmenu` وقالب `MenuItemStyle` بـ`PART_Popup` وسهم `Theme.Icons`، وجُمعت مفاتيح الوحدات السبعة و**Sensor values** في قائمة Tray فرعية **Taskbar widgets & sensors** بدل العنوان المسطّح. أُعيدت كتابة `WelcomeWindow` بأربع صفحات تعكس التطبيق الحالي (المقدمة، شريط المهام، الأدوات والملفات، الختام) وأُزيلت صفحة التمرين القديمة وصفحة التفضيلات والتلميحات الحيّة وتوليد صورة التمرين. البناء 0 أخطاء؛ واختبار النواة المؤقت نجح في 23 حالة تنسيق وفي التنزيل الحي (معدلات موجبة لـ`netproctest.exe`، ثم 4 تكّات `ready=True count=0` بعد انتهائه، و`Reset` أعاد `ready=False top=0`، وتجاهل loopback IPv6)؛ واختبار WPF STA أثبت فتح `PART_Popup` وربط النقر وفحص قائمة Tray الحقيقية (16 عنصراً جذرياً، قائمة فرعية واحدة بتسعة عناصر: 7 مفاتيح + فاصل + Sensor values، وفتحها ورسمها 220×249). لُقطت `tray` و`welcome0`–`welcome3` و`taskbar-network-panel` بملف تعريف مؤقت. القياس ما زال TCP فقط (IPv4/IPv6) ولا يغطي UDP لكل برنامج ولا IPv6 الخارجي، والتحقق الحي بيد المستخدم في T-56/T-57؛ S-174. وقبلها في اليوم نفسه — **لوحة تحويم الشبكة تعرض أعلى ثلاثة برامج استهلاكاً للإنترنت**: استُبدل التلميح النصي لكبسولة الشبكة في شريط المهام بلوحة تحويم WPF مخصّصة تأخير فتحها 110ms ومهلة إغلاقها 160ms، وتعرض بيانات الشبكة السابقة (اسم المحوّل، سرعتا التنزيل/الرفع، مجموعا اليوم ↓/↑) مع ثلاثة صفوف **TOP PROGRAMS** لأعلى البرامج استهلاكاً (أيقونة/بديل واسم وسرعتا تنزيل/رفع) وحالة انتظار/خمول وتذييل «Open Network details»؛ وبقي النقر على الكبسولة يفتح نافذة الشبكة. أُضيف `NetworkProcessMonitor` (`NetworkProcessUsage.cs`) ليقرأ جداول TCP المملوكة للـPIDs (IPv4/IPv6) عبر `GetExtendedTcpTable` ثم ESTATS عبر `GetPerTcpConnectionEStats`/`GetPerTcp6ConnectionEStats` بمخزن ROD 96 بايت مصفَّر، ويجمع فروق `DataBytesIn`/`DataBytesOut` لكل برنامج بحسب مسار التنفيذ مع تنعيم واستبعاد loopback، ويُستدعى من `NetworkMonitor.Sample()` الحالية ويُصفَّر عند `Stop()`، مع حراسة ضد العدّادات التالفة/البائدة (أعلى من 64 TiB أو 25 GB/s أو انخفاض العدّاد أو طول الفاصل). أُضيفت اللقطة `taskbar-network-panel`. البناء 0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، واختبار حي مؤقت أظهر `ready=False` ثم `ready=True` وبرنامج تنزيل واحداً بمعدل 133–433 KB/s ثم `Reset` يعيد `ready=False top=0`، ولقطة اللوحة بملف تعريف مؤقت أظهرت صفّي برامج بأيقونات وسرعات؛ القياس يغطي TCP فقط (IPv4/IPv6) ولا يشمل UDP لكل برنامج دون صلاحيات مدير، والتحقق الحي من التحويم/الفتح/الإغلاق بانتظار المستخدم في T-56؛ S-173. وقبلها في اليوم نفسه — **إصلاح Grant access ليشغّل مساعد حاجب البرامج كمسؤول فقط وإزالة رفع Adawat كاملاً**: أُصلح اتصال زر **Grant access** بالمساعد المرتفع؛ كان `PipeOptions.CurrentUserOnly` في العملية المرتفعة يمنح الـDACL لمجموعة `BUILTIN\Administrators` فقط فيرفض اتصال Adawat العادي (Medium) بالخطأ 5. صار `Program.cs/CreateFirewallPipe` ينشئ الأنبوب عبر `CreateNamedPipeW` بوصف أمان صريح يمنح SID المستخدم الحقيقي صلاحية كاملة (`O:<SID>D:P(A;;0x1f019f;;;<SID>)`) مع تصنيف إلزامي Medium ‏`S:(ML;;NW;;;ME)` ورفض العملاء البعيدين، وأُضيف تشخيص آخر خطأ اتصال إلى رسالة فشل المساعد. أُزيل رفع Adawat كاملاً: لا `RestartElevated` ولا **Restart as administrator** في Tray ولا حدث `Local\Adawat.ElevationRequest`/تسليم المثيل في `Program.cs` ولا `WarmUpAsync` تلقائي عند البدء؛ بقي manifest `asInvoker` ليعمل السحب والإفلات من Explorer، وصار **Grant access** هو المدخل الصريح الوحيد لبدء المساعد الذي يبقى لجلسة واحدة. أُبقيت إصلاحات S-171 لنافذة Network Programs (الارتفاع الثابت و`Grid`/`ScrollViewer` وإزالة البحث). البناء 0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، واختبار فعلي للمساعد المرتفع عبر `runas` بملف تعريف مؤقت أثبت اتصال عميل Medium ورد `list` (`Success=true`) وخروجاً 0 بعد `shutdown` و`UI connected` في السجل المؤقت دون تغيير السجل الحي، ولقطتا `tray` و`network-programs` بملف مؤقت نجحتا؛ التحقق الحي من UAC/Grant access بيد المستخدم في T-55؛ S-172. وقبلها في اليوم نفسه — **جدار الحماية بمساعد مدير دائم، أيقونات البرامج، مفتاح الحجب العام، وحجب كل الاتصالات**: أُعيد بناء تجربة Network Programs لتقارب NetLimiter: كان يُطلب Administrator مرة واحدة عند بدء Adawat فيُشغَّل مساعد مرتفع دائم (`--firewall-helper-server <pipe>`) يخدم التطبيق العادي عبر Named Pipe بطلبات JSON أحادية السطر بلا UAC متكرر (ثم أُزيل الطلب التلقائي في S-172 وصار **Grant access** هو المشغّل)، مع زر **Grant access** وإغلاق نظيف عند الخروج؛ وكل برنامج محجوب يحصل على قاعدتي Windows Firewall (صادرة وواردة) عبر `netsh` أولاً ثم COM كبديل، مع إعادة ضبط اتصالات IPv4 TCP القائمة فوراً (`TcpConnectionCloser`/`SetTcpEntry`) والتحقق من حالة القواعد الفعلية بعد كل عملية؛ أُصلح اتجاه COM (`IN=1`, `OUT=2` من `icftypes.h` بعد تأكيده على 659 قاعدة حية) وصار `BlockingEnabled` يعني تفعيل كل قواعد البرامج و`AllBlocked` يعني تفعيل قاعدتي الحجب العام معاً؛ أُضيفت أيقونات التنفيذيات الحقيقية (`ProgramIcon`/`ShellThumbnail.ForIcon` مع بديل رمزي)، ومفتاح **Blocking** عام يعطّل/يعيد تفعيل كل البرامج المحجوبة مع إبقاء قواعدها، وزر **Block all connections** بقواعد عامة منفصلة (`Adawat Block All - Outbound/Inbound`) ولافتة تحذير مع **Allow all connections** للتراجع الآمن، وواجهة أصفى (ملخص، شريط مسؤول، شارات Blocked/Paused، ملاحظات Rules active/Rules paused/Blocked by Block all/Active connection/Allowed، فرز للنشط ثم المحجوب، و`stateVersion` يمنع الكتابة القديمة)؛ وكان الأنبوب محمياً بـ`CurrentUserOnly` + تصنيف إلزامي Medium (`S:(ML;;NW;;;ME)`) بعد الإنشاء واسم nonce عشوائي (استُبدل `CurrentUserOnly` في S-172 بوصف أمان صريح لـSID المستخدم)؛ البناء 0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، واختُبر الأنبوب فعلياً (SDDL واتصال Medium وطلبات list/block-all/resume/block/الخطأ/JSON التالف/shutdown) دون صلاحيات مدير، ولقطة `network-programs` الجديدة أظهرت 28 برنامجاً و193 اتصالاً مع الأيقونات والمفتاح وزر الحجب العام؛ إضافة/إزالة قواعد فعلية عبر UAC بشرية لم تُجرَ هنا (T-53)، ولم تُمس البيانات الحية أو النسخ الحية؛ S-170 وT-53. وقبلها في اليوم نفسه — **إصلاح عدّاد الرفع وبرامج الشبكة والحجب**: صُحِّح ترتيب حقول `MIB_IF_ROW2` في `NetworkUsage.cs` ليطابق `netioapi.h` (كان `OutOctets` يقرأ `InUcastPkts` أي عدد الحزم الواردة بدل بايتات الإرسال، والحجم 1360 بدل 1352) وصار الرفع يطابق `NetworkInterface`/`Get-NetAdapterStatistics` بالبايت، مع تأكيد صحة اتجاه الرفع/التنزيل في `LiveRate` وشريط المهام؛ وأُضيفت نافذة **Network Programs** (`NetworkProgramsWindow.cs`) التي تعدّد عبر `GetExtendedTcpTable`/`GetExtendedUdpTable` برامج TCP/UDP الحالية (IPv4/IPv6 بلا loopback) مع PID والمسار والمنافذ والحالة وتحديث كل ثانيتين وتصفية، وزر **Block Internet**/‏**Unblock** لكل مسار تنفيذي يضيف/يزيل قاعدة جدار ناري صادرة يملكها Adawat (`Adawat Block - ...`) عبر `FirewallManager.cs` ومساعد مؤقت مرتفع (`--firewall-helper` عبر `FirewallClient.cs` و`runas`) بلا رفع التطبيق الرئيسي، مع تأكيد وتحذير للمضيفات النظامية، ومدخل في Tray و`NetworkWindow` ولقطة `network-programs`؛ البناء 0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، واختبار حي مؤقت أثبت تطابق رفع 200 حزمة (208490 بايت) بين العدّاد والواجهة، وقراءة جدار الحماية دون صلاحيات مدير، ورسالة رفض الحجب بلا صلاحية؛ S-169 وT-52. وقبلها في اليوم نفسه — **نظام النسخ الاحتياطي الشامل والاستعادة المتحقِّقة والنسخ التلقائي**: أُضيف في `Adawat.Core/Backup` محرك `BackupService` ينسخ في أرشيف ZIP واحد بmanifest (`adawat-backup` v1) وSHA-256 لكل ملف ثلاث فئات: بيانات التطبيق (`settings.json` والملاحظات والحافظة بصورها والموسيقى والشبكة والاختصارات والمعاينة والعربة…)، وقواميس الإملاء وكلمات المستخدم، ونماذج الترجمة اختيارياً (مفعّل افتراضياً)، مع استبعاد السجلات و`WebView2` والكاشات و`Backups` والملفات المؤقتة والتنزيلات الجزئية؛ `Describe` للملخص، `CreateAsync` كتابة متدفقة إلى ملف مؤقت ثم نقل ذري، `Inspect`/`RestoreAsync` يتحققان من الصيغة والإصدار والمسارات وعدم التكرار ثم من حجم وبصمة كل ملف في مجلد مؤقت قبل لمس البيانات، ويكتبان نسخة أمان `pre-restore-...zip` ثم يستبدلان الفئات المذكورة في الأرشيف فقط ويُبقيان النماذج الحالية إن لم تتضمنها النسخة؛ صفحة **Settings ← Backup** (الفهرس 10) فيها الملخص وإنشاء نسخة واستعادتها مع تأكيد وتقدّم وإعادة تشغيل تلقائية عبر `--restart`، وقسم **Automatic backups** (دوري/أسبوعي/شهري، الاحتفاظ بأحدث 3/5/10/20) يشغّل `AutoBackup` (فحص بعد 20 ثانية ثم كل ساعة، كتابة `Adawat-auto-...zip` في `Documents\Adawat Backups`، تقليم الأقدم، تعليق آمن أثناء الاستعادة) ويُحدَّث `BackupLastAutoUtc`؛ حقول جديدة في `Settings` مع تطبيع وإعادة افتراضيات، وتحققت اختبارات نواة مستقلة شملت التلاعب والرفض وtraversal والاستعادة وإبقاء النماذج والتقليم، ولُقطت `settings-backup`، والبناء نجح 0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)؛ مع S-168 وT-51 المنتظر. وقبلها 2026-12-17 — **فحص الإملاء دون إنترنت في العجلة السريعة**: أُضيفت الأداة الثالثة عشرة `spellcheck` (`SpellCheckWindow`) إلى العجلة السريعة بمحرك Hunspell المستورد مصدرياً `WeCantSpell.Hunspell` 1.1.0 وقاموسين عربي/إنجليزي مضمّنين، تفحص النص مقابل اللغات المفعّلة المطابقة لنظام كتابة كل كلمة وتتجاهل الروابط والبريد والمسارات والأرقام والشفرة والرموز، وتعرض بطاقات بالكلمات المشبوهة مع حتى 5 اقتراحات مرتّبة (Replace بالنقر على الاقتراح، Replace All، Ignore للجلسة، Add to User Dictionary، Copy Result) دون استبدال تلقائي مع حفظ التنسيق وحالة الأحرف؛ ومدير قواميس (`SpellCheckDictionariesWindow`) ينزّل 23 حزمة إضافية من manifest مثبّت بالحجم وSHA-256 والترخيص أو يستورد `.aff/.dic` محلياً ويحذف غير المضمّن، وقسم تفعيل اللغات في Settings ← Tools، مع S-167 وT-50 المنتظر ولقطات `spellcheck` و`spellcheck-dictionaries` و`settings-tools` و`quick-wheel` و`quick-wheel-hover-spell`. وقبلها في اليوم نفسه — **إصلاح الصندوق الحي وشاشة Translate باختيار الوضع وترجمة المنطقة المحددة**: صار الصندوق الحي (`LiveTranslateBoxWindow`) نافذة غير طبقية معتمة (`AllowsTransparency=false`، خلفية `Theme.Surface`) يستثنيها `SetWindowDisplayAffinity` مباشرة فيُلتقط سطح المكتب تحتها ويُرسم كخلفية داخلية (`ImageBrush`) تحت تظليل شبه شفاف، فيبدو شبه شفاف بلا Acrylic ولا `SetWindowRgn` وبلا إخفاء/إظهار دوري ولا رعشة ولا التقاط ذاتي ولا بياض/تعليق (مع الإبقاء على الإخفاء المتزامن كبديل عند فشل WDA)، وله حد أدنى 220×96 DIP مفروض داخل الشاشة كي لا يختفي النص عند تحديد مستطيل صغير، ويُحدَّث فقط عند سحب/تحجيم الصندوق أو تغيّر المحتوى تحته (بصمة شبكية كل 700ms) مع تجميع أسطر OCR في فقرات قبل الترجمة بدل ترجمة كل سطر وحده؛ وتبدأ شاشة Translate الآن ببطاقة اختيار وضع (Full Screen / Live Box / Select Region) بلا OCR تلقائي، والخيار الجديد يحدد مستطيلاً وتُقصّ لقطته وتُترجم وحدها وتعرض النتيجة في نافذة مبسطة (`RegionTranslateWindow`) قابلة للسحب والنسخ والإغلاق باتجاه تلقائي؛ مع لقطتي `screen-translate-modes` و`region-translation` وS-166 وT-49 المنتظر. وقبلها في اليوم نفسه — **صندوق الترجمة الحي والنقر على الحساسات** (أُصلح التقاط الصندوق وتحديثه لاحقاً في الإدخال أعلاه): أُضيف زر Live Box في شاشة Translate لسحب منطقة ثم فتح صندوق ترجمة حي شبه شفاف وفوق النوافذ (`LiveTranslateBoxWindow`) قابل للسحب وتغيير الحجم، يستثني نفسه من الالتقاط، ويكتشف التغيّر ببصمة شبكية قبل إعادة OCR/الترجمة المحلية، مع لقطة `live-box`؛ وأُصلح زر RTL/LTR ليقلب مربع الناتج كاملاً؛ وصارت أيقونات Extract Text (`EE6F`) وTranslate (`E8C1`) وFix Layout (`E765`) مميزة مع لقطتي `quick-wheel`؛ والنقر الأيسر على مستطيل الحساسات أو Smart Focus يفتح قائمة القيم كاملة بلا تعارض مع السحب والتمرير ويمين الفأرة؛ وأُعيد تصميم القائمة ببطاقات بلا عنوان «Sensors» مع لقطة `sensor-popup`؛ S-165 وT-48. وقبلها في اليوم نفسه — **تبسيط نافذة الترجمة**: أُزيل النص التوضيحي وزر Manage languages… وصُغِّرت النافذة إلى 480px مع عنوانَي From/To عائمين، ومربع الناتج RTL تلقائياً مع زر RTL/LTR يخصّه وحده، واللغات والاتجاهات تُشتق من manifest الحزم بدل قائمة ثابتة، مع تحسين المحرك (إعادة استخدام كاش الانتباه المتصالب وحد 8 خيوط وتحميل خارج خيط الواجهة وتسخين مسبق) ولقطتي `translation` و`settings-translation` وS-164 وT-46 المحدّث. وقبلها في اليوم نفسه — **تبسيط العجلة السريعة**: حُذفت التسميات من تحت الأيقونات فبقيت الأيقونات وحدها في منتصف البتلات مع حشوة متوازنة (بلاطة `36×36` بحشوة `8` وحجم متكيّف)، واسم الأداة يظهر في كبسولة المنتصف عند التأشير، مع لقطتي `quick-wheel` و`quick-wheel-hover` وS-163 وT-47. وقبلها — **المراحل 9–11: الترجمة دون إنترنت** بالخيار A (محرك ONNX Runtime محلي في التطبيق بلا أي نماذج مسبقة، وحزم لغة OPUS-MT/MarianMT int8 تُنزَّل عند الطلب من Hugging Face وتُتحقق ببصمة SHA-256/git-blob-SHA1 وتُخزَّن في `%LOCALAPPDATA%\Adawat\Translation\Models`، و7 لغات و11 اتجاهاً، و`ITranslationProvider`/`TranslationService` كواجهة موحدة، ونافذة Translate بصفحة Settings ← Translation، وترجمة الشاشة فوق لقطة OCR، وأدوات Translate/Screen Translation في العجلة السريعة وTray، مع بناء ناجح وتحقق فعلي en→ar وإدارة حزم محلياً وتحديث S-157…S-162 وT-46؛ لا مزود Online في المنتج). وقبلها 2026-12-16 — **Smart Focus** باختيار حساس أساسي ومفتاح تدوير اختياري (الأساسي أولاً، ويثبت وحده عند تعطيله، والراجع لأول مفعّل عند تعطيله)، و**تمرير أفقي لمستطيل الحساسات** وحده في Unified Dock وGlyph Pills عند ضيق الشريط مع شريط رفيع 3px ودعم العجلة والسحب وبقاء الشبكة والموسيقى خارج المنفذ، و**تنبيهات العتبات** في صفحة Settings ← Alerts (حرارة CPU/GPU، حمل CPU/GPU، ذاكرة مستخدمة/حرة، تخزين مستخدم/حر، FPS منخفض) عبر بطاقة علوية غير مفعِّلة بلغة Hud بطابور وتهدئة وهامش وتجاهل القراءات المفقودة وزر Test alert، مع بناء ناجح ولقطات وتحديث S-154…S-156 وT-42/T-43. وقبلها في اليوم نفسه — حساس قراءة/كتابة القرص الخامس (اختيار قرص واحد أو مجموع كل الأقراص في Settings، وعرض بالميجابايت في الشريط واللوحة مع تلميح السعات وتنبيه الامتلاء)، ودعم ملء الشاشة صار دائماً وشاملاً لكل الألعاب والبرامج عبر طبقة `DXMAXIMIZEDWINDOWEDMODE` التلقائية مع إزالة آمنة، بعد حذف خيار GTA V، مع بناء ناجح وتحقق حي لعدّادات PDH وتحديث S-152…S-153 وT-40/T-41. وقبلها 2026-12-15 — تسريع زر مساعد الحساسات (تفعيل/تعطيل غير حاجز)، وإضافة خليتي **Network** و**Music** إلى النافذة العائمة بسجل `OverlayWidgets` توسعي، وحارس `ForceTopmost` يثبّتها فوق الألعاب ذات النافذة، مع بناء ناجح وتحديث الاختبارات S-144…S-147. وقبلها في اليوم نفسه — ثلاثة تخطيطات لشريط المهام: **Unified Dock** (الافتراضي والموصى به) و**Glyph Pills** و**Smart Focus Slot** مع منتقي Layout في Settings ← Taskbar، ولوحة تركيز عائمة 2×2، وقياس دقيق لطي `⋯`. قبلها في اليوم نفسه: إصلاحات مساعد الحساسات وشريطه: مطابقة FPS باسم التطبيق الأمامي، صفحة Settings ← Taskbar مستقلة، وتثبيت الشريط على جهة الصينية عند إخفاء NetBalancer، إضافة إلى خيارات قراءة الذاكرة وحرارة CPU/GPU وFPS عبر مساعد مرتفع الصلاحية (بانتظار موافقة المدير والتحقق)، وتلوين شريط المهام فوراً مع الثيم، وشريط وحدات ومشغّل موسيقى. وقبلها 2026-12-12 — إصلاح التبديل البطيء بين وضع أيقونة الصينية ووضع القياس (بقاء نافذة المراقب وإزالة/إعادة الأيقونة بلا استثناء)، وتسريع العيّنات إلى 500ms، وتثبيت حجز الحيز، وتشغيل تبديل العجلات بخطّاف فأرة منخفض المستوى، وتكبير كبسولات Shift/Ctrl/Alt؛ بانتظار نشر المستخدم. قبلها 2026-12-04 — مراقب السرعة داخل شريط المهام (نافذة طفل، إعداد، إيماءات، وتبديل العجلات بعجلة الفأرة)، وتسمية نوافذ Float، وإصلاح قوائم السياق (عرض/قصّ/إغلاق بالنقر خارجها). وقبلها: 2026-12-03 — اكتملت المرحلة 8 (مراقبة الشبكة) وقارئ النصوص الافتراضي في العارض؛ بانتظار تشغيل المستخدم للنسخة المنشورة. وقبلها: 2026-11-26 — المرحلة 2 اعتُمدت (Paper & Ink وGraphite Pro)، والمرحلة 3 نُفِّذت بمراجعة ساكنة مع دفعتَي إصلاحات، والمرحلة 4 أُعيد تعريفها إلى «عارض نصوص منسّق أصلي» ثم أُكملت بالدفعات A–E (تجميد اللقطة، استعادة النوافذ، العارض بتبويبات، PDF بحد 256MB، وقارئ LaTeX موسّع)؛ وتلاها تحديث 2026-11-26 لتمرير PDF الأسرع، زر Open واحد، وطبقة نص/بحث PDF، ثم تثبيت الإغلاق التلقائي حول حوارات الحفظ وتكافؤ أزرار حوار الحافظة، وتأكيد الحذف بخياريه المستقلين في الإعدادات، وإصلاح حذف عنصر الحافظة بعد التأكيد — كل ذلك بانتظار بناء واختبار المستخدم.
> المرجع: `Docs/PROJECT_AUDIT.md` للتفاصيل، و`Docs/DEVELOPMENT_ROADMAP.md` لترتيب المراحل.

---

## 1. الحالة العامة

| البند | القيمة |
|---|---|
| المرحلة الحالية | **المرحلة 4 — عارض النصوص المنسّق/PDF (نُفِّذت، مراجعة ساكنة + تحديث 2026-11-26، بانتظار بناء واختبار المستخدم)** |
| المرحلة النشطة التالية | المرحلة 5 (بعد تحقق المستخدم من الثيمين والعارض) |
| آخر التزام كودي | `c8190e0 add drag ordering, reorder settings tabs, fix restore defaults, remove network chevron` |
| تعديلات الكود في هذه المرحلة | `Theme.cs`, `UI.cs`, `Settings.cs`, `SettingsWindow.cs`, `Native.cs`, `Program.cs`, `Snapshots.cs`, `MarkdownViewer.cs`, `Documents/*` + نوافذ العجلة/HUD/Float/الحافظة/المفكرة/QR/اللقطة/التعليقات |
| حالة البناء/التشغيل | بناء Release ناجح 2026-12-18 (0 أخطاء، `NU1900` و`Hud.Style` فقط)؛ التشغيل والنشر عند المستخدم |

### إحصاء المتطلبات

| الحالة | العدد |
|---|---|
| `COMPLETED` | 4 |
| `IMPLEMENTED` (بانتظار اختبار المستخدم) | 16 |
| `CANCELLED` (بقرار المستخدم) | 2 |
| `PARTIALLY IMPLEMENTED` | 8 |
| `BUGGY` | 2 |
| `NOT IMPLEMENTED` | 1 |
| `NEEDS USER RUNTIME TEST` | 4 |
| `NEEDS CODE INVESTIGATION` | 0 |
| `DEFERRED` | 1 |
| **الإجمالي** | **38** |

> `COMPLETED` يعني متطلباً نُفِّذ وتحقق منه المستخدم؛ بقية المتطلبات إضافات/إصلاحات فوق تطبيق قائم. الميزات القائمة نفسها (التحويلات، العجلة، Float، OCR) تعمل تاريخياً لكنها خارج نطاق هذه القائمة.

---

## 2. جدول المتطلبات

| المعرف | المتطلب                        | الحالة                    | المرحلة                       | ملاحظة مختصرة                                           |
| ------ | ------------------------------ | ------------------------- | ----------------------------- | ------------------------------------------------------- |
| A-01   | ترجمة النصوص المحددة           | `IMPLEMENTED`             | 9                             | `ITranslationProvider`/`TranslationService` + ONNX محلي دون إنترنت |
| A-02   | ترجمة محتوى الشاشة             | `IMPLEMENTED`             | 10                            | `ScreenTranslateOverlayWindow` فوق OCR مع ترجمة دفعية وRTL/LTR + `LiveTranslateBoxWindow` صندوق حي عائم دون إنترنت |
| A-03   | نافذة الترجمة                  | `IMPLEMENTED`             | 9                             | `TranslationWindow` + Settings ← Translation           |
| A-04   | وميض فتح العجلة                | `COMPLETED`               | 1                             | تحقق المستخدم 2026-11-17                                |
| B-01   | Network Monitor                | `NEEDS USER RUNTIME TEST` | 8                             | عيّنات `GetIfEntry2` كل 3 ثوانٍ (كل 500ms مع المراقب) + نافذة حية + مراقب شريط المهام |
| B-02   | الاستهلاك التراكمي             | `NEEDS USER RUNTIME TEST` | 8                             | إجماليات يومية/أسبوعية/شهرية في `network.json`          |
| B-03   | إعداد Network Adapter          | `NEEDS USER RUNTIME TEST` | 8                             | اختيار المحول من النافذة والإعدادات؛ فارغ = Automatic   |
| C-01   | معاينة الحافظة                 | `BUGGY`                   | 5                             | النقر ينسخ بدلاً من المعاينة                            |
| C-02   | Context Menu للمفكرة + العنوان | `BUGGY`                   | 5                             | العنوان أُصلح بـ`FieldRow`؛ قائمة السياق ما زالت مطلوبة |
| C-03   | إرسال Bluetooth                | `DEFERRED`                | —                             | أُجّل بقرار المستخدم وأُخرج من الخطة الحالية            |
| D-01   | خطأ Window Is Closing          | `COMPLETED`               | 1                             | تحقق المستخدم 2026-11-17                                |
| D-02   | منع أخطاء الإغلاق المتكررة     | `COMPLETED`               | 1                             | تحقق المستخدم 2026-11-17                                |
| E-01   | التحميل التدريجي               | `NOT IMPLEMENTED`         | 5                             | أول 20 + Load More                                      |
| F-01   | Document Viewer مشترك          | `IMPLEMENTED`             | 4                             | معاينة بسيطة للحافظة/المفكرة + عارض `DocumentViewer` بتبويبات وقارئ شرائح افتراضي — بانتظار الاختبار |
| F-02   | صيغ الملفات المدعومة           | `IMPLEMENTED`             | 4                             | md/txt/html/rtf/docx/doc/odt/epub + tex/latex + pdf (صفحات) |
| F-03   | إمكانات Markdown               | `IMPLEMENTED`             | 4                             | GFM عبر Markdig AST                                      |
| F-04   | LaTeX والمعادلات               | `IMPLEMENTED`             | 4                             | `TexFlow` أشمل + `MathText` إلى Unicode                  |
| F-05   | عارض PDF                       | `IMPLEMENTED`             | 4 (دفعة D+تحديث 2026-11-26)   | صفحات صور عند الطلب + حد ذاكرة 256MB + طبقة نص/بحث/تحديد لملفات PDF النصية |
| F-06   | المحتوى المضمن                 | `IMPLEMENTED`             | 4                             | صور محلية داخل مجلد المستند فقط                          |
| F-07   | العرض المتقدم                  | `CANCELLED`               | —                             | Mermaid/Highlight/Copy Code ملغاة                       |
| F-08   | البنية التقنية المقترحة        | `CANCELLED`               | —                             | لا WebView2؛ WPF أصلي                                    |
| F-09   | قيود القراءة فقط               | `IMPLEMENTED`             | 4                             | تكبير/RTL/نسخ/تصدير؛ لا تحرير؛ العارض لا يمسّ الأصل     |
| F-10   | فتح الملفات من العجلة          | `IMPLEMENTED`             | 4 (دفعة C)                    | `action.open` + عجلتا Alt وCtrl+Space                   |
| F-11   | الأمان والأداء                 | `IMPLEMENTED`             | 4                             | لا JS ولا شبكة؛ مسارات مقيّدة                            |
| F-12   | الثيمات                        | `PARTIALLY IMPLEMENTED`   | 3 ثم 4                        | Light/Dark للثيمين المعتمدين؛ لا System mode            |
| G-01   | خمسة تصاميم                    | `PARTIALLY IMPLEMENTED`   | 2                             | عرض تفاعلي جاهز في `Docs/design-preview`                |
| G-02   | اختيار التصميم                 | `COMPLETED`               | 2                             | اعتُمد Paper & Ink وGraphite Pro                        |
| G-03   | تطبيق Design System            | `PARTIALLY IMPLEMENTED`   | 3 (أساس) ثم 12 (كامل)         | رموز الثيم والأنماط الضمنية مطبقة                       |
| H-01   | طول نافذة الإعدادات            | `NEEDS USER RUNTIME TEST` | 5 (نُفِّذ ضمن دفعة المرحلة 3) | تقسيم أفقي بتبويبات وتمرير؛ بانتظار تحقق المستخدم       |
| H-02   | دمج إعدادات الميزات            | `PARTIALLY IMPLEMENTED`   | 3، 5، 8، 9، 11، 12            | الثيم ووضعه والشبكة والمراقب والترجمة مضافة؛ صفحة الحافظة/المفكرة (المرحلة 5) ناقصة |
| I-01   | بنية محرك الترجمة              | `IMPLEMENTED`             | 9                             | `ITranslationProvider` + `TranslationService` + ذاكرة مؤقتة |
| I-02   | إدارة حزم الترجمة              | `IMPLEMENTED`             | 11                            | تنزيل عند الطلب/استئناف/تحقق SHA-256/حذف على الخيار A |
| I-03   | التقنيات المرشحة               | `IMPLEMENTED`             | 11                            | OPUS-MT/MarianMT int8 ONNX + ONNX Runtime 1.20.1 + tokenizer داخلي |
| I-04   | فصل محرك الترجمة               | `IMPLEMENTED`             | 9                             | الواجهة لا تعتمد على ONNX؛ لا مزود Online بقرار الخيار A |
| R-01   | جودة الكود                     | `PARTIALLY IMPLEMENTED`   | مستمر + 12                    | تقليل التكرار                                           |
| R-02   | إعادة استخدام المكونات         | `PARTIALLY IMPLEMENTED`   | مستمر + 12                    | مكونات مشتركة جديدة                                     |
| R-03   | تنظيم المجلدات                 | `PARTIALLY IMPLEMENTED`   | 12                            | قرار مطلوب                                              |
| R-04   | إعادة الهيكلة التدريجية        | `PARTIALLY IMPLEMENTED`   | مستمر                         | قاعدة إلزامية لكل مرحلة                                 |

---

## 3. حالة كل مرحلة

| المرحلة | الحالة | ملاحظة |
|---|---|---|
| 0 — التدقيق | ✅ مكتملة | بانتظار الموافقة |
| 1 — استقرار النوافذ والعجلة | ✅ مكتملة ومتحققة | D-01/D-02/A-04 (تحقق المستخدم 2026-11-17) |
| 2 — التصاميم الخمسة | ✅ معتمدة | اعتُمد Paper & Ink وGraphite Pro (2026-11-18) |
| 3 — أساس الثيم والتصميم | 🟡 نُفِّذت | G-03 أساس + F-12 أساس + إعداد الثيم — بانتظار بناء/اختبار المستخدم |
| 4 — عرض النصوص المنسّق (أصلي) | 🟡 نُفِّذت + دفعات A–E | F-01…F-06/F-09/F-10/F-11 — بانتظار بناء/اختبار المستخدم |
| 5 — الحافظة والمفكرة والإعدادات | ⏸ لم تبدأ | C-01/C-02/E-01/H-01 |
| 6 — LaTeX الكامل وPDF والعرض المتقدم | ⛔ جزئياً ملغاة | PDF نُفِّذ داخل العارض (دفعة D)؛ KaTeX/Mermaid/Highlight/WebView2 ملغاة |
| 7 — فتح المستندات من العجلة | ✅ نُفِّذت ضمن دفعة C | F-10 عبر `action.open` وعجلتي Alt وCtrl+Space |
| 8 — مراقبة الشبكة | 🟡 نُفِّذت | B-01/B-02/B-03 — بانتظار تشغيل المستخدم للنسخة المنشورة |
| 9 — الترجمة والنافذة | 🟡 نُفِّذت | I-01/I-04/A-01/A-03 دون إنترنت (الخيار A) — بانتظار تشغيل المستخدم |
| 10 — ترجمة الشاشة | 🟡 نُفِّذت | A-02 — بانتظار T-46 |
| 11 — الترجمة دون إنترنت | 🟡 نُفِّذت | I-02/I-03 بالخيار A: محرك في التطبيق ونماذج تُنزَّل عند الطلب |
| 12 — التكامل النهائي والتنظيف | ⏸ لم تبدأ | G-03 كامل + R-01…R-04 |

---

## 3.1 ما تم في المرحلة 1 (متحقق)

| الملف | التغيير |
|---|---|
| `WindowLifecycle.cs` (جديد) | تتبع `Closing/Closed`، `IsClosingOrClosed`، `CloseOnce`، `HideOnce`، `CanAutoClose`، `ActivateIfOpen` |
| `UI.cs` | `ToolWindow` يتتبع دورة الحياة، زر X وEscape يستخدمان `CloseOnce`، و`Present` لا يعيد العرض أثناء الإغلاق |
| `ClipboardWindow` / `NotepadWindow` / `QuickLauncherWindow` / `WelcomeWindow` / `SettingsWindow` | `Present` آمن، `Deactivated` محصّن، وإعادة الفتح بعد `Closed` |
| `QrResultWindow` / `ScreenshotPreviewWindow` | `CloseOnce` في الأزرار وEscape و`Deactivated` |
| `WheelWindow` / `QuickWheelWindow` | `EnsureHandle → Place → Draw → Show`، عرض واحد، وحماية `HideWheel` |
| `Floats` / `Hud` / `Runner` / `ToolWindows` | عدم لمس نافذة قيد الإغلاق، وعدم تحديث HUD بعد بدء خروج التطبيق |
| `Windows/CompressWindow` / `Windows/ImageWindows` | إعادة الفتح بعد `Closed` بدل الإغلاق ثم الفتح الفوري |

**نتيجة التحقق:** أكّد المستخدم نجاح المرحلة 1 بتاريخ 2026-11-17، واعتُمدت D-01/D-02/A-04 كمكتملة.

---

## 3.2 ما تم في المرحلة 2 (عرض التصاميم)

| الملف | المحتوى |
|---|---|
| `Docs/design-preview/index.html` | صفحة عرض واحدة، شريط علوي لتبديل التصاميم، Light/Dark، وكل الأسطح |
| `Docs/design-preview/preview.css` | رموز التصميم للخمسة (Light/Dark) + تخطيط متجاوب + حركة خفيفة |
| `Docs/design-preview/preview.js` | التبديل، الحفظ المحلي، عجلة SVG، QR، HUD، البحث، الاختصارات |

**التصاميم:** Fluent Calm، Paper & Ink، Soft Mint، Graphite Pro، Violet Studio.

**الأسطح المعروضة:** العجلة السريعة، العجلة المدمجة، HUD، الحافظة، المفكرة، الإعدادات، Float والقائمة، نتيجة QR، معاينة اللقطة، عناصر التحكم، الألوان، الخطوط، الأيقونات، وأسطح مستقبلية (عارض الملفات، الترجمة، مراقبة الشبكة).

**ملاحظة:** اعتُمد الثيمان **Paper & Ink** و**Graphite Pro**، ونُفِّذا في المرحلة 3. بقيت بقية التصاميم في صفحة العرض كمرجع تصميمي فقط.

---

## 3.3 ما تم في المرحلة 3 (تنفيذ الثيمين)

| الملف | التغيير |
|---|---|
| `Theme.cs` | لوحات Paper/Graphite لكل وضع، فرش قابلة للتعديل، خطوط، أنصاف أقطار، `Apply`/`ApplyFromSettings` |
| `Settings.cs` | `AppTheme`، `AppThemeMode`، `Theme`، `ThemeMode` (الافتراضي Paper + Light) |
| `SettingsWindow.cs` | قسم Appearance، تبديل فوري، إعادة بناء الجسم/التذييل، تحديث النوافذ المفتوحة |
| `UI.cs` | أنماط ضمنية للعناصر القياسية، `InstallThemeResources`، `RefreshOpenWindows`، `ToolWindow.RefreshTheme` |
| `Native.cs` | `DarkTitleBar` |
| `Program.cs` / `Snapshots.cs` | تطبيق الثيم والأنماط قبل إنشاء النوافذ |
| العجلة/HUD/Float/الحافظة/المفكرة/Welcome/QR/اللقطة/TextOverlay/FloatDialogs/Markdown/QuickLauncher/PDF/الصوت/الفيديو/الصور/التعليقات | استبدال الأسطح والزوايا الثابتة برموز الثيم |
| `Docs/design-preview/preview.css` / `preview.js` | Graphite Pro بزوايا 6–20 px مع الحفاظ على ألوانه |

**حدود النطاق:** Paper & Ink لم يتغير بصرياً. لا System mode. لا تغيير على Bluetooth/C-03. لم يُنفَّذ Build/تشغيل/اختبار واجهة.

---

## 3.4 دفعة إصلاحات ما بعد البناء (2026-11-18)

| الملف | التغيير |
|---|---|
| `Theme.cs` | `Publish()` لتسجيل الفرش والخطوط كمصادر حيّة بعد كل `Apply` |
| `UI.cs` | تحويل الأنماط/القوالب إلى `DynamicResource`/`SetResourceReference`، سكرول بار موحّد بـXAML، توسيط النص في TextBox، `FieldRow`، خط ديناميكي |
| `SettingsWindow.cs` | نافذة 820 px بتقسيم أفقي وستة تبويبات + تمرير، تحديث فوري، وإزالة أسر `Func` الذي سبّب CS0165 |
| `QuickLauncherWindow.cs` | حقول ممتدة وأزرار Browse أسفل حقل الهدف |
| `NotepadWindow.cs` | عنوان المفكرة بـ`FieldRow` |
| `Wheel/WheelWindow.cs` / `QuickWheelWindow.cs` | عرض/خط تلقائي للعجلة مع حشوة والتفاف |
| `NotepadWindow.cs` / `ClipboardWindow.cs` / `Windows/QrWindow.cs` / `QrResultWindow.cs` | `VerticalContentAlignment=Top` للمحررات متعددة الأسطر |
| `Windows/MediaKit.cs` | حقل الزمن يحتفظ بارتفاع 24 عبر `MinHeight` محلي |
| `Docs/CHANGELOG.md` / `TEST_REPORT.md` | توثيق الدفعة والتحققات |

**السبب الجذري للتبديل غير الفوري:** تخزين فرش `Theme` داخل `Style`/`ControlTemplate` يجعل WPF يجمّدها (`Freezable`)، فمحاولة تعديل لونها عند تبديل الثيم ترمي «read-only state». الحل: الإشارة إليها بمفاتيح موارد ديناميكية بدل تخزين النسخة.

**السبب الجذري لتوسيط النص:** حامل النص في `TextBox` يتمدد لارتفاع الصندوق، فيبقى النص أعلى. الحل: مشغّل قالب يضبط `VerticalAlignment=Center` على `PART_ContentHost` عندما يكون `VerticalContentAlignment=Center`؛ المحررات متعددة الأسطر تختار `Top` صراحةً فلا تتوسّط.

**أنصاف الأقطار:** تتحدث فوراً للنوافذ التي يعاد بناؤها (Settings)، ولأي نافذة تُفتح بعد التبديل؛ النوافذ الأخرى المفتوحة تحتفظ بزواياها حتى إعادة الفتح. لا يلزم إعادة تشغيل التطبيق.

**حدود النطاق:** لا Build/تشغيل/اختبار واجهة. Paper & Ink لم يتغير بصرياً. لا تغيير على Bluetooth/C-03.

---

## 3.5 دفعة إصلاحات التبديل الحيّ والتباعد (2026-11-21)

| الملف | التغيير |
|---|---|
| `Theme.cs` | `Publish()` ينشر نسخاً مجمّدة من الفرش بدل الفرش الحيّة؛ `Set` يستبدل أي فرش مجمّد بدل رمي استثناء |
| `UI.cs` | هوامش `Row`/`FieldRow`، حشوة وهامش `Segmented`، وحشوة/ارتفاع `Button` |
| `SettingsWindow.cs` | تباعد عناصر التنقل وعناوين الأقسام |
| `ClipboardWindow.cs` | تباعد صف البحث والفلاتر والعدّاد وأزرار البطاقات |
| `Windows/VideoWindows.cs` / `ImageWindows.cs` / `AnnotateWindow.cs` | هوامش أزرار الصفوف المدمجة |

**السبب الجذري للتبديل:** `Application.Resources` يجمّد أي `Freezable` يُضاف إليه (`ResourceDictionary.SealValue`). كان `Theme.Publish()` يضع الفرش الحيّة نفسها في الموارد، فتُجمّد، ثم يرمي `Apply` عند محاولة تغيير لونها ويتوقف قبل `Publish`/`RefreshOpenWindows`. الحل: نشر نسخ مجمّدة فقط، وإبقاء الفرش الحيّة خارج الموارد.

**حدود النطاق:** لا Build/تشغيل/اختبار واجهة. لا تغيير على Bluetooth/C-03 أو دورة حياة Phase 1. Paper & Ink بقي بصرياً كما في العرض.

---

## 3.6 دفعة إصلاحات القوائم والزوايا الحيّة (2026-11-22)

| الملف | التغيير |
|---|---|
| `Theme.cs` | نشر `Theme.RadiusSmall/Medium/Large/Xl/Card/Control/Pill` في `Publish()` |
| `UI.cs` | `Menu()`/`MenuEntry()`، امتدادا `Radius` للـ`Border` والقالب، و`InvalidateTree` داخل `RefreshOpenWindows`، وتحويل 11 موضع زوايا |
| `Tray.cs` | فتح القائمة يدوياً بالزرين الأيسر والأيمن، إزالة `ContextMenu` من الأيقونة، وإعادة البناء عند `Theme.Changed` |
| `Floats.cs` / `Windows/PdfWindows.cs` | القوائم عبر المصنع الجديد، وزوايا حيّة |
| `ScreenCapture.cs` | تحديد شفاف (`Brushes.Transparent`) + زاوية شريط الأدوات |
| `Native.cs` | `RoundCorners(window, small)` وثوابت DWM (`ROUNDSMALL`/`ROUND`) |
| `ClipboardWindow`/`FloatDialogs`/`TextOverlayWindow`/`ScreenshotPreviewWindow`/`QrWindow`/`QrResultWindow`/`NotepadWindow`/`WelcomeWindow`/`MarkdownViewer`/`AnnotateWindow`/`QuickLauncherWindow`/`Hud`/`MediaKit`/`AudioWindows` | تحويل بقية مواضع `Theme.*Radius` إلى مراجع موارد، وإعادة رسم الزوايا اليدوية |

**السبب الجذري للقوائم:** كانت قائمة الشريط تُبنى مرة واحدة وتُسلَّم إلى `H.NotifyIcon`، وكان الزر الأيمن يمر عبر مساره الداخلي. صار البناء والفتح بيد التطبيق، مع مرجع مورد لكل نص وأيقونة، فأي تبديل لاحق للثيم يحدّث اللون في مكانه أو يعيد بناء القائمة.

**حدود النطاق:** لا Build/تشغيل/اختبار واجهة. لا تغيير على Bluetooth/C-03 أو دورة حياة Phase 1. زوايا إطار النافذة الخارجي تبقى تقريباً أصلياً من DWM (4px/8px) لأن DWM لا يدعم 4/18px.

---

## 3.7 المرحلة 4 — عارض النصوص المنسّق (2026-11-23)

> **قرار المستخدم (2026-11-22):** إلغاء «محرك عرض المستندات» (WebView2) وإلغاء «LaTeX وPDF والعرض المتقدم». المطلوب: أن تتعرف واجهة المعاينة الحالية على Markdown وLaTeX فتعرضهما منسّقين، وأن تقبل سحب ملف مدعوم وفتحه في نفس الواجهة.
>
> **تحديث 2026-11-25:** الجدول التالي يصف حالة 2026-11-23 قبل دفعات A–E. الآن `MarkdownViewer` معاينة بسيطة فقط، و`DocumentViewer` هو عارض التبويبات/السحب/Open، وPDF وLaTeX الموسّع في 3.8.

| الملف | التغيير |
|---|---|
| `Documents/FlowKit.cs` (جديد) | صفحة `FlowDocument` بفرش الثيم، كتل كود، خطوط فاصلة، روابط، ملاحظات، صور مع تقييد المسار بمجلد المستند |
| `Documents/MathText.cs` (جديد) | عزل `$…$`/`$$…$$`/`\(…\)`/`\[…\]` قبل Markdown، ثم رسم Unicode: رموز، كسور متراكبة، أسس/لواحق، جذور، خطوط، أنماط نصية |
| `Documents/MarkdownFlow.cs` (جديد) | Markdig AST ← `FlowDocument`: GFM كامل + `LooksLikeMarkdown` لكشف النص المنسّق |
| `Documents/DocFlow.cs` (جديد) | `Doc` (docx/doc/odt/rtf/html/epub) ← نفس المظهر |
| `MarkdownViewer.cs` | نافذة معاينة للقراءة فقط: `OpenPreview` و`OpenFile`، سحب وإفلات، تكبير، RTL/LTR، نسخ، تصدير نسخة، فتح ملف |
| `UI.cs` | `ToolWindow.Header` لتحديث عنوان النافذة عند تحميل ملف مسحوب |

**قرارات:** لا WebView2 ولا JavaScript ولا شبكة ولا تعقيم HTML (لا HTML يُنفَّذ). لا KaTeX: LaTeX يُحوَّل إلى Unicode تقريبياً. لا حزم NuGet جديدة؛ Markdig موجود مسبقاً.

**حدود معروفة:** LaTeX ليس تنضيداً حقيقياً؛ الأمر المجهول يبقى نصاً. الملفات الكبيرة قد تحتاج وقتاً داخل `FlowDocument`. `.doc` يعتمد على Word/COM وقد يفشل برسالة واضحة.

**حدود النطاق:** لا Build/تشغيل/اختبار واجهة. لا تغيير على Bluetooth/C-03 أو دورة حياة Phase 1.

---

## 3.8 دفعات المرحلة 4 النهائية A–E (2026-11-25)

> **الطلب:** تجميد الشاشة أثناء اللقطة، إصلاح استعادة النوافذ المصغّرة، فصل معاينة الحافظة/المفكرة عن عارض بعجلات متعدد التبويبات، دعم PDF داخل العارض بحد ذاكرة 256MB، وقارئ LaTeX أشمل — كله بلا محرك ويب ولا حزم جديدة.

| الملف | التغيير |
|---|---|
| `ScreenCapture.cs` | الدفعة A: صورة اللقطة المجمّدة أول عنصر خلف القناع، `Stretch.Fill` وجودة عالية وبلا تفاعل، وتُعاد مطابعتها عند تغيّر حجم النافذة |
| `WindowLifecycle.cs` | الدفعة B: `ActivateIfOpen` يعيد المصغّرة، و`BringToFront` يعرض المخفية/يعيد المصغّرة/يركّز |
| `UI.cs` | الدفعة B: `ToolWindow.Present` يستخدم `BringToFront` بدل `Activate` وحده |
| `NotepadWindow.cs` / `MarkdownViewer.cs` | `ShowInTaskbar = false` للمعاينة فقط؛ محرر الملاحظة صار مثل حوار تعديل الحافظة (`Owner` بلا `ShowInTaskbar = false`) بعد أن ثبت أن الفرق الوحيد هو ما يمنع إصلاح التصغير في المفكرة |
| `UI.cs` | متابعة 2026-11-26: `ToolWindow` يفصل المالك على مستوى Win32 في `Closing` (`SetWindowLongPtr` + `GWL_HWNDPARENT = 0`) لأن `Owner = null` يعيد أبوة نوافذ `ShowInTaskbar = false` إلى نافذة WPF المخفية؛ ويخفي النافذة قبل الفصل تفادي وميض زر شريط المهام، ويستعيد سلسلة المالكين كشبكة أمان |
| `WindowLifecycle.cs` / `Native.cs` | متابعة 2026-11-26: `Native.DetachOwner` و`Native.ShowWindow`، و`WindowLifecycle.KeepRestored` يعيد قائمتي المفكرة والحافظة إلى `Normal` إن صغّرهما النظام كأثر جانبي |
| `ClipboardWindow.cs` / `NotepadWindow.cs` | متابعة 2026-11-26: `Highlight` يمر على كل البطاقات فيزيل تضليل البطاقة السابقة فوراً بعد `RefreshList`، بدل الاعتماد على مرجع بطاقة قد يصبح قديماً |
| `WindowLifecycle.cs` | متابعة 2026-11-26: `HoldAutoClose` يمنع إغلاق القوائم أثناء حوار حفظ ملف أصلي (`SaveFileDialog`) عبر عدّاد على خاصية مرفقة يفحصه `CanAutoClose`، ويُطبَّق حول `ShowDialog` فقط |
| `ClipboardWindow.cs` | متابعة 2026-11-26: حوار `Edit Clipboard Entry` يضيف `Copy` و`Export...` مثل حوار المفكرة؛ `ExportText` يصدّر النص إلى `.md`/`.txt`؛ قائمة السياق النصية تضيف `Export...`؛ حفظ الصورة وتصدير النص يعلّقان الإغلاق التلقائي حول حوار الحفظ؛ واتساع حوار التعديل صار 620 مثل حوار المفكرة ليتسع للأزرار الستة |
| `NotepadWindow.cs` / `MarkdownViewer.cs` | متابعة 2026-11-26: تصدير الملاحظة وتصدير المعاينة يعلّقان الإغلاق التلقائي حول `SaveFileDialog` فلا تُغلق القائمة أثناء الحفظ |
| `ConfirmDialog.cs` (جديد) | متابعة 2026-11-26: `ConfirmDialog.Ask` حوار تأكيد مملوك ومودال (Cancel/Delete، و`Escape` إلغاء)، ويعيد `false` إلا عند الضغط على زر التأكيد، ويعلّق الإغلاق التلقائي للقائمة أثناء عرضه |
| `Settings.cs` / `SettingsWindow.cs` | متابعة 2026-11-26: خياران جديدان `ConfirmClipboardDelete` و`ConfirmNoteDelete` افتراضهما `true`، يظهران في تبويب General قسم Deleting، ويشملهما Restore Defaults |
| `ClipboardWindow.cs` / `NotepadWindow.cs` | متابعة 2026-11-26: حذف العنصر وClear History في الحافظة وحذف الملاحظة يسألان عبر `ConfirmDialog` عندما يكون الخيار المقابل مفعّلاً، وإلا يُحذف مباشرة. وفي الحافظة تُعاد قراءة `entries` بعد الحوار ويُزال العنصر بالمعرّف قبل حذف ملف الصورة، ثم `Save` و`RefreshList`، لأن `Activated` يعيد تحميل القائمة بعد إغلاق الحوار |
| `UI.cs` | متابعة 2026-11-27: هامش 8px يسار سهم `ComboBox` في القالب المشترك، فانفصل النص عن السهم في كل القوائم المنسدلة ومنها الإعدادات |
| `NotepadWindow.cs` / `ClipboardWindow.cs` | متابعة 2026-11-27: حوارا الإضافة يعرضان `Cancel`/`RTL / LTR`/`Import...`/`Preview...` وزر `Add` فقط (حوار الحافظة بعرض 620)، وبقي `Copy`/`Export` في حوارَي التعديل؛ `Import...` يقرأ `.txt`/`.md` ويستبدل المحتوى ويعلّق الإغلاق التلقائي حول المنتقي؛ وأُضيف تنقّل `Up/Down` بين البطاقات الظاهرة بلا التفاف مع `BringIntoView`، و`Enter` يفتح المحدد (تعديل/تفاصيل/معاينة صورة) مع ترك Enter للأزرار |
| `Documents/DocumentViewer.cs` (جديد) | الدفعة C: نافذة 980×720 قابلة للتحجيم، تبويبات أعلى، Open، سحب وإفلات، تبويب لكل ملف، إغلاق تبويب، `Ctrl+W/Tab/O`، وحفظ الحالة عند الإغلاق. متابعة 2026-11-26: إزالة Export، بحث موحد لـPDF وFlowDocument، وتمرير FlowDocument أكثر سلاسة. |
| `Documents/PreviewTabsStore.cs` (جديد) | حفظ المسارات والترتيب والنشط ونسبة التمرير والتكبير في `preview-tabs.json` (20 تبويباً)، وتجاهل المفقود |
| `MarkdownViewer.cs` | الدفعة C: عاد معاينة بسيطة فقط للحافظة/المفكرة؛ بلا Open أو سحب ملفات أخرى، مع التكبير/RTL/النسخ/التصدير. متابعة 2026-11-26: يستخدم كمعاينة مؤقتة من قوائم الحافظة/المفكرة («Open in viewer») دون إضافة تبويب دائم في `DocumentViewer`؛ أُضيف له شريط بحث (`Ctrl+F/F3/Enter/Shift+Enter/Escape`) وتمرير أكثر سلاسة عبر `PreviewMouseWheel`، وكشف LaTeX (`TexFlow.LooksLikeLatex`) وHTML (`HtmlReader`+`DocFlow`) قبل Markdown/النص العادي. |
| `Adawat.Core/Catalog.cs` / `FileKind.cs` | `action.open` لكل ملف قابل للعرض، و`Viewable` = المستندات + `pdf` + `tex/latex` |
| `Windows/Catalog.cs` / `Wheel/QuickWheelWindow.cs` / `SettingsWindow.cs` / `Settings.cs` | تسجيل `documents`، وإضافته إلى عجلة Ctrl+Space وقائمة أدوات العجلة، وترحيل `QuickToolsVersion` |
| `Adawat.Core/Pdf/PdfOps.cs` | `PageSizes` و`RenderPagePng` |
| `Documents/PdfView.cs` (جديد) | الدفعة D: مكان لكل صفحة، رسم الصفحات الظاهرة عند الطلب (6 لكل مسح)، فتح/إغلاق الملف لكل صفحة، LRU بحد 256MB، تكبير 40–250%، نسبة تمرير محفوظة. وبعد الدفعة E: `PageCount/CurrentPage/GoToPage`، حدث `PageChanged`، و`FitWidthZoom/FitPageZoom` |
| `Documents/DocumentViewer.cs` | الدفعة D: تبويب PDF، تكبير/تمرير خاصان به، تفريغ ذاكرة تبويبات PDF غير النشطة، تعطيل النسخ/التصدير له. وبعد الدفعة E: شريط «Page» مع `Ctrl+G`، زرّا Fit/Page، مفاتيح PageUp/PageDown/Home/End، زر Open in app، ورسالة واضحة لملف PDF المحمي |
| `Documents/TexFlow.cs` (جديد) | الدفعة E: قارئ LaTeX موسّع (أقسام، قوائم، اقتباسات، كود، جداول، صور، روابط، حواشٍ، نظريات، تنسيق، رموز، رياضيات عبر `MathText`) |
| `Documents/MathText.cs` | إصلاح `\\[2mm]`، وحماية `$` داخل النص الحرفي |
| `NotepadWindow.cs` / `ClipboardWindow.cs` | متابعة 2026-11-27: تحميل النص الطويل على دفعات 5000 حرف (أول دفعة فوراً ثم دفعة عند كل وصول إلى أسفل المربع عبر `AppendNextChunk` + `ScrollChanged` + مؤقت 120ms)، مع `IsUndoEnabled = false` أثناء التحميل، و`CurrentContent`/`CurrentText` تُعيد النص كاملاً للحفظ/النسخ/التصدير/المعاينة، و`FlushPending` عند التحرير قبل اكتمال التحميل، وتصفير الحالة عند الاستيراد. البحث في قائمتي الملاحظات والحافظة على النص كامل. |
| `Documents/FlowKit.cs` / `MarkdownFlow.cs` / `DocFlow.cs` / `MarkdownViewer.cs` / `DocumentViewer.cs` | متابعة 2026-11-27: `IsOptimalParagraphEnabled = false` في `NewDocument` (تخطيط 1075 فقرة من ~3.7s إلى ~0.2s)، وبناء غير متزامن `FromMarkdownAsync`/`FromPlainAsync`/`FromDocAsync` مع `yieldForUi`، ومعاينة تبني بعد الظهور بشريط تقدم، و`KeepViews = 6` في العارض |

**قرارات:** معاينة الحافظة/المفكرة تبقى بسيطة بلا Open أو سحب ملفات أخرى؛ العارض متعدد التبويبات هو وحده الذي يقبل Open والسحب. التبويبات تُحفظ ولا تُمحى عند الإغلاق. PDF صور صفحات بلا تحديد نص، وذاكرة LRU 256MB لكل تبويب PDF نشط فقط. LaTeX ليس تنضيداً حقيقياً؛ الأمر المجهول يبقى بنص وسيطه.

**حدود معروفة:** لا Build/تشغيل/اختبار واجهة. لا WebView2 ولا حزم جديدة. التكبير في PDF يعيد الرسم من الملف عند الحاجة، وقد يظهر فراغ قصير أثناء التمرير السريع. تحديد/بحث PDF يعتمد على النص المستخرج من PdfPig؛ ملفات PDF الممسوحة ضوئياً بلا نص لن تدعم التحديد/البحث حتى إضافة OCR. الملفات الضخمة قد تحتاج وقتاً داخل `FlowDocument`؛ محررا الملاحظة والحافظة يعرضان النص على دفعات 5000 حرف بدل تحميله كاملاً في تمريرة واحدة. `.doc` يعتمد على Word/COM.

**حدود النطاق:** لا تغيير على Bluetooth/C-03 أو دورة حياة Phase 1.

---

## 3.9 تسمية Float وقوائم السياق (2026-12-04)

> **الطلب:** إمكانية تسمية نافذة Float التي تظهر بـ`Ctrl+Shift+Space` من أعلى النافذة، وإصلاح صغر قائمة السياق واقتصاص النص، وإغلاقها عند النقر خارجها.

| الملف | التغيير |
|---|---|
| `Floats.cs` | رأس Float صار اسماً قابلاً للتحرير: زر قلم بجانب الاسم، تحرير مباشر في المكان، `Enter`/فقدان التركيز يحفظ و`Escape` يلغي، والاسم يظهر في العنوان ويُضبط كـ`Title` للنافذة |
| `UI.cs` | `UI.Menu()`: عرض أدنى 220px وسقف ارتفاع/عرض حسب الشاشة، `StaysOpen = false` للإغلاق خارج القائمة، وخط 13px. قالب `ContextMenu` صار يلفّ `ItemsPresenter` في `ScrollViewer` رأسي، وقالب `MenuItem` بحشوة 10×6 ومسافة أيقونة 7px |
| `Snapshots.cs` | بقيت حالات لقطات `settings-network` و`network` من دفعة الشبكة؛ أُزيلت أدوات القياس المؤقتة |

**حدود معروفة:** اسم Float يبقى طوال فتح النافذة فقط لأن نوافذ Float نفسها غير محفوظة بين الجلسات. لا تغيير على Bluetooth/C-03 أو دورة حياة Phase 1.

---

## 3.10 مراقب السرعة داخل شريط المهام (2026-12-04)

> **الطلب:** مراقب مثل NetBalancer داخل شريط مهام Windows نفسه لا نافذة عائمة فوقه: سطران للرفع والتنزيل، نقطة أكبر بلون الثيم مع فراغ واضح، فتح نافذة الشبكة بالنقر، قائمة كاملة بالزر الأيمن، Quick Wheel بالسحب للأعلى، عجلة الملفات بالإفلات، تبديل العجلات بعجلة الفأرة أو بأزرار مفاتيح فوقها، حجز حيز فعلي في الشريط، ودمج أيقونة الصينية بحيث يحل المراقب محلها أثناء ظهوره.

| الملف | التغيير |
|---|---|
| `TaskbarMonitor.cs` (جديد) | نافذة WPF طفل لـ`Shell_TrayWnd` بالعرض 104 نقاط وارتفاع الشريط، تُبنى وتُعاد بعد تغيّر الشريط/Explorer. سطران بنقطة 10 نقاط وسهمَي رفع/تنزيل، إيماءات النقر وزر الفأرة الأيمن والسحب للأعلى والإفلات. يحجز حيزه بتقليص عرض `MSTaskSwWClass` ويعيد العرض عند الإخفاء. عند Hide يُخفى الطفل بـ`ShowWindow` بدل هدمه، فيعود فوراً عند Show بلا إعادة بناء WPF. يستخدم القائمة المشتركة مع أيقونة الصينية |
| `Tray.cs` | `SetMonitorMode` يزيل أيقونة `TaskbarIcon` بـ`TryRemove` ويعيدها بـ`ForceCreate` بدل `Visibility` (الذي كان يرمي `UpdateState failed.` ويقطع التحديث)، ويُفرض ذلك في كل Refresh، و`AppMenu` قائمة واحدة كاملة للمراقب والأيقونة فيها Hide/Show Taskbar Monitor |
| `Native.cs` | `FindWindowEx`، `GetWindowRect`/`GetClientRect`، `SetWindowPos`، `GetDpiForWindow`، ثوابت `WS_CHILD`/`WS_CLIPSIBLINGS`/`WS_EX_LAYOUTRTL` و`SWP_NOZORDER`، لدعم شريط RTL وقياس DPI وحجز الحيز |
| `Settings.cs` | `ShowTaskbarMonitor` (افتراضياً مغلق) و`LastWheelMode` (افتراضياً Tools) |
| `SettingsWindow.cs` | خيار «Show upload and download speeds inside the taskbar» في تبويب Network، ويشمله Restore Defaults |
| `NetworkUsage.cs` | `SetFastSampling`: عيّنة كل 500ms أثناء ظهور المراقب، وعودة إلى 3 ثوانٍ عند إخفائه |
| `WheelWindow.cs` | تبديل Convert/Tools/Actions بعجلة الفأرة مع `2/3` في المركز وحفظ مؤجّل للوضع، و`WheelTurned` بتجميع دلتا العجلة، و`ShowFiles` لعجلة الملفات المُسقطة بعد الإفلات مع بقائها للنقر وتنشيطها لاستقبال العجلة، و`EndDrag` لعدم إغلاقها مع نهاية السحب. وفوق العجلة كبسولات Shift/Ctrl/Alt أكبر (خط 11.5، حشوة 10×5) تُبرز الوضع النشط ويبدّل التمرير فوقها أثناء سحب الملف العجلة دون لوحة مفاتيح |
| `DragMonitor.cs` | خطّاف الفأرة المنخفض يلتقط `WM_MOUSEWHEEL` طالما عجلة Adawat ظاهرة ويُمرر الدلتا إلى `WheelWindow.WheelTurned`، فيعمل تبديل الأوضاع أثناء سحب Shell حيث لا تصل الرسائل إلى نافذتنا |
| `QuickWheelWindow.cs` | `ShowAt` لفتح عجلة Ctrl+Space برمجياً عند نقطة الشاشة |
| `Program.cs` | `SharedWheel`، ربط المراقب، ربط `WheelTurned`، حفظ آخر وضع للعجلة عند فتحها باختصار، وتنظيف عند الخروج بلا إعادة أيقونة الصينية |
| `UI.cs` | `MenuEntry` يعرض العنوان في `TextBlock` بلا قصّ تلقائي، فلا تُنهي القوائم الطويلة عناوينها بنقاط حذف |
| `Snapshots.cs` | لقطة `taskbar`، ولقطة `--snapshot-menu` للقائمة المشتركة، وأداة `--snapshot-taskbar-live` لالتقاط الشريط أثناء تركيب المراقب |

**التحقق:** نجح `dotnet build -c Release` في 2026-12-12 (بقيت `NU1900` و`Hud.Style` فقط). رُسمت لقطة العجلة بكبسولات أكبر ولقطة القائمة المشتركة كاملة. رُكّب طفل حقيقي داخل الشريط فظهر عند 549–679 بجوار NetBalancer، وتقلّصت أزرار `MSTaskSwWClass` إلى 687–1328 وثبتت 9 ثوانٍ ثم عادت 551–1328 بعد الإخفاء. قِيست العيّنات السريعة فعلياً: تغيّرت القراءات كل ~500ms أثناء حركة الشبكة، واستُعيد `network.json` الأصلي بعد الاختبار. اختُبر مسار `TryRemove`/`ForceCreate` لأيقونة H.NotifyIcon منفصلاً فنجح بلا `UpdateState failed.`. دمج الأيقونة وكل التفاعلات اليدوية (النقر/القائمة/السحب/الإفلات/التبديل السريع) لم تُجرَّب بعد على نسخة منشورة.

**حدود معروفة:** ليس Deskband COM ولا يحجز شريطاً رسمياً؛ يحجز حيزه بضبط عرض `MSTaskSwWClass`، وقد يعيد Explorer تخطيط الشريط فيعيد العرض مؤقتاً حتى دورة التحديث التالية (ثانية واحدة). يدعم الشريط الأساسي فقط (شاشة واحدة حالياً). ألوانه من ثيم Adawat لا من ثيم شريط Windows. لا تغيير على Bluetooth/C-03 أو دورة حياة Phase 1.

---

## 3.11 شريط الوحدات ومشغّل الموسيقى (2026-12-13)

> **الطلب:** توسيع المراقب إلى شريط وحدات داخل شريط المهام (شبكة، موسيقى، CPU، GPU، RAM، FPS)، لكل وحدة مفتاح إظهار مستقل، وإبقاء النقطة وحدها عند إخفاء الكل، وحذف أيقونة صينية النظام نهائياً، وإضافة نافذة موسيقى كاملة بقوائم انتظار متعددة وسحب وإفلات وأزرار نقل سريع في الشريط. ثم: إعادة تسمية القوائم، تصغير النافذة، إظهار غلاف الأغنية إن وُجد، وتشغيل الفيديو كصوت فقط بمعاملة الموسيقى.

| الملف | التغيير |
|---|---|
| `TaskbarMonitor.cs` | حاوية وحدات أفقية داخل نافذة `Shell_TrayWnd` الطفلة: نقطة + كبسولات الشبكة/الموسيقى/CPU/RAM/GPU/FPS + كبسولة `⋯` للوحدات المطوية. قياس وعرض ديناميكيان، سقف 30% من الشريط، حجز الحيز نفسه، نسخة عائمة احتياطية عند غياب Explorer، ونقل كل مسارات أيقونة الصينية إلى القائمة المشتركة |
| `MusicLibrary.cs` (جديد، Core) | قوائم انتظار متعددة ومحفوظة في `music.json`: الأسماء، ترتيب المقاطع والقوائم، القائمة/المقطع النشطان، الصوت، العشوائي والتكرار. إضافة ملفات/مجلدات صوتية وفيديو، إدراج، حذف، نقل المقاطع والقوائم، إعادة تسمية القوائم، اختيار |
| `SystemMetrics.cs` (جديد، Core) | عيّنة كل ثانية لحمل CPU (`GetSystemTimes`)، الذاكرة (`GlobalMemoryStatusEx`)، وحمل GPU (PDH `\GPU Engine(*)\Utilization Percentage`). حقول الحرارة وFPS قابلة للربط بمصدر لاحق، و`GpuAvailable`/`FpsProvider` للواجهة |
| `MusicPlayer.cs` (جديد) | `MediaPlayer` من WPF بلا حزم إضافية، تشغيل/إيقاف/سابق/تالي/تحديد موضع، متابعة تلقائية، تخطي الملفات غير المدعومة، تطبيق الصوت المحفوظ، والفيديو يُشغَّل كصوت بلا سطح رسم |
| `MusicWindow.cs` (جديد) | نافذة مدمجة 620 عرضاً: الغلاف والعنوان، شريط تقدّم، النقل والعشوائي والتكرار، الصوت، قوائم الانتظار (إنشاء/حذف/إعادة تسمية/سحب لإعادة الترتيب)، المقاطع مع السحب والإفلات وإعادة الترتيب، وقوائم سياق |
| `MusicArt.cs` (جديد) | غلاف المقطع من APIC في MP3 وPICTURE في FLAC و`covr` في MP4/M4A، ثم صورة المجلد (`cover`/`folder`/`front`…)، مع فك ترميز مصغّر وذاكرة مؤقتة بحد 64 صورة |
| `Tray.cs` | أُزيلت أيقونة `TaskbarIcon` و`SetMonitorMode` و`Current` و`Dispose`؛ الملف الآن مصنع `AppMenu` الثابت فقط، وفيه Music وقسم مفاتيح الوحدات |
| `Settings.cs` | أُزيل `ShowTaskbarMonitor`؛ أُضيفت `TaskbarNetwork/Music/Cpu/Gpu/Fps/Ram` (الشبكة والموسيقى وCPU والذاكرة مفعّلة افتراضياً) |
| `SettingsWindow.cs` | تبويب Network: ستة مفاتيح وحدات بدل خيار المراقب، مع تحديث الشرح وRestore Defaults |
| `Program.cs` | بدء/إيقاف `SystemMonitor`، إغلاق `MusicPlayer`، وإزالة إنشاء `Tray` |
| `Snapshots.cs` | `taskbar` يرسم الشريط، لقطة `music` جديدة، وإزالة خيار `monitor` من لقطة القائمة |
| `Adawat.App.csproj` | أُخرجت `H.NotifyIcon.Wpf` لم تعد مستخدمة |

**التحقق:** نجح `dotnet build -c Release` في 2026-12-13 (بقيت `NU1900` و`Hud.Style` فقط). رُسمت لقطات `taskbar` و`music` و`settings-network` و`menu` وظهرت الكبسولات الست والنقطة وأزرار النقل وخط التقدّم وقسم مفاتيح الوحدات، ثم لقطة موسيقى مصغّرة بغلاف مجلد حقيقي (620×524). أُصلح ترميز `CHANGELOG.md` وأصبح عربياً سليماً. قِيست CPU/GPU/RAM فعلياً ببرنامج اختبار مؤقت (نحو 6% و0.2% و64.6%، و`GpuAvailable=True`)، وتحقّقت قوائم الموسيقى وحفظها ومنطق النقل وإعادة التسمية، واستُخرجت الأغلفة فعلياً من ID3/FLAC/MP4 ومن صورة المجلد، ثم حُذف كل ملف اختبار وأُعيد `music.json` الأصلي. اختبار الصوت الفعلي للفيديو والسحب والإفلات وتبديل Explorer والتحقق اليدوي على نسخة منشورة لم تُجرَّب بعد.

**إصلاحات 2026-12-13 (بعد ملاحظات المستخدم):**
- **حذف القائمة النشطة أثناء التشغيل:** كان `MediaPlayer` يبقى مفتوحاً بعد حذف القائمة، فيستمر الصوت بلا قائمة أو صف يتحكم به ويبدو المشغل معلّقاً. صار الفحص يتبع مسار الملف المفتوح لا القائمة النشطة وحدها، ويُستدعى `MusicPlayer.Stop()` قبل الحذف، ويُؤجَّل الحذف وإعادة البناء إلى الخلفية حتى تُغلق قائمة السياق. وحُصّنت أحداث `MediaOpened`/`MediaEnded`/`MediaFailed` المتأخرة بفحص `_open` فلا تعيد تشغيل ملف مغلق. حذف المقطع الحالي أثناء التشغيل ينتقل للتالي إن وُجد وإلا يتوقف.
- **عجلة السحب من النقطة:** كان `CaptureMouse()` على حاوية الشريط بينما معالجات `MouseMove`/`MouseLeftButtonUp` على النقطة، فلا تصل الحركة إلى النقطة ولا تُكتشف السحبة. صار الالتقاط على النقطة نفسها، ويُقاس السحب بإحداثيات الشاشة لتفادي انعكاس محور شريط RTL، مع احتياط يقيس موضع الإفلات ومنع إخفاء العجلة عند أول تبديل تركيز بعد فتحها، فتظهر عجلة Ctrl+Space عند إفلات السحبة.

**إضافات 2026-12-13 (بعد ملاحظات المستخدم):**
- **إعادة تسمية القوائم:** `MusicLibrary.RenameQueue` يقصّ الفراغات ويتجاهل الاسم الفارغ ويحفظ فوراً؛ وفي النافذة بند «Rename queue...» في قائمة السياق ونقرة مزدوجة على الصف، بحوار صغير مع `Enter` للحفظ و`Escape` للإلغاء.
- **نافذة أصغر:** العرض 620 بدل 880، وقوائم الانتظار والمقاطع 210 بدل 330، والغلاف 76، وشريط الصوت 84؛ فصارت نحو 620×524 بدل 880×690 مع بقاء كل الأزرار.
- **الغلاف:** `MusicArt.cs` يستخرج الصورة من الوسوم المدمجة أو صورة المجلد ويعرضها بخلفية `Border` مستديرة، ويعود إلى أيقونة الثيم عند غيابها، مع تحقق فعلي على MP3/FLAC/M4A وcover.jpg.
- **الفيديو كصوت:** أُضيفت امتدادات MP4/M4V/MOV/WMV/AVI/MKV/WEBM/MPG/MPEG/3GP إلى `MusicLibrary.Extensions` وحوار الإضافة؛ يفتحها `MediaPlayer` بلا `VideoDrawing` فتُسمع فقط، وتتبع القوائم والتكرار والعشوائي والغلاف كأي أغنية.

**إصلاحات 2026-12-14:**
- **تلوين الشريط فوراً مع الثيم:** `TaskbarMonitor` يشترك في `Theme.Changed`، ويؤجّل إعادة البناء إلى ما بعد `Theme.Publish` (الحدث يسبق نشر اللقطات)، ثم يستبدل `RootVisual` بنسخة جديدة من `TaskbarMonitorView` ويعيد `Refresh`. السبب أن جذر `HwndSource` المجرّد لا يستقبل إشعار موارد التطبيق، فبقيت الكبسولات والأيقونات والنقطة على اللوحة القديمة حتى يعيد Explorer بناء الشريط. جُرّب على الشريط الحقيقي: `Theme.Apply(GraphitePro, Dark)` أثناء عمله قلب كل العناصر فوراً.

**إصلاحات 2026-12-15:**
- **FPS للنافذة الأمامية:** PresentMon يسجّل الإطارات تحت عملية التصيير/GPU process بينما النافذة الأمامية PID آخر (Edge: 30892 مقابل 30448)، فكانت مطابقة PID الدقيقة تعطي صفراً. صار `SensorHelperRuntime` يقرأ عمود `Application` ويطابق اسم العملية مع إضافة أبناء النافذة الأمامية (UWP) ثم PID الدقيق احتياطاً، ويجمع إطارات كل العمليات المطابقة خلال آخر ثانية. اختبار فعلي بنافذة Edge أمامية أعاد 60–61 FPS مع `fpsSource=true`، وسُجّلت ترويسة الأعمدة (`appColumn=0`)، والمساعد المرتفع/غير المرتفع يخرج نظيفاً ويوقف جلسة ETW.
- **صفحة Settings ← Taskbar:** صفحة مستقلة جديدة (الترتيب 3 بأيقونة `\uE7F4`) تضم «Widgets» و«RAM readout» وقسم «Temperature and FPS (administrator)»؛ صفحة Network اقتصرت على المحوّل وسجل الاستخدام، وأُضيفت لقطة `settings-taskbar` ونُقلت `settings-network` إلى الصفحة 4. Restore Defaults يشمل `TaskbarRamMode`.
- **تثبيت موضع الشريط:** `Measure` يستبدل اختيار الجارة الأولى (التي كانت تختار `MSTaskSwWClass`) بـ`TraySideEdge` الذي يقيس من جهة الصينية ويتجاهل قائمة الأزرار، و`ReserveTaskSpace`/`RestoreTaskSpace` تشتقّان العرض الكامل من الحافة وقت التشغيل بدل عرض محفوظ سابقاً. تحقق حيّ مع NetBalancer: ظاهر → الشريط 343–474 والأزرار 481–1047؛ مخفي → 262–393 و399–1047؛ مستعاد → 343–474 و481–1047؛ بعد الخروج → الأزرار 346–1047.

**بحث الحساسات (2026-12-14، بلا تعديل):**
- **الذاكرة المتبقية:** جاهزة بلا صلاحيات: `GlobalMemoryStatusEx.AvailablePhysical` (مقروء أصلاً في `SystemMetrics`) يعطي المتاح بالبايت و`TotalPhysical` يعطي الكل (15.88 GB هنا)؛ يكفي قسمة على 1024³ لعرض «X GB متبقية».
- **حرارة CPU:** لا مصدر حقيقي لنوى المعالج بلا صلاحيات. `\Thermal Zone Information(*)\Temperature` عبر PDH و`Win32_PerfFormattedData_Counters_ThermalZoneInformation` يعملان بلا إدارة (بعشرات الدرجات المئوية: CPUZ=31.3، PCHZ=40.0، GFXZ=31.1)، لكنها مناطق ACPI لا نوى: تحت حمل 100% تحرّك CPUZ من 31.3 إلى 31.8 فقط. `MSAcpi_ThermalZoneTemperature` مرفوض بلا إدارة (Access denied)، و`Win32_TemperatureProbe` فارغ. القراءة الدقيقة تحتاج درايفر مرتفع الصلاحية (LibreHardwareMonitor/OpenHardwareMonitor) أو HWiNFO مع Shared Memory، وهي غير مفعّلة الآن (`Global\HWiNFO_SENS_SM2` غير موجود).
- **حرارة GPU:** `nvidia-smi` يعمل بلا إدارة (NVML) لكنه أعاد 0°C هنا لأن Quadro M2000M في P8/مطفأة. `D3DKMTQueryAdapterInfo` بالنوع 62 (عبر gdi32، بلا إدارة) استُدعي بنجاح على المحوّلين لكنه أعاد 0 أيضاً، ويُعامَل الصفر كغير متاح. منطقة ACPI `GFXZ` تعطي 27.3–31.1°C تقريبية. الدقة تحتاج NVML عند تشغيل dGPU أو HWiNFO/LHM.

**حدود معروفة:** حرارة CPU/GPU تحتاج مصدراً مرتفع الصلاحية (LibreHardwareMonitor/درايفر) وWindows لا يوفّرها لعملية عادية؛ FPS يحتاج ETW/PresentMon. الشريط يعرض الحمل والنسب الآن، و`—` لما لا مصدر له. عند امتلاء الشريط تُطوى الوحدات الأقل أولوية في `⋯` بدل سحق أزرار المهام. الفيديو يعتمد على أكواد Media Foundation المثبتة في النظام؛ MKV/AVI غير المدعومة تُتخطى كما يُتخطى أي ملف صوتي فاشل. الغلاف المدمج يُقرأ من MP3/FLAC/MP4/M4A، وغيرها يعتمد على صورة المجلد. لا تغيير على Bluetooth/C-03 أو دورة حياة Phase 1.

---

## 3.12 تخطيطات شريط المهام الثلاثة (2026-12-15)

> **الطلب:** اعتماد تصميم Unified Telemetry Dock تخطيطاً تلقائياً افتراضياً وأفضل، وإضافة Glyph Pills (`كبسولات الأيقونات`) وSmart Focus Slot (`خانة التركيز الذكية`) بجانبه كخيارات يختارها المستخدم، بعد تصميم `Docs/design-preview/taskbar-compact-ideas.html`.

| الملف | التغيير |
|---|---|
| `TaskbarMonitorView.cs` (جديد) | الملف المستقل لعرض الشريط بكل التخطيطات: بناء مشترك للنقطة والشبكة المضغوطة (سطران بأرقام `CompactRate`) والموسيقى (ثلاثة أزرار وخط تقدّم، أو كبسولة منفردة 54 بزر تشغيل فقط)، وكبسولة Unified Dock بأربعة مقاطع متساوية وخطوط فاصلة وتلميح لكل مقطع، وكبسولات Glyph Pills بأيقونات متجهية 12px وقيمة مختصرة للذاكرة، وكبسولة Smart Focus Slot مع نقاط ترقيم ولوحة `Popup` عائمة 2×2 وتدوير كل 4 ثوانٍ وتثبيت بالنقر وعودة بالنقر الأيمن وتفضيل الحساس الأكثر خطورة |
| `TaskbarMonitor.cs` | حاوية ثابتة للمكان والحجز وإعادة بناء الثيم؛ `Preview(TaskbarLayout?)` للتخطيطات و`PreviewFocusPanel()` للوحة، وبدء `SystemMonitor` في اللقطات لعرض ذاكرة حقيقية. لم يُغيَّر منطق `Measure`/`TraySideEdge`/`ReserveTaskSpace`/`RestoreTaskSpace` |
| `Settings.cs` | `TaskbarLayout { UnifiedDock, GlyphPills, SmartFocus }` وخاصية `TaskbarLayout` افتراضية UnifiedDock (القيمة 0 لتوافق الملفات القديمة)، وفحص `Enum.IsDefined` في `Migrate` |
| `NetworkFormat.cs` | `CompactRate` و`CompactNumber` لسطرَي الشبكة المضغوطين |
| `SettingsWindow.cs` | قسم Layout أعلى صفحة Taskbar بمنتقي ثلاثي وشرحه، تحديث شرح قراءة الذاكرة، وإضافة `TaskbarLayout` إلى Restore Defaults |
| `Snapshots.cs` | لقطات `taskbar-dock` و`taskbar-glyph` و`taskbar-focus` و`taskbar-focus-panel`؛ و`taskbar` يتبع التخطيط المحفوظ |
| `Docs/design-preview/taskbar-compact-ideas.html` | الصفحة التفاعلية المرجعية للتصاميم الستة (أُنجزت سابقاً) |

**التحقق:** نجح `dotnet build -c Release` في 2026-12-15 بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). رُسمت لقطات لكل تخطيط بالثيمين والوضعين وبخطوط 8/12/13 وبوضعي Percent/FreeGb: Unified Dock 380 dip (السقف) و352 في Percent، Glyph Pills 369 dip بخط 12 و380 بخط 13 و334 بخط 8، Smart Focus 266 dip واللوحة 216×عرض 2×2. اختبار الطي بخط 13 أظهر GPU/FPS مطويين في `⋯` بعرض 338 dip بعد إدخال `MoreWidth=38` في الحساب. أُثبت حفظ التخطيط بإدخال `TaskbarLayout` مؤقتاً في `settings.json` (369/266/380) ثم استُعيد الملف الأصلي حرفياً. لم يُشغَّل الشريط الحي في هذه الجلسة لأن نسخة Adawat عند المستخدم كانت مفتوحة، فبقيت تفاعلات Smart Focus الحية (التحويم/اللوحة/التثبيت) واختبار الشريط الحي للتخطيطات في T-36.

**حدود معروفة:** اللوحة العائمة وتبديل التخطيط الحي والتحقق من الطي على شريط المهام الفعلي تحتاج تحقق المستخدم في T-36. التعديلات غير ملتزمة ولم تُنشر ولم يُعد تشغيل Adawat.

---

## 3.13 نافذة الحساسات العائمة وإصلاح إخفاء وحدات Unified Dock (2026-12-15)

> **الطلب:** نافذة حساسات عائمة دائمة البقاء فوق النوافذ بخلفية شفافة وبلا إطار شبيهة بـFloat، تُفعَّل من Settings ويختار فيها المستخدم الحساسات المعروضة (الافتراضي: CPU وRAM وGPU وFPS كلها)، وتظهر فوق الألعاب بلا تشتيت، مع إصلاح بقاء وحدات الشبكة/الموسيقى ظاهرة عند إخفائها في Unified Dock.

| الملف | التغيير |
|---|---|
| `SensorOverlay.cs` (جديد) | مدير النافذة (`SensorOverlay.Refresh/Stop/Preview`) + لوحة `SensorOverlayView` الداكنة شبه الشفافة بأربع خلايا (CPU/RAM/GPU/FPS) وشريط Accent وفواصل وتلميحات وتحديث كل 500ms وتلوين القيم الساخنة + نافذة `SensorOverlayWindow` بلا إطار و`AllowsTransparency` و`Topmost` و`WS_EX_NOACTIVATE/TOOLWINDOW/TOPMOST` وسحب بالماوس مع DPI وتثبيت داخل الشاشة الافتراضية وقائمة سياق (إعدادات، إعادة موضع، إخفاء) وتحديث الثيم بعد `Theme.Publish`. إغلاق المستخدم يطفئ الإعداد، والإغلاق المدار محمي بعلم `_stopping` |
| `Settings.cs` | `SensorOverlayEnabled` (false)، `SensorOverlayCpu/Ram/Gpu/Fps` (true)، `SensorOverlayLeft/Top` (null)، وفحص قيم الموضع غير المنتهية في `Migrate` |
| `SettingsWindow.cs` | قسم «Sensor overlay» في صفحة Taskbar مع المفتاح الرئيسي والمفاتيح الفرعية والشرح؛ تغيير قراءة الذاكرة/الحساسات يستدعي `SensorOverlay.Refresh()`، وFPS يستدعي `SensorBridge.SyncFps()`، وRestore Defaults يشمل الحقول الستة؛ `Present(int page)` لفتح صفحة Taskbar من قائمة النافذة |
| `SensorBridge.cs` | `SyncFps` يرسل `fps:on` إذا احتاجته واجهة الشريط أو النافذة العائمة، ويستخدمه الاتصال الأولي أيضاً |
| `Program.cs` | `SensorOverlay.Refresh()` بعد تركيب الشريط عند الإقلاع و`SensorOverlay.Stop()` عند الخروج |
| `Snapshots.cs` | لقطة `--snapshot-window sensor-overlay` عبر `SensorOverlay.Preview()` مع بدء `SystemMonitor` |
| `TaskbarMonitorView.cs` | `ApplyVisibility` في Unified Dock يضبط ظهور كل وحدة غير تابعة للكبسولة الموحّدة (`_networkPill`/`_musicPill`) حسب `Enabled && !Folded`، فلا تبقى وحدات مخفية تزيح/تقصّ كبسولة الحساسات |

**التحقق:** نجح `dotnet build -c Release` في 2026-12-15 بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). لقطة `sensor-overlay` بالإعدادات الأصلية (Graphite Pro Light وبلا مفاتيح نافذة) أظهرت الأقسام الأربعة كاملة والذاكرة بوضع FreeGb، ما يثبت افتراضية تفعيل الحساسات الأربعة؛ ولقطة Paper & Ink Dark باختيار جزئي (CPU/RAM/FPS) وPercent أظهرت الأقسام الثلاثة فقط وألوان الثيم الداكن. بإيقاف `TaskbarNetwork`/`TaskbarMusic` مؤقتاً ثم رسم `taskbar-dock` ظهرت النقطة والكبسولة الموحّدة فقط بلا قصّ. استُعيد `settings.json` الأصلي حرفياً بعد كل اختبار. رُسمت صفحة `settings-taskbar` بنجاح.

**حدود معروفة:** التفاعل الحي للنافذة (السحب/القائمة/الإخفاء/تبديل الثيم/DPI) وظهورها فوق لعبة بوضع borderless وFPS من المساعد المرتفع بانتظار T-37. النوافذ الحصرية exclusive fullscreen قد تغطي أي نافذة عائمة عادية. التعديلات غير ملتزمة ولم تُنشر ولم يُشغَّل/يُغلق Adawat المفتوح عند المستخدم.

---

## 3.14 تسريع مساعد الحساسات، شبكة وموسيقى في النافذة العائمة، وتثبيتها فوق الألعاب (2026-12-15)

> **الطلب:** جعل زر تفعيل مساعد الحساسات سريع الاستجابة بلا تجميد، وإضافة ودجتي Network وMusic إلى النافذة العائمة بحيث تُضاف أي أداة مستقبلية تلقائياً، وإبقاء النافذة فوق الألعاب (اختبار GTA 5 فشل سابقاً).

| الملف | التغيير |
|---|---|
| `OverlayWidgets.cs` (جديد) | سجل `OverlayWidgetInfo`/`OverlayWidgets.All` موحّد للأدوات الست (`cpu/ram/gpu/fps/network/music`) مع التسمية ودالّتي قراءة/كتابة الإعداد؛ `AnyEnabled` يستخدمه `SensorOverlay.Refresh`، وقائمة مفاتيح Settings تُبنى من السجل تلقائياً |
| `SensorOverlay.cs` | `SensorOverlayView` يبني الخلايا والفوارض من `OverlayWidgets.All` ويستدعي `CreateCell`؛ أُضيفت `NetworkCell` (تنزيل/رفع مضغوطان بسهمين وتلميح كامل، والنقر يفتح `NetworkWindow`) و`MusicCell` (أزرار السابق/التشغيل-الإيقاف/التالي واسم المقطع وتلميح الحالة، والنقر يفتح `MusicWindow`، وأحداث الأزرار `Handled` كي لا تبدأ السحب)؛ `SensorOverlayWindow` أضيف له `ForceTopmost` كل 500ms يعيد `SetWindowPos(HWND_TOPMOST, SWP_NOMOVE\\|SWP_NOSIZE\\|SWP_NOACTIVATE)` وأسلوب `WS_EX_TOPMOST/NOACTIVATE/TOOLWINDOW` بلا تفعيل ويتوقف أثناء فتح قائمة السياق، وخطّاف `WndProc` يعيد التثبيت عند `WM_DISPLAYCHANGE`/`WM_DPICHANGED` |
| `Settings.cs` | `SensorOverlayNetwork` و`SensorOverlayMusic` افتراضياً `true`؛ الملفات القديمة التي لا تحمل المفتاحين تحصل عليهما من تهيئة الخاصية |
| `SettingsWindow.cs` | مفاتيح قسم Sensor overlay تُبنى من `OverlayWidgets.All` (وتستدعي `SyncFps` لـFPS)، ونص الشرح يوضح الأدوات الست التلقائية وحدّ exclusive fullscreen؛ `Restore Defaults` يمرّ على السجل؛ حالة المساعد تعرض «Helper: starting…/stopping…» وتتحول الأزرار إلى «Starting…/Stopping…» معطّلة ثم «Disable» عند الاتصال |
| `SensorHelper.cs` | `Enable/Disable/StartIfEnabled` غير حاجزة: `Launch` و`Disable` يعملان في `Task.Run`، `Starting/Stopping/LastError` خصائص عامة؛ انتظار اتصال المساعد حتى 5s بعد تشغيل المهمة ثم UAC، وانتظار قصير بعد UAC؛ إنشاء المهمة عبر XML (UTF-16) بلا قيود بطارية و`RunLevel=HighestAvailable` وبمسار التنفيذ الحالي بين علامتي اقتباس |
| `SensorBridge.cs` | استقصاء الأنبوب كل 200ms بدل 1200ms مع مهلة اتصال 150ms، وعدّاد جيل `_generation` يمنع الحلقة القديمة من مسح حالة اتصال الجيل الجديد |
| `SensorHelperRuntime.cs` | يفتح أنبوب الـpipe فوراً ثم يشغّل `Initialize` (إنشاء المهمة + PawnIO + LibreHardwareMonitor) في خيط خلفي مع `_initializing`/«starting sensors»؛ `_computer` و`_pawnio` volatile؛ علم `_disableRequested` يضمن حذف المهمة مجدداً إذا وصل التعطيل أثناء التهيئة |
| `Native.cs` | ثابت `HWND_TOPMOST` |

**التحقق:** نجح `dotnet build -c Release` بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). لقطة `sensor-overlay` بالإعدادات الأصلية أظهرت الخلايا الست CPU/RAM/GPU/FPS/NET/MUSIC مع أزرار الموسيقى، ما يثبت افتراضية Network/Music في ملف بلا مفاتيح نافذة. لقطة اختيار جزئي (إيقاف GPU وNetwork مؤقتاً) أظهرت CPU/RAM/FPS/MUSIC فقط بلا فراغ ثم أُعيد `settings.json` الأصلي حرفياً (`settings_restored=True`). لقطة `settings-taskbar` رُسمت بنجاح. راجع الاختبارات S-144…S-147.

**حدود معروفة:** التحقق الحي من سرعة Enable/UAC وعمل أزرار الموسيقى وفتح النافذتين من اللوحة وبقاء اللوحة فوق GTA 5 بوضع Borderless/Windowed بانتظار T-37. الألعاب بوضع exclusive fullscreen الحصري تتجاوز أي نافذة WPF عائمة عادية بلا حقن، ولذلك يتطلب ظهورها اختيار Borderless/Windowed من إعدادات اللعبة. التعديلات غير ملتزمة ولم تُنشر ولم يُغلق/يُعد تشغيل Adawat.

---

## 3.15 إغلاق Adawat الكامل وإصلاح GTA 5 نهائياً بوضع Borderless (2026-12-16)

> **الطلب:** عند إغلاق Adawat تُغلق كل المهام والعمليات الأساسية والفرعية (المساعد المرتفع، مهمته المجدولة، PresentMon، النوافذ، الخطّافات) في هذه الحالة وكل حالة مشابهة، وإصلاح فشل ظهور النافذة العائمة فوق GTA 5 إصلاحاً نهائياً مع قبول التشغيل الإداري.

| الملف | التغيير |
|---|---|
| `Program.cs` | `OnExit` صار يمرّ على خطوات معزولة بـ`Step` (يُسجَّل فشل أي خطوة ولا يمنع البقية): `Floats.CloseAll` ← `QuickWheel.Shutdown` ← `TaskbarMonitor.Stop` ← `SensorOverlay.Stop` ← `MusicPlayer.Shutdown` ← حفظ إعدادات العجلة وإغلاق `_wheel` ← `GlobalHotkeys.Stop` ← `NetworkMonitor.Stop`/`SystemMonitor.Stop` ← `SensorHelper.ShutdownForAppExit` ← `SensorBridge.Stop` ← `_drags.Dispose`؛ ومفتاح المثيل الواحد صار ثابتاً مشتركاً (`SensorHelper.InstanceMutexName`) ليراقبه المساعد |
| `SensorHelper.cs` | `ShutdownForAppExit` يرسل `quit` للمساعد، ينتظر إغلاق الأنبوب حتى 3s عبر `WaitForLinkClosed`، يوقف الجسر، ولا ينفّذ `schtasks /End` إلا إذا بقي المساعد حياً بعد المهلة؛ علم `_exiting` يمنع أي تشغيل/تعطيل/طلب UAC جديد أثناء الخروج؛ `SelfCommand(includeParent)` يمرّر `--parent <pid>` للمساعد عند تشغيله بـUAC |
| `SensorBridge.cs` | `_linkAlive`/`LinkAlive` و`WaitForLinkClosed(ms)` لقياس حياة الأنبوب نفسها (لا حداثة آخر سطر)، تُمحى عند إغلاق الحلقة أو `Stop` وبجيل محمي |
| `SensorHelperRuntime.cs` | `quit` يوقف المساعد بلا حذف تعريف المهمة (يبقى لتسجيل الدخول التالي)، و`shutdown` يحذف المهمة كما كان؛ `WatchMainApp` يراقب PID الأب (مسار UAC) أو كائن `Local\Adawat.SingleInstance` (مسار المهمة) فيتوقف عند خروج/انهيار الواجهة، ومؤقّت الخمول يوقف المساعد بعد دقيقتين بلا واجهة، و`StopAndEnsureExit` يفرض الخروج بعد 8s إن علقت مكتبة الحساسات؛ Job Object (`KILL_ON_JOB_CLOSE`) يُسند إلى PresentMon ومثبّت PawnIO فلا يبقيان إذا قُتل المساعد، ويُغلق المقبض في `finally`؛ فحص `_shutdown` بعد إنشاء خادم الأنبوب يغلق سباق الإغلاق أثناء `WaitForConnection` |
| `GameOverlayCompat.cs` (جديد) | في هذه الجلسة: يقرأ `%USERPROFILE%\Documents\Rockstar Games\GTA V\settings.xml` ويحوّل `Windowed` من 0 أو 1 إلى `2` (Borderless) مع نسخة `.adawat-backup` مرة واحدة والحفاظ على الترميز/BOM وعدم الكتابة أثناء تشغيل `GTA5*`. **حُدِّث في 3.16** ليصبح شاملاً تلقائياً لكل برنامج Direct3D في ملء شاشة حصري عبر طبقة `DXMAXIMIZEDWINDOWEDMODE` المسجّلة والقابلة للإزالة. لا حقن ولا لمس لعملية اللعبة |
| `Settings.cs` | أُضيف في هذه الجلسة `SensorOverlayGtaBorderless`، ثم **حُذف في 3.16** مع إلغاء الخيار؛ لم يبق أي إعداد خاص بـGTA |
| `SettingsWindow.cs` | مفتاح «Keep GTA V borderless for the overlay» عاش هذه الجلسة ثم **أُزيل في 3.16**؛ الشرح الحالي يصف الدعم الدائم الشامل وإزالة الطبقة من قائمة النافذة العائمة |
| `SensorOverlay.cs` | `GameOverlayCompat.ApplyIfWanted` عند `Refresh` ومؤقّت صيانة كل 5s؛ وعنصر قائمة السياق صار في 3.16 «Undo fullscreen compatibility fixes» بدل خيار GTA، مع حارس `ForceTopmost` وخطّاف `EVENT_SYSTEM_FOREGROUND` القائم |
| `Wheel/QuickWheelWindow.cs` | `QuickWheel.Shutdown` يغلق النافذة الوحيدة ويفرّغ المرجع عند الخروج بدل تركها مخفية |

**التحقق:** نجح `dotnet build -c Release` في 2026-12-16 بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). تحقق ساكن S-148…S-151: مسار `OnExit` يغطي Floats والعجلة السريعة والشريط واللوحة والموسيقى والعجلة والمفاتيح والمراقبات ثم المساعد والجسر وخطّاف السحب؛ المساعد يراقب الواجهة بطريقتين ويُنهي نفسه بعد دقيقتين بلا واجهة؛ Job Object يضمن عدم بقاء PresentMon/مثبّت PawnIO؛ وملف GTA الحالي `<Windowed value="0" />` سيُحوَّل إلى `2` تلقائياً عند أول تفعيل للنافذة العائمة. لم يُعدَّل ملف اللعبة في هذه الجلسة ولم يُشغَّل/يُغلق Adawat المفتوح عند المستخدم، وبقيت التعديلات غير ملتزمة. خيار GTA المذكور هنا أُلغي في 3.16 وحلّ محله دعم شامل دائم.

**حدود معروفة:** التحقق الحي من اختفاء المساعد وPresentMon والمهمة بعد الإغلاق النظيف وبعد إنهاء الواجهة من مدير المهام في T-38، وظهور اللوحة فوق GTA 5 بعد تحويله إلى Borderless في T-39 (يلزم إعادة تشغيل اللعبة مرة واحدة بعد التحويل). ملء الشاشة الحصري لا يقبل نافذة عائمة عادية في الجلسة نفسها؛ يعالجه 3.16 تلقائياً لكل برنامج Direct3D عبر طبقة توافق تُطبَّق عند التشغيل التالي، بلا حقن، مع إزالة آمنة من قائمة النافذة العائمة.

---

## 3.16 حساس قراءة/كتابة القرص ودعم ملء الشاشة الشامل (2026-12-16)

> **الطلب:** إضافة حساس تخزين (قراءة/كتابة) يختار المستخدم القرص الذي يراقبه — أو مجموع كل وحدات التخزين كخيار واحد — من Settings، ويظهر في النافذة العائمة وشريط المهام بالميجابايت ويتكيّف مع المساحة؛ وتحويل إصلاح GTA 5 إلى ميزة دائمة شاملة لكل الألعاب والبرامج، بلا خيار تعطيل وبلا حقن أو خطّافات، مع بقاء التركيز للعبة.

| الملف | التغيير |
|---|---|
| `StorageMetrics.cs` (جديد) | `StorageVolume`/`StorageRate`/`StorageMonitor`: سرد كل وحدات التخزين الجاهزة عبر `DriveInfo` من النوعين Fixed وRemovable (داخلي/خارجي/فلاشة/ذاكرة SD) مع السعة الكاملة والمتاح والطراز الفعلي عبر `IOCTL_STORAGE_GET_DEVICE_NUMBER`+`IOCTL_STORAGE_QUERY_PROPERTY` بلا رفع صلاحية (فتح المقبض عبر `\\.\C:`) وتخزين 5s؛ قراءة السرعتين من `\LogicalDisk(*)\Disk Read Bytes/sec` و`\LogicalDisk(*)\Disk Write Bytes/sec` بـ`PdhAddEnglishCounter`؛ أول جمع基线، والعيّنة كل 400ms على الأكثر؛ `AllVolumesId = "ALL"` يعيد وحدة مجمّعة تجمع السعات والمتاح، و`Live("ALL")` يجمع سرعات كل الوحدات؛ `Selected()` يتبع `StorageVolumeId` أو أول وحدة، و`Stop()` يغلق استعلام PDH ويصفّر الحالة والذاكرات |
| `Settings.cs` | `TaskbarStorage=true` و`SensorOverlayStorage=true` و`StorageVolumeId=""` (فارغ = أول وحدة تخزين)؛ `Migrate` يقبل `ALL` (ويطبّع حالته) أو حرف قرص منتهٍ بنقطتين وإلا يصفّر المعرف؛ حُذف `SensorOverlayGtaBorderless` |
| `TaskbarMonitorView.cs` | `SensorCount=5` و`SensorLabels/Icons` تشمل `DISK`، ومصفوفات وأحجام وقياسات خمسة: مقطع في Unified Dock، كبسولة في Glyph Pills بأيقونة قرص، وحساس في Smart Focus مع إشارة للقرص في `PickSmartFocus` (≥90% مستخدم). السرعتان **مكدّستان فوق بعضهما** `R 12.3M`/`W 3.2M` في Dock (بلا عنوان) وGlyph وSmart Focus (خط 8) وبطاقة التفاصيل، والقيمة المجمّعة تبقى في `_sensorValues[4]` للتلميح والملخّص، عبر `NetworkFormat.CompactMegabytes` **بالميجابايت دائماً** وبغضّ النظر عن وحدة الشبكة، والتلميح يعرض `MB/s` الدقيقة والسعات ومجموع `ALL` عند اختياره. لكل مقطع عرضه المستقل عبر `ComputeDockSegmentWidths`/`SegmentWidth` من سطر `R 8888M`، ويُجمع عرض الظاهر فقط في `TotalFor` و`_dockPill.Width`، والطي العكسي يزيل DISK أولاً، ولوحة التفاصيل 2×3 وتمتد بطاقة DISK الأخيرة على العمودين |
| `SensorOverlay.cs` | `StorageCell`: حرف القرص (`C:` أو `ALL`) ثم سطرا `R …`/`W …` **مكدّستان** بالميجابايت، وتلميح بالسرعتين الدقيقتين بـ`MB/s` والمستخدم/المتاح/الكل (مجموع عند `ALL`)، ولون Accent عند ≥90% مستخدم، والنقر يفتح This PC. `CreateCell` يعرف `"storage"`، وقائمة السياق تحمل «Undo fullscreen compatibility fixes» بدل خيار GTA |
| `OverlayWidgets.cs` | أداة `storage` (Label «Storage»، `SensorOverlayStorage`) بين FPS وNetwork، فتُبنى خليتها ومفتاحها في Settings تلقائياً وتفعّل افتراضياً للملفات القديمة |
| `GameOverlayCompat.cs` | أُعيد بناؤه: GTA V تلقائياً بلا خيار، و`ApplyFullscreenCompatibility` يستدعي `SHQueryUserNotificationState`؛ عند `QUNS_RUNNING_D3D_FULL_SCREEN` يحصل على العملية الأمامية (`GetForegroundWindow`/`GetWindowThreadProcessId`/`OpenProcess`/`QueryFullProcessImageNameW`) ويضيف `DXMAXIMIZEDWINDOWEDMODE` إلى `HKCU\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers`، ويسجّل المسار في `%APPDATA%\Adawat\overlay-compat.json`؛ `Undo` يزيل رمز Adawat فقط ويحذف السجل. الطبقة تُطبَّق عند بدء العملية التالي، فلا لمس للعبة الجارية |
| `SettingsWindow.cs` | مفتاح «Storage read/write» ومنتقي «Storage drive» (بعرض 380) بعنوان كل وحدة تخزين: الحرف والسعة الكاملة والمتاحة والتسمية ووسم removable والطراز الفعلي، والتلميح بالنص الكامل، ثم خيار «All drives (combined, …)» في آخر القائمة يجمع كل الوحدات مع عددها (يبقى الافتراضي أول وحدة)، وشرح يوضح الوحدة الميجابايت والمجموع، وتحديث وصف Layout إلى خمسة حساسات و2×3، وإضافة الحقلين إلى Restore Defaults، وحذف مفتاح GTA، وشرح النافذة العائمة يصف الدعم الدائم الشامل وخطوة إعادة فتح اللعبة والإزالة الآمنة |
| `Tray.cs` | عنصر «Storage read/write» في قائمة النقطة |
| `Program.cs` | `StorageMonitor.Stop` ضمن خطوات `OnExit` |

**التحقق:** نجح `dotnet build -c Release` في 2026-12-16 بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). تحقق حي لـPDH عبر برنامج صغير مرجع `Adawat.Core.dll`: سرد C:…I: مع الطراز الفعلي لكل وحدة (PM981 NVMe SED Samsung 512GB لـC:/D: وWDC WD5000BEVT-60A0RT0 لـE:/F:/G:/I:) وسعة كل قسم ومتاحه (C: 176GB/2.1GB، D: 300GB/12.6GB، …)، وكتابة ملف 16MB أظهرت `Disk Write Bytes/sec ≈ 7.8MB/s` و`Available=true`، وأول عيّنة بقيت `0` كسلوك متوقع للـrate، وطابق `Live("ALL")` مجموع `Live` لكل قرص في العيّنة نفسها، وأعاد `Selected()` عند `ALL` سعة 1.01 TB واستخدام 97.1%. اللقطات: `taskbar-dock` أظهرت خمسة مقاطع كلٌّ بعرضه مع سطرَي DISK المكدّسين، و`taskbar-glyph` أظهرت الكبسولات مع طيّ DISK أولاً، و`taskbar-focus-panel` أظهرت خمسة حساسات في 2×3 مع DISK بعرض العمودين وسطرين، و`sensor-overlay` أظهرت `ALL` و`R 0.0M` فوق `W 0.0M` (1184×176 بدل 1248×156)، و`taskbar-focus` ضاقت 444→364 بكسل بعد قياس سطر واحد، و`settings-taskbar` أظهرت مفتاح Storage — كلها بالميجا رغم أن وحدة شبكة المستخدم `Bytes`، وتلوّن DISK باللون الساخن لأن القرص شبه ممتلئ. أُعيد فحص الخيار القديم فلم يبق له أثر في الكود. راجع S-152/S-153 وT-40/T-41.

**حدود معروفة:** التحقق الحي من اختيار قرص حقيقي أو «All drives (combined)» ومطابقة السرعات بالميجا أثناء نسخ فعلي وتنبيه الامتلاء في T-40. التطبيق الفعلي لطبقة ملء الشاشة يظهر عند إعادة تشغيل اللعبة فقط، والكشف يعتمد على `QUNS_RUNNING_D3D_FULL_SCREEN`، وقد يعود `QUNS_BUSY` عند تفعيل تحسينات ملء الشاشة في Windows فلا تُضاف الطبقة (وهذا آمن). الإزالة مخصّصة لما سجّله Adawat فقط. التعديلات غير ملتزمة ولم تُنشر ولم يُغلق/يُعد تشغيل Adawat.

---

## 3.17 Smart Focus بالحساس الأساسي، تمرير الحساسات، وتنبيهات العتبات (2026-12-16)

> **الطلب:** (1) اختيار الحساس الأساسي في Smart Focus Slot مع إمكانية إيقاف التدوير التلقائي؛ (2) إصلاح قصّ الحساسات في الشريط الضيق عبر شريط تمرير لمستطيل الحساسات وحده؛ (3) تنبيهات عتبات (حرارة CPU/GPU، ذاكرة، تخزين، إلخ) عبر نظام إشعارات Adawat العلوي.

| الملف | التغيير |
|---|---|
| `Settings.cs` | `SmartFocusSensor { Cpu, Ram, Gpu, Fps, Storage }`، `TaskbarFocusRotate = true`، `TaskbarFocusSensor = Cpu`؛ حقول التنبيهات: `AlertsEnabled = true`، حرارة CPU/GPU مفعّلة 85°/85°، حمل CPU/GPU معطّلان 95%/95%، ذاكرة مستخدمة مفعّلة 90%، ذاكرة حرة معطّلة 1.0 GB، تخزين مستخدم 90% وتخزين حر 5.0 GB معطّلان، FPS منخفض 30 معطّل؛ تحقق `Migrate` لكل الحدود عبر `Limit` ولقيمة `TaskbarFocusSensor` |
| `TaskbarMonitorView.cs` (Smart Focus) | `PrimaryFocusIndex()` (الأساسي إن كان مفعّلاً وإلا أول مفعّل)، `FocusOrder()` (الأساسي أولاً ثم بقية المفعّلة)، `Configure()` يعيد الموضع للأساسي عند تغيير الإعداد ويرفع التثبيت، وعند إيقاف التدوير يثبّت الموضع على الأساسي، و`CycleFocusAndPin` يفتح اللوحة فقط بلا تبديل في الوضع الثابت، و`ResumeFocusAuto`/`UpdateFocusRotation` يحترمان الوضع الثابت، وتلميح الكبسولة يصف الأساسي والتدوير |
| `TaskbarMonitorView.cs` (التمرير) | `CreateSensorViewport`: `_sensorHost` بارتفاع 40 يضم `_sensorClip` و`_sensorStrip` (كبسولة Dock أو كبسولات Glyph فقط) وشريطاً رفيعاً 3px (`_sensorTrack`/`_sensorThumb`) يظهر عند الفائض؛ `FitSensors` يقلّص المنفذ قبل أي طي ويطوي الموسيقى ثم الشبكة فقط إذا نزل المتاح تحت `SensorMinWidth = 56`، ويعيد العرض الكلي بلا زيادة الحجز؛ `UpdateSensorViewport`/`ApplySensorOffset` يحسبان الإزاحة والمقبض؛ العجلة 35% من المنفذ (≥24px) والسحب والمقبض يحرّكون المحتوى داخل الحدود. Smart Focus والشبكة والموسيقى والنقطة و`⋯` خارج التغيير |
| `AlertMonitor.cs` (جديد) | مؤقّت 1s؛ تجاوز مستمر ثانيتين قبل الإطلاق؛ تهدئة 5 دقائق لكل مقياس؛ إعادة تسليح بعد التعافي بهامش؛ تجاهل القيم الفارغة/غير المنتهية؛ المقاييس التسعة مع نصوص واضحة واتباع قرص التخزين المختار أو ALL |
| `AlertNotifier.cs` (جديد) | `AlertNotifier` بطابور و`ShowTest`/`Shutdown`، و`AlertToast` بنفس لغة Hud (`HudBg`/`LineStrong`/`RadiusLarge`/ظل/`Danger`)؛ `Topmost` و`ShowActivated=false` و`MakeToolWindow(clickThrough:false)` بلا تفعيل؛ موضع أعلى منتصف شاشة المؤشر، بقاء 6s، إيقاف عند المرور، إغلاق بالنقر وFade، و`Preview()` للقطة |
| `Program.cs` | `AlertMonitor.Start()` عند الإقلاع، و`AlertMonitor.Stop()` و`AlertNotifier.Shutdown()` ضمن `OnExit` |
| `SettingsWindow.cs` | صفحة **Alerts** جديدة (صفحة 4 من 9) بمفتاح عام وTest alert وشروحات وأقسام Temperatures/Load and memory/Storage/Frame rate؛ لكل مقياس مربع تفعيل ومنزلق حد مع تعطيل بصري عند الإيقاف؛ قسم Smart Focus Slot في Taskbar (Auto-rotate + Primary sensor)؛ تحديث شروح Layout/Storage؛ إضافة كل الحقول إلى Restore Defaults |
| `Snapshots.cs` | `settings-alerts` (4)، `settings-network` (5)، `alert-toast` |

**التحقق:** نجح `dotnet build -c Release --no-restore` في 2026-12-16 بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). لقطات: `taskbar-dock` (760×80) و`taskbar-glyph` (760×80) أظهرتا القصّ داخل حدود مستطيل الحساسات وشريط التمرير الرفيع عند الفائض، و`taskbar-focus` (532×80) سليمة، و`settings-taskbar` (1640×1196) أظهرت قسم Smart Focus Slot، و`settings-alerts` (1640×1196) أظهرت الصفحة الجديدة، و`alert-toast` أظهر البطاقة بالعنوان والتفصيل وأيقونة التحذير. تحقق ساكن S-154…S-156. لم يُعدَّل `settings.json` الحي ولم يُشغَّل/يُغلق Adawat المفتوح.

**حدود معروفة:** التفاعل الحي للتمرير (العجلة/السحب/المقبض) واختيار الأساسي وتشغيل/إيقاف التدوير في T-42؛ وظهور التنبيه الحقيقي أعلى الشاشة والطابور والتهدئة والإيقاف عند المرور في T-43. تنبيهات الحرارة وFPS تحتاج مساعد الحساسات، وتنبيهات التخزين تتبع اختيار القرص في صفحة Taskbar.

---

## 3.18 إخفاء الخيارات التابعة، تلاشي حواف التمرير، ووحدة التخزين الفيزيائية كاملة (2026-12-16)

> **الطلب:** (1) إخفاء الخيارات التي تعتمد على تفعيل وضع/مفتاح حتى يُفعَّل؛ (2) إصلاح القطع الغريب للحساسات الباقية أثناء تمريرها؛ (3) إضافة خيار «وحدة التخزين الكبيرة» الفيزيائية التي تحتوي أكثر من قرص/وحدة لمراقبتها كاملة.

| الملف | التغيير |
|---|---|
| `SettingsWindow.cs` | `ocrOptions` تظهر مع Extract Text (OCR)، و`focusOptions` فقط في تخطيط Smart Focus، و`ramOptions` مع Memory، و`storageOptions` مع Storage read/write، و`overlaySensors` مع النافذة العائمة، و`alertsBody` مع Show Adawat alerts؛ منتقي Storage drive يضيف خيارات `Whole disk` لكل قرص متعدد الوحدات قبل `All drives`، وشروح محدّثة |
| `StorageMetrics.cs` | تجميع الوحدات الجاهزة حسب `DeviceNumber` عبر `PhysicalVolumes()` ومعرفات `PHYS<n>` و`IsPhysicalId`؛ `Selected()`/`Live()` يفهمانها ويجمعان السعات والسرعات؛ `DisplayName` يعيد شارة `NVMe`/`SSD`/`DISK`؛ `PhysicalInfo` يستخرج `(Model, Number)` لكل وحدة؛ «All drives» يبقى مجموع كل الوحدات |
| `Settings.cs` | `Migrate()` يقبل `PHYS<n>` ويحوّله لصيغة قانونية ويصفّر غير الصالح |
| `TaskbarMonitorView.cs` | شريط الحساسات داخل `Canvas` داخل `Border` مقصوص حتى يحتفظ بعرضه الكامل؛ `UpdateSensorMask` يبني قناع شفافية محلياً على `_sensorStrip` بتلاشٍ ~10dip على الحافة ذات المحتوى المخفي فقط ويتحرك مع الإزاحة؛ تسميات/تلميحات التخزين تستخدم `DisplayName` وتذكر «whole disk» |
| `AlertMonitor.cs` / `SensorOverlay.cs` | تسمية تنبيه التخزين تتبع القرص الفيزيائي («Storage NVMe (C:, D:)») وخلية النافذة العائمة تعرض الشارة وتلميح «whole disk» |
| `TaskbarMonitor.cs` / `Snapshots.cs` | `Preview(layout, scroll)` و`PreviewScroll` للقطات تمرير؛ `taskbar-dock-scrolled` و`taskbar-glyph-scrolled` |

**التحقق:** نجح `dotnet build -c Release --no-restore` بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). فحص بكسلات `taskbar-dock-scrolled.png` و`taskbar-glyph-scrolled.png` أكد تدرّج الشفافية 0→255 على الحافتين في التخطيطين، مع بقاء الشبكة والموسيقى خارج المنطقة؛ ولقطة اختبار في الذاكرة لاختيار `PHYS0`/`PHYS1` أظهرت شارة `NVMe` على النافذة العائمة وشريط المهام. أُضيف T-44 للتحقق الحي. لم يُعدَّل `settings.json` الحي ولم يُشغَّل/يُغلق Adawat المفتوح.

**ملاحظة:** لا يوجد خيار في الإعدادات يعتمد على ثيم حرفي (Paper & Ink/Graphite Pro)، لذا فُهم طلب «الخيارات التي تعتمد على تفعيل ثيم معين» على أنه إخفاء الخيارات المعتمدة على تفعيل وضع/مفتاح (التخطيط أو أداة أو ودجت أو تنبيهات).

**حدود معروفة:** يحتاج تأكيد المستخدم في T-44 لظهور/اختفاء الخيارات التابعة حياً، وملمس التلاشي أثناء التمرير الفعلي، واختيار Whole disk ومراقبة السرعات المجمّعة والتنبيه، إضافةً إلى T-42/T-43 السابقين.

---

## 3.19 قائمة قيم الحساسات السريعة من Tray (2026-12-17)

> **الطلب:** زر في قائمة Tray بجوار Settings يفتح قائمة صغيرة تعرض قيم جميع المستشعرات وتختفي بمجرد النقر خارجها.

| الملف | التغيير |
|---|---|
| `SensorPopup.cs` (جديد) | `ContextMenu` صغيرة (`MinWidth=280`, `MaxWidth=380`) بصفوف غير تفاعلية: CPU (الحمل + الحرارة)، Memory (المستخدم/المتاح/النسبة)، GPU (الحمل + الحرارة أو `—`)، FPS، Storage (اسم التخزين + R/W + النسبة)، Network (↓/↑)؛ تحديث كل ثانية عبر `DispatcherTimer` أثناء الفتح، وإغلاق تلقائي بـ`StaysOpen=false` وEscape؛ تُفتح بعد إغلاق قائمة Tray عبر `DispatcherPriority.Background` |
| `Tray.cs` | إضافة `Sensor values` بأيقونة `\uE9D9` قبل `Settings` مباشرة |

**التحقق:** نجح `dotnet build -c Release --no-restore` بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). أُضيف T-45 للتحقق الحي. لم يُعدَّل `settings.json` الحي ولم يُشغَّل/يُغلق Adawat المفتوح.

**حدود معروفة:** يحتاج تأكيد المستخدم في T-45 لفتح القائمة وتحديث القيم والإغلاق بالنقر خارجها/بـEscape والعرض في الثيمين.

---

## 3.20 المراحل 9–11: الترجمة دون إنترنت (الخيار A) (2026-12-17)

> **الطلب:** ترجمة دون إنترنت فقط (لا مزود Online في المنتج) بالخيار A: يُشحن محرك الترجمة والواجهة ومدير الحزم داخل التطبيق بلا نماذج لغوية مسبقة، وينزّل المستخدم حزمة اللغة التي يريدها عند الطلب ثم تعمل الترجمة دون شبكة. ويشمل ذلك المرحلة 9 (نافذة الترجمة)، والمرحلة 10 (ترجمة الشاشة)، والمرحلة 11 (المحرك المحلي وإدارة الحزم)، مع الإعدادات والعجلة السريعة وTray والهجرة واللقطات والتوثيق.

| الملف | التغيير |
|---|---|
| `Adawat.Core/Translation/TranslationContracts.cs` (جديد) | `TranslationRequest`، `ITranslationProvider`، `TranslationException`، `TranslationPackMissingException` (بخاصيتي `SourceCode`/`TargetCode`) |
| `TranslationCatalog.cs` / `TranslationPackData.cs` (جديدان) | 7 لغات (ar, en, fr, de, es, ru, tr) مشتقة من manifest الحزم مع RTL من بيانات الثقافة، و11 حزمة اتجاهية في manifest مدمج (en-ar, ar-en, en-fr, fr-en, en-de, de-en, en-es, es-en, en-ru, ru-en, tr-en) بروابط `Xenova/opus-mt-*` وأحجام وبصمات SHA-256/git-blob-SHA1 وتراخيص (en-de وru-en: CC-BY-4.0، والبقية Apache-2.0) ونسبة Helsinki-NLP OPUS-MT / Xenova |
| `TranslationPackStore.cs` (جديد) | آلة حالات `NotInstalled/Downloading/Verifying/Installed/Failed`؛ تنزيل عند الطلب مع Range واستئناف `.downloads\<id>\<file>.part` وتقدّم بالبايت وحدث `Changed` مخفف؛ تحقق SHA-256 للملفات وgit-blob-SHA1 لـ`tokenizer.json`؛ نقل ذري إلى `%LOCALAPPDATA%\Adawat\Translation\Models\<packId>` مع `installed.json`؛ إلغاء/حذف/مسح الجزئيات؛ الاستخدام دون إنترنت بعد التثبيت |
| `TranslationService.cs` (جديد) | `TranslateAsync`/`TranslateBatchAsync` فوق `ITranslationProvider` مع ذاكرة مؤقتة 600 مدخلاً و`Shutdown`، و`TranslationRuntime` كنقطة وصول واحدة (`Packs`, `Shared`, `Shutdown`) |
| `MarianTokenizer.cs` (جديد) | قارئ `tokenizer.json` ومحلل SentencePiece Unigram/Viterbi بلا اعتماديات: `▁` وتقسيم المسافات و`</s>`/`<pad>`/`<unk>` وتنظيف الإخراج قبل الترقيم؛ طوبق خرجه مع tokenizer الحقيقي لـen-ar |
| `OfflineTranslationProvider.cs` (جديد) | جلسات ONNX Runtime كسولة لكل حزمة؛ مشفر `input_ids`/`attention_mask` ← `last_hidden_state` وفك تشفير مدمج `decoder_model_merged_int8.onnx` بحلقة جشعة مع `past_key_values` و`use_cache_branch` وإعادة استخدام كاش الانتباه المتصالب من الخطوة 0 وكاش وهمي غير صفري أول مرة؛ ترجمة سطراً بسطر وتقسيم عند 384 رمزاً وحد 400 رمز جديد؛ فحص إلغاء وتنظيف جلسات عند `Shutdown` |
| `windows/lib/OnnxRuntime/` (جديد) | ONNX Runtime 1.20.1: `Microsoft.ML.OnnxRuntime.dll` (210,488 بايت) و`win-x64/onnxruntime.dll` و`win-arm64/onnxruntime.dll` و`LICENSE.txt` و`ThirdPartyNotices.txt` |
| `Adawat.Core.csproj` | مرجع ONNX Runtime المضمّن ونسخ المكتبة الأصلية حسب `RuntimeIdentifier` وملفَّي الترخيص إلى `Licenses\ONNX-Runtime-*.txt` في المخرجات |
| `Settings.cs` | `TranslationSource="en"` و`TranslationTarget="ar"`؛ `translate` و`screen_translate` ضمن `EnabledQuickTools` الافتراضية؛ هجرة `QuickToolsVersion<2` تضيفهما دون إعادة تفعيل ما أطفأه المستخدم؛ تطبيع أكواد اللغات في `Migrate` |
| `TranslationWindow.cs` (جديد) | نافذة مضغوطة بعرض 480px: منتقيا اللغة المصدر/الهدف مشتقان من manifest (الهدف مقصور على الاتجاهات المتاحة)، عنوانا From/To عائمان على الحافة بلا مساحة إضافية، زر تبديل يعكس الاتجاه والنصين، مربعا إدخال/إخراج بارتفاع 100–160px، مربع الناتج RTL تلقائياً حسب لغة الهدف مع زر RTL/LTR يخصّه وحده ومربع المصدر يتبع لغة المصدر، Translate (وCtrl+Enter) وCopy وClear وCancel، شريط حالة/تقدّم/خطأ، تنزيل/استئناف الحزمة من داخل النافذة وإعادة الترجمة تلقائياً بعد التثبيت، رسالة واضحة للزوج غير المدعوم أو الحزمة غير المثبتة، وتسخين الحزمة المثبتة في الخلفية؛ بلا شرح توضيحي طويل أو زر Manage languages |
| `SettingsWindow.cs` | صفحة 9 **Translation**: الزوج الافتراضي، قائمة الحزم الإحدى عشرة بحالة كل حزمة (غير مثبتة/تنزيل مع نسبة وحجم/تحقق/مثبتة مع الترخيص والنسبة/فشل) وأزرار Download/Resume وCancel وDelete مع تأكيد الحذف ومنع الحذف أثناء التنزيل/التحقق، ملخص المثبت والمساحة ومسار التخزين، شرح عدم الاتصال؛ إضافة translate/screen_translate إلى صفحة Tools وإلى Restore Defaults مع إعادة ضبط حقول الترجمة؛ إلغاء الاشتراك في `Changed` عند تفريغ الصفحة؛ إصلاح تسمية نص الزر (آخر `TextBlock` بدل الأول) |
| `ScreenTranslateOverlayWindow.cs` (جديد) | لقطة الشاشة عبر `ScreenCapture` ثم OCR عبر `ScreenTextExtractor.ExtractAsync` (لغة المصدر إن توفرت وإلا auto)، تحويل صناديق الأسطر إلى DIP، ترجمة دفعة واحدة عبر `TranslateBatchAsync`، عرض كل ترجمة بجوار السطر الأصلي باتجاه RTL/LTR حسب الهدف، شريط أدوات (منتقيا الزوج، تبديل، حالة، نسخ الكل، إغلاق، إعادة ترجمة عند تغيير الزوج)، نقر السطر ينسخه، Escape/زر الإغلاق/النقر الأيمن يغلق دون تعديل الشاشة، ودعوة لتنزيل الحزمة مع فتح Settings ← Translation |
| `ScreenTextExtractor.cs` | `ExtractAsync` يقبل `CancellationToken` لإيقاف OCR عند إغلاق الترجمة |
| `QuickWheelWindow.cs` / `Tray.cs` / `Program.cs` | أداتا `translate` و`screen_translate` في العجلة السريعة؛ Translate وTranslate Screen في قائمة Tray؛ `Step("translation", TranslationRuntime.Shutdown)` في `OnExit` |
| `Snapshots.cs` | `translation` (نافذة الترجمة) و`settings-translation` (Settings ← Translation) |
| `Docs/THIRD-PARTY-NOTICES.md` | إضافة ONNX Runtime (MIT) وملفاته المضمّنة، وOPUS-MT/Helsinki-NLP (Apache-2.0 عدا en-de/ru-en بـCC-BY-4.0) وروابط النماذج، وتوضيح أن التطبيق لا يشحن أي نموذج |

**التحقق:** نجح `dotnet build -c Release --no-restore` في 2026-12-17 بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط)، ونُسخت `Microsoft.ML.OnnxRuntime.dll` و`onnxruntime.dll` وملفَّا الترخيص إلى مخرجات Release. جرى اختبار برنامج تحقق مرجع `Adawat.Core.dll` مع ملفات نموذج en→ar الحقيقية المنزَّلة مؤقتاً (غير مضمّنة): ترجم "Hello world"→"العالم"، و"The weather is nice today."→"الطقس لطيف اليوم"، و"Where is the nearest hospital?"→"أين هو أقرب مستشفى؟"، و"Please turn off the lights and open the window."→"من فضلك أطفئ الأنوار وافتح النافذة"؛ أول تحميل ~3.4s ثم ~0.3–0.7s للسطر، والذاكرة المؤقتة ~1ms، والإلغاء يرفع `OperationCanceledException`، والحزمة غير المثبتة ترفع `TranslationPackMissingException`، و`Shutdown` نظيف. وجرى اختبار مدير الحزم فعلياً عبر خادم محلي يدعم Range وملفات en-ar الحقيقية: الإلغاء عند ~20MB يترك جزئياً ~20MB، والاستئناف يكمل 117,229,234 بايت ويتحقق من البصمات (SHA-256 للملفات وgit-blob-SHA1 لـtokenizer) ثم يثبّت الحزمة ويحذف مجلد التنزيل المؤقت، وطابقت بصمات manifest الملفات الحقيقية، وبصمة خاطئة فشلت برسالة Checksum mismatch وحذفت الجزئي. ولقطتا `translation` و`settings-translation` أظهرتا النافذة والصفحة بالعناوين والأزرار الصحيحة بعد إصلاح تسمية الزر. تحققات S-157…S-162 وT-46. لم يُعدَّل `settings.json` الحي ولم يُشغَّل/يُغلق Adawat المفتوح.

**حدود معروفة:** لا مزود Online ولا كشف تلقائي للغة (بقرار الخيار A)؛ الاتجاهات المتاحة 11 فقط؛ الترجمة سطراً بسطر بلا سياق بين الأسطر؛ نماذج int8 قد تختلف جودة صياغتها؛ ترجمة الشاشة تعتمد على حزمة OCR للغة المصدر في Windows؛ جرى الاختبار الفعلي للنموذج على en-ar فقط وبقيت الحزم العشر الأخرى متحققة بالـmanifest دون اختبار نموذج كامل؛ التنزيل الفعلي من Hugging Face عبر الواجهة وترجمة الشاشة الحيان بانتظار T-46.

---

## 3.21 تبسيط العجلة السريعة: أيقونات فقط بحشوة متوازنة (2026-12-17)

> **الطلب:** حلّ ازدحام العجلة السريعة بحذف التسمية التي تحت الأيقونة وترك اسم الأداة الذي يظهر في المنتصف عند التأشير، مع حشوة بسيطة ومتوازنة بحيث لا تلتصق الأيقونات بالحواف.

| الملف | التغيير |
|---|---|
| `Wheel/QuickWheelWindow.cs` | استُبدلت `RenderLabel` بـ`RenderIcon`: بلاطة `36×36` بحشوة `8` وحجم أيقونة متكيّف (`16.5` عند أكثر من 9 أدوات، `18` حتى 6، `20` لما دونها) متمركزة أفقياً وعمودياً في البتلة بلا عنوان تحتها؛ بقاء اسم الأداة في كبسولة المنتصف عند التأشير مع زيادة حشوتها إلى `(10,7,10,7)`؛ إضافة `Preview`/`Make` لرسم العجلة في اللقطات |
| `Snapshots.cs` | إضافة `quick-wheel` و`quick-wheel-hover` (تأشير على «Translate Screen») |

**التحقق:** نجح `dotnet build -c Release --no-restore` بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). لقطتا `quick-wheel` و`quick-wheel-hover` (600×600) أظهرتا 12 بتلة بأيقونات متمركزة فقط بلا قصّ أو التصاق بالحواف، و«Translate Screen» في سطرين داخل كبسولة المنتصف. تحقق ساكن S-163 واختبار حي T-47. لم يُعدَّل `settings.json` الحي ولم يُشغَّل/يُغلق Adawat المفتوح.

**حدود معروفة:** يحتاج تأكيد المستخدم في T-47 (المرور الحقيقي بالفأرة/الأسهم، تعطيل بعض الأدوات، الثيمان والوضعان الفاتح/الداكن وDPI مختلف).

---

## 3.22 تبسيط نافذة الترجمة واتجاه الناتج واللغات المشتقة من المصدر (2026-12-17)

> **الطلب:** جعل مربع النص المترجَم RTL تلقائياً مع زر يقلبه دون التأثير في مربع اللغة/النص المصدر، واشتقاق اللغات والاتجاهات من مصدر البيانات بدل قائمة ثابتة، وإبقاء عنوانَي From/To دون أن يحجزا مساحة، وإزالة النص التوضيحي وزر Manage languages… وتصغير النافذة وجعل محتواها أكثر إحكاماً، مع معالجة بطء الترجمة.

| الملف | التغيير |
|---|---|
| `TranslationWindow.cs` | العرض 480px وحشوة الجسم `(14,10,14,10)` ومربعا النص 100–160px؛ إزالة النص التوضيحي وزر Manage languages…؛ عنوانا From/To كـ`TextBlock` صغير بخلفية السطح فوق الحافة العلوية للمنتقيين في خلايا `Grid` نفسها بلا أعمدة إضافية؛ زر RTL/LTR في الشريط السفلي يقلب `outputBox` وحده ويُعاد إلى التلقائي عند تغيير الزوج/التبديل، و`sourceBox` يتبع لغة المصدر فقط؛ إعادة بناء قائمة الهدف حسب المصدر؛ `WarmupCurrent` عند الفتح وتغيير الزوج والتبديل |
| `TranslationCatalog.cs` | `Languages` و`SourceLanguages` و`TargetLanguages(source)` مشتقة من `TranslationPackData.Packs`؛ الأسماء وRTL من `CultureInfo` مع بديل بالرمز الكبير عند غياب الثقافة؛ `NormalizePair`/`CanSwap` للأزواج الصالحة |
| `SettingsWindow.cs` / `ScreenTranslateOverlayWindow.cs` | المنتقيان في صفحة Translation وفي شريط ترجمة الشاشة يستخدمان اللغات المصدرية والاتجاهات المشتقة، ويُعاد بناء منتقي الهدف عند تغيير المصدر/التبديل، ويُعطَّل زر التبديل عند غياب الاتجاه المعاكس |
| `OfflineTranslationProvider.cs` / `TranslationService.cs` / `TranslationContracts.cs` | `WarmupAsync` وتحميل الجلسات داخل `Task.Run`؛ إعادة استخدام كاش الانتباه المتصالب من الخطوة 0 بدل نسخه كل رمز؛ `ExecutionMode=ORT_SEQUENTIAL` و`IntraOpNumThreads=min(ProcessorCount-1,8)`؛ argmax من `DenseTensor` مباشرة؛ تسخين الحزمة المثبتة |
| `UI.cs` | `ToolWindow.BodyPadding` لضبط حشوة جسم النافذة |

**التحقق:** نجح `dotnet build -c Release --no-restore` بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). برنامج تحقق مرجع مع ملفات en-ar الحقيقية المثبتة محلياً: النتائج الأربع المتوقعة مطابقة، والتسخين ~2205ms ثم 262–641ms للسطر، والنص متعدد الأسطر جرى تقسيمه على سطرين، والذاكرة المؤقتة 0ms، وطبع الكتالوج المشتق 7 لغات واتجاهاتها حسب المصدر. لقطة `translation` (480px) أظهرت النافذة بلا شرح أو Manage languages، مع From/To العائمين وزر RTL ومربعي النص؛ و`settings-translation` أظهرت الصفحة سليمة. تحقق ساكن S-164 وT-46 المحدّث. لم يُعدَّل `settings.json` الحي ولم يُشغَّل/يُغلق Adawat المفتوح.

**حدود معروفة:** الترجمة ما زالت سطراً بسطر وجشعة على CPU (لا GPU/DirectML ولا batch بين الأسطر)؛ 7 لغات و11 اتجاهاً فقط هي المضمنة في manifest حالياً؛ زر RTL/LTR يخص مربع الناتج وحده كما طُلب، ولا يغيّر اتجاه واجهة النافذة كاملة.

---

## 3.23 صندوق الترجمة الحي وتصحيح اتجاه الناتج وأيقونات العجلة وقائمة الحساسات (2026-12-17)

> **تحديث لاحق:** استُبدل الالتقاط بالـ`Opacity` وتحديث الصندوق المستمر ووضع Live Box المباشر بما في القسم 3.24 أدناه (إخفاء متزامن، تجميع الفقرات، التحديث عند الحركة/تغيّر المحتوى فقط، وشاشة Translate باختيار الوضع مع Select Region).

> **الطلب:** (1) صندوق ترجمة حي شبه شفاف داخل شاشة Translate يترجم باستمرار ما تحته، قابل للسحب وتغيير الحجم وغير معطِّل للشاشة؛ (2) زر RTL/LTR يقلب مربع الناتج كله لا النص وحده؛ (3) أيقونات مختلفة لـExtract Text وTranslate في العجلة السريعة؛ (4) النقر الأيسر على مستطيل الحساسات في شريط المهام يفتح قائمة القيم كاملة؛ (5) إعادة تصميم القائمة وإزالة عنوان «Sensors».

| الملف | التغيير |
|---|---|
| `LiveTranslateBoxWindow.cs` (جديد) | نافذة شبه شفافة `Topmost` وغير مفعِّلة (`MakeToolWindow`) بلا إطار نظام، شريط علوي للسحب (الزوج، الحالة، Live، Copy، Close)، مقبض تغيير حجم أسفل اليمين، `TextBox` للقراءة باتجاه تلقائي حسب الهدف؛ حلقة غير متزامنة (~650ms) تلتقط منطقة النافذة فقط من سطح المكتب عبر `ScreenCapture.CaptureRegion`، وتقارن بصمة شبكية `BuildFingerprint`/`HasMeaningfulChange` فلا تعيد OCR/الترجمة إلا عند تغيّر فعلي؛ تسخين الحزمة ثم `TranslateBatchAsync` عبر المحرك المحلي؛ استثناء النافذة من الالتقاط عبر `SetWindowDisplayAffinity` وإخفاء مؤقت عند عدم الدعم؛ إلغاء عند الإغلاق |
| `ScreenTranslateOverlayWindow.cs` | زر Live Box يبدّل وضع التحديد؛ مستطيل تحديد بلون التمييز؛ السحب أقل من 140×64 يلغى، وEsc/النقر الأيمن يخرجان من وضع التحديد؛ التحقق من تثبيت الحزمة قبل الإطلاق؛ تحويل التحديد إلى بكسلات الشاشة الفعلية مع إزاحة الشاشة الافتراضية، ثم إغلاق الشاشة وفتح `LiveTranslateBoxWindow` عند الحدود الدقيقة؛ بقاء النقر على الأسطر والنسخ والإغلاق العادي |
| `Native.cs` / `ScreenCapture.cs` | `SetWindowDisplayAffinity` مع `WDA_EXCLUDEFROMCAPTURE=0x11` و`DwmFlush`؛ `CaptureRegion(x,y,w,h)` عبر `BitBlt` مع `CAPTUREBLT` |
| `TranslationWindow.cs` | تغليف `outputBox` بـ`outputFrame` وتطبيق `FlowDirection` على الاثنين معاً ليعكس الزر مربع الناتج كاملاً (المحاذاة والالتفاف وشريط التمرير)؛ `TextAlignment.Left` كبداية بادئة تنعكس مع RTL؛ `sourceBox` يتبع لغة المصدر فقط |
| `Catalog.cs` / `Wheel/QuickWheelWindow.cs` | `TextScan = "\uEE6F"` لـExtract Text (إطار مسح)، Fix Layout `\uE765` (لوحة مفاتيح)، وبقاء Translate `\uE8C1` وTranslate Screen `\uE774`؛ أيقونات متمايزة في العجلة |
| `TaskbarMonitorView.cs` | تمييز النقر من السحب في `_sensorHost` عبر `MinimumHorizontalDragDistance/VerticalDragDistance`: النقر الأيسر بلا حركة يفتح `SensorPopup.Show()`، والسحب يستمر في تمرير الحساسات، والمقبض منفصل؛ النقر الأيسر على Smart Focus يفتح القائمة، ويمين الفأرة يعيد التمرير التلقائي، والعجلة تدوّر وتثبّت، والتحويم يعرض لوحة التركيز؛ تحديث التلميح |
| `SensorPopup.cs` | إزالة العنوان والفاصل، وبناء صفوف كبطاقات `Surface2` بشارة أيقونة 30×30 وتسمية وقيمة قابلة للالتفاف داخل قالب `MenuItem` بلا صفّ أيقونات؛ الحفاظ على `ContextMenu` للإغلاق خارجياً وبـEscape، وتحديث كل ثانية، و`Preview()` للقطات |
| `Snapshots.cs` | إضافة `sensor-popup` و`live-box` |

**التحقق:** نجح `dotnet build -c Release --no-restore` في 2026-12-17 بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). لقطتا `quick-wheel` و`quick-wheel-hover` أظهرتا أيقونة Extract Text الجديدة (إطار مسح) منفصلة عن Translate (A字) وFix Layout (لوحة مفاتيح)، و`sensor-popup` أظهرت الصفوف الست الجديدة بلا عنوان، و`live-box` أظهرت الصندوق الشبه شفاف بالشريط العلوي والحالة Live ونصاً عربياً RTL ومقبض الحجم، و`translation`/`settings-translation` بقيتا سليمتين. اختبار WPF مستقل أكّد انعكاس `TextAlignment.Left` مع RTL. تحقق ساكن S-165 واختبار حي T-48. لم يُعدَّل `settings.json` الحي ولم يُشغَّل/يُغلق Adawat المفتوح.

**حدود معروفة:** الصندوق الحي يحتاج حزمة لغة مثبتة وحزمة OCR لغة المصدر؛ الترجمة ما تزال سطراً بسطر وجشعة على CPU؛ يتطلب Windows 10 2004+ لاستثناء الالتقاط وإلا يُستخدم الإخفاء اللحظي؛ الصندوق للقراءة والنسخ لا للتحرير؛ الاختبار الحي (السحب/الحجم/الاستمرارية/تداخل النوافذ وDPI/الثيمين) في T-48.

---

## 3.24 إصلاح التقاط الصندوق الحي وترجمته بالفقرات، وشاشة Translate باختيار الوضع وترجمة المنطقة المحددة (2026-12-17)

> **الطلب:** (1) ترجمة الصندوق الحي غير دقيقة؛ (2) ألا يترجم الصندوق باستمرار بل فقط عند تغيّر موضعه أو تغيّر المحتوى تحته؛ (3) أن تفتح شاشة Translate بانتظار اختيار المستخدم بين ثلاثة خيارات: ترجمة الشاشة كاملة، الصندوق الحي، وخيار جديد لتحديد مستطيل وترجمة منطقته فقط ببساطة بدل قراءة الشاشة كلها.

| الملف | التغيير |
|---|---|
| `LiveTranslateBoxWindow.cs` | نافذة غير طبقية معتمة (`AllowsTransparency=false`، `Background=Theme.Surface`) يستثنيها `SetWindowDisplayAffinity` مباشرة، وتُرسم لقطة سطح المكتب الملتقطة تحتها كخلفية داخلية (`ImageBrush`) تحت تظليل `Surface` شبه الشفاف (`0xD2`) لمظهر شبه شفاف بلا Acrylic ولا `SetWindowRgn` ولا إخفاء/إظهار دوري؛ تُفرَّغ الخلفية أثناء السحب/التحجيم وتُحدَّث من الالتقاط التالي؛ الإبقاء على الإخفاء المتزامن كبديل فقط عند فشل WDA؛ حد أدنى 220×96 DIP مفروض في `PlaceWindow` ومقيّد داخل الشاشة الافتراضية؛ الحلقة 700ms مع إعادة ضبط `_lastGrid` عند انتهاء السحب/التحجيم؛ تجميع أسطر OCR في فقرات عبر `GroupIntoParagraphs` ومقارنة النص المطبَّع عبر `NormalizeForCompare` قبل `TranslateBatchAsync`، وعرض الفقرات مفصولة بسطرين |
| `ScreenTextExtractor.cs` | إضافة `GroupIntoParagraphs(regions, sourceRtl)` و`SameParagraph` (تجاور رأسي وتراكب أفقي وتقارب حافة البداية حسب اتجاه المصدر) لتجميع الأسطر الملتفة في فقرة واحدة |
| `ScreenTranslateOverlayWindow.cs` | مراحل `Choose/FullScreen/LiveSelect/RegionSelect/RegionBusy`؛ بطاقة اختيار الوضع (`BuildChooser`) عند الفتح بلا OCR؛ خيار **Select Region** بسحب مستطيل (حد أدنى 30×20) وقصّ `CroppedBitmap` من اللقطة السابقة للفتح وترجمة المنطقة فقط ثم إغلاق الشاشة وفتح بطاقة النتيجة؛ رسالة وإعادة تحديد عند غياب النص/فشل الحزمة؛ إلغاء عمل Full Screen الجاري عند بدء التحديد واستئنافه عند إلغاء التحديد دون نتائج؛ إخفاء البطاقة أثناء رسالة الحزمة وإعادتها عند تغيير الزوج؛ بقاء Full Screen وصناديق الترجمة وCopy All وLive Box |
| `RegionTranslateWindow.cs` (جديد) | بطاقة نتيجة مبسطة `Topmost` بلا إطار، رأس قابل للسحب يعرض الزوج وزرَّي Copy/Close، مربع نص للقراءة باتجاه تلقائي RTL/LTR مع تمرير، إغلاق بـEsc، و`Preview()` |
| `Native.cs` | إضافة `SW_SHOWNOACTIVATE = 8` |
| `Snapshots.cs` | إضافة `screen-translate-modes` و`region-translation` |

**التحقق:** نجح `dotnet build -c Release --no-restore` في 2026-12-17 بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). برنامج اختبار WPF/WinForms مستقل أثبت أن `SetWindowDisplayAffinity` يعيد False على نافذة WPF شفافة، وأن النافذة غير الطبقية تعيد True له وأن `BitBlt` يلتقط ما تحتها (اللون الأزرق `#0078FF`) رغم ظهورها، فلا حاجة لإخفاء/إظهار دوري؛ كما أثبت أن `ShowWindow(SW_HIDE)`/`SW_SHOWNOACTIVATE` يخفيان ويعيدان فوراً كبديل. وأظهر اختبار Acrylic (`SetWindowCompositionAttribute`) مع `SetWindowRgn` أن المحتوى شبه الشفاف على نافذة غير طبقية يُسوَّى إلى لون فاتح معتم على Windows 10 وأن المسار عُلِّق (شكوى المستخدم: المربع صار أبيض ويعلّق)، فأُزيل Acrylic و`SetWindowRgn` وأُبقيت النافذة المعتمة مع خلفية الالتقاط الداخلية تحت التظليل. لقطة `screen-translate-modes` أظهرت بطاقة Translate Screen بالخيارات الثلاثة، و`region-translation` أظهرت بطاقة النتيجة بالعربية RTL والزوج اللغوي وأزرار Copy/Close، و`live-box` بقيت سليمة. تحقق ساكن S-166 واختبار حي T-49. لم يُعدَّل `settings.json` الحي ولم يُشغَّل/يُغلق Adawat المفتوح.

**حدود معروفة:** الصندوق الحي يحتاج حزمة لغة مثبتة وحزمة OCR للغة المصدر، ويقارن بصمة كل 700ms (خفيفة) ولا يعيد OCR/الترجمة إلا عند تغيّر فعلي أو انتهاء حركة؛ نافذته معتمة وخلفيته الداخلية لقطة سطح المكتب تحته من آخر التقاط (تتأخر حتى ~700ms عن المحتوى المتحرك) وتُفرَّغ أثناء السحب/التحجيم؛ وعلى الأنظمة التي يفشل فيها استثناء الالتقاط يُستخدم الإخفاء المتزامن البديل؛ الحد الأدنى للصندوق 220×96 DIP يوسّع التحديد الصغير تلقائياً داخل حدود الشاشة؛ تجميع الفقرات heuristic قد يدمج سطرين قريبين من فقرتين مختلفتين؛ النتيجة في Select Region بطاقة مستقلة لا تستبدل النص في مكانه؛ الترجمة ما زالت جشعة على CPU؛ الاختبار الحي (الدقة، عدم الالتقاط الذاتي، عدم الرعشة، عدم البياض/التعليق، ظهور النص عند التحديد الصغير، التحديث عند الحركة/التغيّر فقط، اختيار الوضع، وترجمة منطقة محددة) في T-49.

---

## 3.25 النسخ الاحتياطي الشامل والاستعادة والنسخ التلقائي (2026-12-18)

> **الطلب:** «هل تقدر تعمل نسخه احتياطيه ام لا طبعا يكون شامل» — نظام نسخ احتياطي شامل لكل بيانات Adawat مع إمكانية الاستعادة والنسخ التلقائي.

| الملف | التغيير |
|---|---|
| `Adawat.Core/Backup/BackupService.cs` (جديد) | `BackupService` بجذور قابلة للحقن (`appDataRoot` و`localRoot`)؛ `Describe` للملخص؛ `CreateAsync` بضغط `Fastest` وSHA-256 وحجم لكل مدخل وmanifest `adawat-backup` v1 وكتابة إلى `.tmp` ثم نقل ذري؛ `Inspect` يتحقق من الصيغة والإصدار والمسارات وعدم التكرار وتطابق الملخص؛ `RestoreAsync` يؤقّت ويتحقق من الحجم والبصمة لكل مدخل قبل أي تعديل، ثم ينشئ نسخة أمان اختيارية ويستبدل الفئات الموجودة في manifest فقط ويُبقي المستبعدات (`WebView2`، `adawat.log*`، `debug-drag`، `Backups`، `.downloads`، `*.part`)؛ استبعادات النسخ: السجلات و`WebView2` و`debug-drag` و`Backups` و`*.tmp`/`*.tmp-*` و`.downloads` و`*.part`؛ `BackupProgress` بمراحل `inspecting`/`safety`/`compressing`/`verifying`/`applying`/`done` |
| `Adawat.Core/Backup/BackupRuntime.cs` (جديد) | الخدمة والمجلد الافتراضي `Documents\Adawat Backups` مع `Use`/`Reset` للاختبارات؛ `IsRestoring`؛ أسماء النسخ التلقائية `Adawat-auto-YYYYMMDD-HHMMSS.zip` ونسخة الأمان `pre-restore-...zip`؛ `IsAutoBackupDue` و`AutoBackupsToPrune` |
| `AutoBackup.cs` (جديد) | مؤقتان (بعد 20 ثانية من التشغيل ثم كل ساعة)، استحقاق التكرار، كتابة `Adawat-auto-...zip` إلى مجلد النسخ، تقليم الأقدم فوق حد Keep، تحديث `BackupLastAutoUtc` والحفظ على خيط الواجهة، `Changed` لتحديث الصفحة، تسجيل الفشل، و`Suspend`/`Resume`/`WaitForIdleAsync` للاستعادة |
| `AppRestart.cs` (جديد) و`Program.cs` | تشغيل `AutoBackup.Start()`/`Stop()`؛ `Restart()` يبدأ `Environment.ProcessPath --restart` (أو `dotnet Adawat.dll --restart`) ثم `Shutdown()`؛ `--restart` ينتظر خُطّاف المثيل الواحد حتى 60 ثانية (بما فيه `AbandonedMutexException`) |
| `Settings.cs` | حقول `BackupIncludeModels=true` و`BackupAutoEnabled=false` و`BackupAutoDays=7` (1/7/30) و`BackupAutoKeep=5` (1–50) و`BackupLastAutoUtc`؛ تطبيع في `Migrate`؛ تجاهل `Save()` أثناء `BackupRuntime.IsRestoring` |
| `SettingsWindow.cs` | صفحة **Backup** جديدة (فهرس 10، `\uE74E`) بعد Translation: ملخص الفئات الثلاث، تضمين النماذج، **Create Backup…** مع شريط تقدّم وحالة، **Open Backups Folder**، **Restore Backup…** بتأكيد ثم نسخة أمان ثم استعادة وإعادة تشغيل تلقائية بعد 1.6 ثانية، وقسم **Automatic backups** (تفعيل، Daily/Weekly/Monthly، Keep 3/5/10/20، حالة آخر نسخة، تعطيل الخيارات أثناء العمل)؛ إعادة الافتراضيات في General |
| `Snapshots.cs` | إضافة `"settings-backup" => SettingsWindow.Make(10)` |

**التحقق:** نجح `dotnet build -c Release --no-restore` في 2026-12-18 بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). اختبار النواة المستقل بجذور مؤقتة مرّ بكل الفحوص: إنشاء أرشيف كامل من 26 ملفاً عبر الفئات الثلاث ثم 16 بلا نماذج، استبعاد السجلات/الكاشات/المؤقتات/التنزيلات الجزئية/`Backups`، `Inspect`، رفض التلاعب بنفس الحجم والمدخل غير المدرج والملف الناقص وغير ZIP وبلا manifest وtraversal والمسار المطلق والإصدار الأحدث والصيغة الخاطئة والملخص غير المطابق دون تغيير البيانات أو كتابة نسخة أمان، ثم استعادة كاملة بعد تغيير/إضافة/حذف ملفات أعادت البيانات بايت-ببايت وأزالت الإضافات وأبقت المستبعدات وكتبت نسخة أمان بالحالة السابقة، استعادة نسخة بلا نماذج أبقت النماذج الحالية، فئة بصفر ملفات نظّفت فئتها فقط، اختبارات الاستحقاق والأسماء والتقليم، و`Use`/`Reset`، واختبار إعدادات مستقل أكد تطبيع الحقول الافتراضية وحفظها وتجاهل `Save()` أثناء الاستعادة. لقطة `settings-backup` أظهرت صفحة Backup بعنوانها وملخص الفئات ومربع تضمين النماذج والأزرار وقسمي Restore وAutomatic backups. لم تُكتب `settings.json` الحي من الاختبارات أو اللقطة، ولم يُغلق/يُعاد تشغيل Adawat. تحقق ساكن S-168 واختبار حي T-51.

**حدود معروفة:** الاستعادة تتطلب إعادة تشغيل Adawat (تلقائية بعد نجاح الاستعادة) وقد تبقى نافذة أخرى مفتوحة تحمل بيانات قديمة في الذاكرة إن كُتبت بعد الاستعادة وقبل الإغلاق (تُعطَّل كتابة الإعدادات والنسخ التلقائي أثناء ذلك)؛ النماذج المضمّنة تجعل النسخة كبيرة (~224MB حالياً في الاختبار) والنسخ التلقائي يكتب نسخة جديدة كل فترة التكرار ويحذف الأقدم فوق حد Keep؛ نسخة الأمان تُضمّن النماذج دائماً؛ النسخ التلقائي خيار غير مفعّل افتراضياً (يُفعَّل من Settings ← Backup)؛ الاستعادة تستبدل محتوى الفئات الموجودة في الأرشيف بالكامل (بما فيه إزالة الملفات المضافة بعد النسخة) وتبقي `WebView2` والسجلات والتنزيلات الجزئية؛ الاستعادة لا تتوقف إن تعذّر بدء العملية الجديدة فتُغلق النسخة الحالية وتُسجَّل المشكلة؛ الاختبار الحي في T-51.

---

## 3.26 إصلاح قراءة بيانات الرفع، ونافذة البرامج المتصلة بالإنترنت وحجبها (2026-12-18)

> **الطلب:** التحقق من أن بيانات الرفع تُقرأ وتُعرض بشكل صحيح في شريط المهام وإصلاح أي خلل، ثم إضافة ميزة تعرض البرامج التي تتصل بالإنترنت حالياً مع خيار حجب اتصالها (بصلاحيات مدير عند الحاجة).

| الملف | التغيير |
|---|---|
| `Adawat.Core/NetworkUsage.cs` | تصحيح `MibIfRow2` ليطابق `MIB_IF_ROW2` الأصلية: بعد `ReceiveLinkSpeed` تأتي `InOctets` ثم `InUcastPkts` و`InNUcastPkts` و`InDiscards` و`InErrors` و`InUnknownProtos` و`InUcastOctets` و`InMulticastOctets` و`InBroadcastOctets` ثم `OutOctets` ثم `OutUcastPkts` و`OutNUcastPkts` و`OutDiscards` و`OutErrors` و`OutUcastOctets` و`OutMulticastOctets` و`OutBroadcastOctets` ثم `OutQLen`؛ الحجم 1352 وحذف الحقلين الوهميين؛ كان `OutOctets` يقرأ `InUcastPkts` (حزم الواردة) بدل بايتات الإرسال |
| `Adawat.Core/NetworkPrograms.cs` (جديد) | `NetworkProgramScanner.Snapshot()` يقرأ `GetExtendedTcpTable`/`GetExtendedUdpTable` (IPv4/IPv6، نمط المالك PID)، يتجاهل `Closed/TimeWait/DeleteTcb` وloopback، يستخرج مسار العملية بـ`QueryFullProcessImageName`، ويجمع حسب مسار التنفيذ في `NetworkProgramInfo` مع عدّادات TCP/UDP والنشط؛ `MergeBlocked` يضيف المسارات المحجوبة غير المتصلة؛ `NetworkEndpoint` وتنسيق العناوين |
| `Adawat.Core/Firewall/FirewallManager.cs` (جديد) | إدارة قواعد جدار الحماية عبر COM ‏`HNetCfg.FwPolicy2`/`HNetCfg.FWRule`: قاعدة صادرة حجب لكل مسار تنفيذي باسم حتمي `Adawat Block - <اسم> <12 حرف SHA-256 من المسار>`، كل الملفات الشخصية والبروتوكولات والواجهات (`InterfaceTypes="All"`)، `list`/`block`/`unblock` مع `FirewallResponse` وقائمة المسارات المحجوبة؛ القراءة دون صلاحيات مدير، وتعديل القواعد يتطلب Elevation؛ `ExecuteRequestFile`/`WriteResponseFile` لتبادل JSON مع المساعد المرتفع |
| `Adawat.App/FirewallClient.cs` (جديد) | `ApplyAsync` يكتب الطلب في مجلد مؤقت فريد ويشغّل العملية نفسها بـ`--firewall-helper <req> <res>` و`Verb="runas"` (يدعم `dotnet`) وينتظر حتى دقيقتين ثم يقرأ الرد ويحذف المؤقت؛ يعالج إلغاء UAC ورفض الصلاحية والمهلة برسائل واضحة |
| `Adawat.App/Program.cs` | اعتراض `--firewall-helper` قبل قفل المثيل الواحد وWPF وتنفيذ الطلب وكتابة ملف الاستجابة (0 نجاح، 1 فشل، 2 وسائط ناقصة) |
| `Adawat.App/NetworkProgramsWindow.cs` (جديد) | نافذة `ToolWindow` بها ملخص البرامج/الاتصالات/المحجوب وتحديث كل ثانيتين ومربع تصفية بالاسم/PID/العنوان/المنفذ وصفوف تعرض الاسم والمسار والعدّادات وأهم نقاط النهاية وتلميحاً كاملاً؛ زر **Block Internet**/‏**Unblock** مع تأكيد `ConfirmDialog.Ask` وتحذير عند المضيفات النظامية المشتركة وتعطيل الأزرار أثناء العمل ورسائل حالة وحفظ موضع التمرير وبقاء البرامج المحجوبة ظاهرة بشارة حمراء |
| `Adawat.App/Tray.cs` و`NetworkWindow.cs` و`Snapshots.cs` | عنصر **Network Programs** في قائمة Tray (`\uE774`)، وزر **Network Programs** في تذييل نافذة استهلاك الشبكة، وتسجيل لقطة `network-programs` |

**التحقق:** نجح `dotnet build -c Release --no-restore` في 2026-12-18 بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). فحص بنية `MIB_IF_ROW2` في `netioapi.h` وأثبتت المقارنة الحية مع `NetworkInterface`/`Get-NetAdapterStatistics` أن الحقل القديم كان يقرأ عدد الحزم الواردة (`147195`) بينما بايتات الإرسال الفعلية `≈27.2MB`، وبعد الإصلاح تطابق `OutOctets=28661734` مع `tx=28661734`؛ `LiveRate` يعيد `(Down, Up)` و`TaskbarMonitorView` يضع الرفع في `_netUp` والتنزيل في `_netDown` بلا انعكاس. في اختبار نواة مؤقت (ملف تعريف `ADAWAT_PROFILE_DIR` مؤقت) مع حركة فعلية على Wi-Fi: إرسال 200 حزمة UDP بحجم 1000 بايت أعطى `native tx=208490` و`usage up=208490` (تطابق تام)، وسابقاً `rx=1806`/`down=1806` و`tx=1553`/`up=1498`. فاحص البرامج أعاد 28–30 برنامجاً و193–199 اتصالاً بلا أي loopback، ولقطة `network-programs` أظهرت النافذة وملخصها وصفوفها وأزرار الحجب. قراءة جدار الحماية أعادت 659 قاعدة و0 قاعدة Adawat دون صلاحيات مدير، ومحاولة حجب ملف وهمي دون صلاحية أعادت رسالة صلاحيات المدير دون تعديل (وعُدِّل `InterfaceTypes` من `"Any"` غير الصالح إلى `"All"` بعد كشفه بالاختبار)، وتشغيل `--firewall-helper` يدوياً أعاد `Success=true`، والوسائط الناقصة أعادت 2. لم يُجرَ حجب/فك حجب فعلي عبر UAC في هذه الجلسة (T-52)، ولم تُعدَّل `settings.json` الحية ولم تُغلق/تُعاد تشغيل نسخ Adawat الحية؛ `network.json` الحية ما زالت تحمل مجاميع رفع قديمة خاطئة من البناء السابق حتى إعادة التشغيل بالنسخة الجديدة.

**حدود معروفة:** الحجب على مستوى مسار التنفيذ لكل الملفات الشخصية وكل نسخ البرنامج، وليس لكل PID أو اتصال بعينه؛ يتطلب موافقة UAC عند كل حجب/فك حجب (المساعد المرتفع مؤقت)؛ مسارات العمليات المحمية قد لا تكون متاحة فتُعرض «Unavailable» بلا حجب؛ قواعد Adawat لا تظهر ضمن قواعد أخرى غيرها في هذا السجل؛ البرامج المحجوبة سابقاً تظهر من قواعد Firewall المفعّلة فقط؛ المجاميع التاريخية في `network.json` للرفع ستبقى كما هي ولن تُصحَّح رجعياً؛ التغيير التالي لكل برنامج يسري فوراً على اتصالاته الجديدة/القائمة حسب تطبيق Windows Firewall؛ الاختبار الحي في T-52.

---

## 3.27 المساعد المرتفع الدائم، أيقونات البرامج، مفتاح الحجب العام، وحجب كل الاتصالات (2026-12-18)

> **الطلب:** تحسين ميزة Network Programs بعد S-169: إظهار أيقونات البرامج، ومحاكاة NetLimiter في العرض والسلوك، وطلب صلاحيات المدير مرة واحدة عند البدء بدل تكرار UAC عند كل إجراء، ومفتاح عام لتعطيل/تفعيل الحجب للبرامج المحجوبة مع إبقاء قواعدها، وزر لحجب كل الاتصالات بلا استثناء مع طريقة تراجع آمنة.

| الملف | التغيير |
|---|---|
| `Adawat.Core/Firewall/FirewallManager.cs` | قواعد لكل مسار تنفيذي في الاتجاهين (صادرة+واردة) عبر `netsh` أولاً ثم COM كبديل؛ تصحيح `NET_FW_RULE_DIRECTION` (`In=1`, `Out=2`) مطابقاً `icftypes.h`؛ `Block`/`Unblock`/`BlockAll`/`UnblockAll` تتحقق من الحالة الفعلية بعد التنفيذ؛ `BlockingEnabled` = كل قواعد البرامج مفعّلة و`AllBlocked` = قاعدتا `Adawat Block All - Outbound/Inbound` مفعّلتان؛ `pause`/`resume`/`set-enabled` تمس قواعد البرامج فقط وتُبقي القواعد العامة؛ `BlockedPaths` يشمل المحجوب المعطّل؛ مهلة 20 ثانية لـ`netsh` مع إنهاء العملية عند التعليق؛ إبقاء حذف/إضافة القواعد عبر COM و`InterfaceTypes="All"` |
| `Adawat.Core/Firewall/TcpConnectionCloser.cs` (جديد) | قراءة `GetExtendedTcpTable` (IPv4/OwnerPidAll) وتصفير الاتصالات الحية `SetTcpEntry(DeleteTcb)` لـPIDs محددة أو للكل عند الحجب العام، لتطبيق الحجب فوراً على الاتصالات المفتوحة |
| `Adawat.App/FirewallClient.cs` | عميل دائم للمساعد عبر Named Pipe: `WarmUpAsync(interactive)` يشغّل `--firewall-helper-server` بـ`Verb="runas"` مرة واحدة ويُستدعى الآن من زر **Grant access** فقط (S-172)؛ `ApplyAsync` يرسل طلب JSON أحادي السطر ويقرأ رداً واحداً بمهلة 45 ثانية مع تسلسل `SemaphoreSlim` وإعادة المحاولة/الاتصال و`_lastConnectError` لتشخيص فشل الاتصال؛ `Connected` يتحقق من حياة الأنبوب و`WarmingUp`/`LastError` للعرض؛ `Shutdown` يرسل `shutdown` وينتظر التصريف ويغلق |
| `Adawat.App/Program.cs` | توجيه `--firewall-helper-server <pipe>` قبل قفل المثيل الواحد/WPF؛ خادم ينتظر الاتصال 30 ثانية، يعالج طلبات JSON سطراً بسطر، يرد بسطر JSON واحد، يغلق عند `shutdown` أو EOF، ويرد برسالة ودّية لـJSON التالف؛ بعد S-172 يُنشئ الأنبوب عبر `CreateNamedPipeW` بوصف أمان صريح يمنح SID المستخدم الحالي + تصنيف Medium ويرفض العملاء البعيدين، وأُزيل `WarmUpAsync` التلقائي من `OnStartup` وحدث `Local\Adawat.ElevationRequest`/تسليم المثيل؛ `OnExit` يغلق المساعد |
| `Adawat.App/NetworkProgramsWindow.cs` | نافذة معاد تصميمها: ملخص علوي، شريط مسؤول (نقطة حالة + Grant access)، عداد `Blocking active/paused · N`، مفتاح **Blocking** عام (`UI.Switch`)، زر **Block all connections** أحمر، لافتة تحذير الحجب العام مع **Allow all connections**، صفوف بأيقونات التنفيذيات وشارات Blocked/Paused وملاحظات Rules active/Rules paused/Blocked by Block all/Active connection/Allowed؛ تأكيد الحجب الفردي وتحذير المضيفات النظامية وتأكيد الحجب العام؛ فرز النشط ثم المحجوب ثم عدد الاتصالات؛ `stateVersion` يمنع مسحاً قديماً من طمس حالة أحدث؛ تحديث كل ثانيتين؛ وبعد S-171 ارتفاع ثابت بلا مربع بحث |
| `Adawat.App/ProgramIcon.cs` (جديد) و`ShellThumbnail.cs` و`UI.cs` | `ProgramIcon.Get` كاش لأيقونات التنفيذيات عبر `ShellThumbnail.ForIcon` (`SIIGBF_ICONONLY|SIIGBF_BIGGERSIZEOK`) مع null للبديل الرمزي؛ `UI.DangerButton`/`DangerButtonStyle` و`UI.Switch` (ToggleButton بشكل مفتاح) |

**التحقق:** نجح `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` في 2026-12-18 بـ0 أخطاء (بقيت `NU1900` لثلاثة مشاريع و`Hud.Style` فقط). فحص `icftypes.h` أكد `NET_FW_RULE_DIRECTION` (IN=1، OUT=2) و`NET_FW_IP_PROTOCOL_ANY=256` و`NET_FW_PROFILE2_ALL=0x7fffffff` و`NET_FW_ACTION_BLOCK=0`، وتعداد COM الحي (659 قاعدة) أظهر `Direction=1` لقواعد `-In`. اختبار الأنبوب مع `--firewall-helper-server` بملف تعريف مؤقت: SDDL المُستعلم `O:<SID>D:(A;;0x1f019f;;;<SID>)S:(ML;;NW;;;ME)` واتصال Medium نجح؛ طلب `list` أعاد سطراً واحداً 179 حرفاً `Success=true` و`Rules=[]`؛ `block-all`/`resume`/`block` أعادت `Success=false` مع `NeedsElevation=true` ورسالة صلاحيات المدير؛ إجراء غير معروف أعاد رسالة واضحة؛ JSON تالف أعاد «The firewall request could not be read.»؛ `shutdown` أنهى الخادم بالرمز 0؛ وضع `--firewall-helper` القديم أعاد `Success=true` لـ`list` والرمز 1 لـ`block-all` دون صلاحية. اختبار WPF للقطة `network-programs-final.png` (196,608 بايت، ملف تعريف مؤقت جديد) أظهر 28 برنامجاً و193 اتصالاً و0 محجوب مع الأيقونات وشريط Grant access ومفتاح Blocking وزر Block all connections (أُزيل مربع البحث لاحقاً في S-171). لم تُنفَّذ إضافة/إزالة/تعطيل قواعد فعلية عبر موافقة UAC بشرية في الجلسة (T-53)، ولم تُعدَّل `settings.json` أو `network.json` الحية ولم تُغلق/تُعد تشغيل نسخ Adawat الحية.

**حدود معروفة:** الحجب لكل مسار تنفيذي (كل النسخ) وليس لكل PID أو اتصال؛ يتطلب موافقة UAC مرة واحدة عند الضغط على **Grant access** في Network Programs (بعد S-172 لا يوجد طلب تلقائي عند بدء التطبيق)، وإذا أُغلق المساعد أو خرج التطبيق تُزال جلسة المساعد وتبقى القواعد المطبَّقة في جدار الحماية؛ القواعد العامة `Adawat Block All` مستقلة عن قواعد البرامج وتُزال بزر **Allow all connections** وحده؛ إعادة ضبط الاتصالات المفتوحة تشمل IPv4 TCP فقط (IPv6 تُترك لقواعد جدار الحماية للتدفقات الجديدة)؛ البرامج المحمية بلا مسار معروض تظهر «Unavailable»؛ لا يمكن التحقق من سيناريو UAC الحقيقي إلا بتأكيد المستخدم في T-53/T-55.

---

## 3.28 تثبيت حجم نافذة Network Programs وإزالة البحث (سابقاً تسليم التشغيل كمسؤول — أُزيل في S-172) (2026-12-18)

> **ملاحظة لاحقة:** أُزيل في S-172 (القسم 3.29) تسليم `Run as administrator` و**Restart as administrator** و`WarmUpAsync` التلقائي وحدث `Local\Adawat.ElevationRequest`؛ يبقى من هذا القسم تثبيت النافذة وإزالة البحث وسجلات تشخيص المساعد.

| الملف | التغيير |
|---|---|
| `Adawat.App/NetworkProgramsWindow.cs` | إلغاء `SizeToContent.Height` (صار `Manual`) وضبط `Width`/`Height`/`MinHeight`/`MaxHeight` من `SystemParameters.WorkArea`؛ استبدال `StackPanel` الجذر بـ`Grid` بثمانية صفوف آخرها نجمي؛ إزالة `MaxHeight=420` من `ScrollViewer` ليأخذ الارتفاع المتبقي ويتمرر داخلياً؛ إزالة مربع البحث وأيقونته ومتغيّر `filter` و`Matches` وكل أحداث التصفية؛ إبقاء أدوات الحجب العامة في يمين الشريط |
| `Adawat.App/Program.cs` | تسجيل بدء/اتصال/توقف خادم المساعد وأخطائه في `adawat.log`. (كان القسم يوثّق سابقاً حدث `Local\Adawat.ElevationRequest` وتسليم المثيل؛ أُزيلا في S-172.) |
| `Adawat.App/FirewallClient.cs` | تسجيل `warm-up requested` وبدء عملية المساعد ومعرّفها ونجاح الاتصال والإلغاء والفشل والمهلة في `adawat.log` لتشخيص فشل UAC؛ أُضيف في S-172 آخر خطأ اتصال إلى رسالة الفشل |
| `Adawat.App/AppRestart.cs` و`Tray.cs` | أُزيل في S-172 `RestartElevated` وعنصر **Restart as administrator** من Tray؛ بقي `AppRestart.Restart` (`--restart`) لإعادة التشغيل بعد الاستعادة فقط |
| `Adawat.App/Program.cs` (بدء التشغيل) | أُزيل في S-172 تأجيل `WarmUpAsync(interactive:true)` إلى `ApplicationIdle`؛ لم يبق أي طلب UAC تلقائي عند البدء |

**التحقق:** `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). لقطة `network-programs` بملف تعريف مؤقت (`adawat-verify-171\network-programs.png`) أظهرت النافذة بلا مربع بحث وبترويسة ثابتة وقائمة قابلة للتمرير. اختبار خادم الأنبوب بملف تعريف مؤقت سجّل في `adawat.log`: `server starting (elevated=False)` ثم `UI connected` ثم `server stopped`، وأعاد `list` بنجاح و`shutdown` أنهى الخادم بالرمز 0. لم يُختبر تسليم النسخة المرتفعة فعلياً (ثم أُزيل في S-172)، ولم تُمس إعدادات المستخدم الحية.

---

## 3.29 إصلاح Grant access عبر DACL صريح وإزالة رفع Adawat كاملاً (2026-12-18)

> **الطلب:** إبقاء Adawat غير مرتفع ليعمل السحب والإفلات من Explorer، وجعل أداة حاجب البرامج وحدها تعمل كمسؤول عبر زر **Grant access**، وإزالة فكرة تشغيل البرنامج كاملاً كمسؤول من Tray.

| الملف | التغيير |
|---|---|
| `Adawat.App/Program.cs` | إزالة `ElevationRequestEventName` وتسليم المثيل ورسائل التشغيل كمسؤول من `Main` (بقي قفل المثيل الواحد و`--restart`)؛ إعادة كتابة `CreateFirewallPipe` لإنشاء الأنبوب عبر `CreateNamedPipeW` بوصف أمان مبني من SDDL `O:<SID>D:P(A;;0x1f019f;;;<SID>)S:(ML;;NW;;;ME)` يمنح SID المستخدم الحالي الصلاحية الكاملة مع تصنيف Medium ويرفض العملاء البعيدين؛ إزالة `WarmUpAsync` التلقائي من `OnStartup` |
| `Adawat.App/FirewallClient.cs` | `WarmUpAsync` يُستدعى من **Grant access** فقط؛ إضافة `_lastConnectError` لإظهار سبب فشل الاتصال في `LastError` وسجل `adawat.log` عند خروج المساعد أو انتهاء المهلة؛ إزالة `WarmUpTried`/`Elevated` غير المستخدمين وتحديث تعليق `WarmingUp` |
| `Adawat.App/AppRestart.cs` و`Tray.cs` | إزالة `RestartElevated` وعنصر **Restart as administrator** واستيراد `FirewallManager` غير المستخدم؛ بقي `Restart` لإعادة التشغيل بعد الاستعادة |
| `Adawat.App/NetworkProgramsWindow.cs` | تحديث نص شريط المسؤول الابتدائي إلى «Administrator access is needed to change firewall rules.» وتلميح Grant access ليعكسا أن الضغط على الزر هو ما يطلب الصلاحية ويشغّل المساعد، مع بقاء حالات الانتظار والإلغاء والخطأ وإعادة المحاولة |

**التحقق:** `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط، 4 تحذيرات). اختبار فعلي للمساعد المرتفع عبر `runas` بملف تشغيل يضبط `ADAWAT_PROFILE_DIR` مؤقتاً (لأن `runas` لا يورّث متغير البيئة المعدّل): عميل Medium اتصل بنجاح (`connected=true`) وأعاد `{"Action":"list"}` رداً `Success=true` و`Elevated=true` و`NeedsElevation=false` و`Rules=[]`، ثم `shutdown` أنهى العملية بالرمز 0؛ السجل المؤقت احتوى `server starting (elevated=True)` و`UI connected` و`server stopped`، وبقي السجل الحي دون تغيير أثناء الاختبار. لقطتا `--snapshot-menu tray` و`--snapshot-window network-programs` بملف تعريف مؤقت نجحتا (الرمز 0) دون تغيير الإعدادات الحية. لم يُختبر الضغط الفعلي على Grant access مع نافذة UAC بشرية ولا تعديل قواعد جدار الحماية؛ يبقى ذلك في T-55.

---

## 3.30 لوحة تحويم الشبكة ببرامج الاستهلاك الأعلى الثلاثة (2026-12-18)

> **الطلب:** إثراء لوحة التحويم في شريط المهام ببرامج الاستهلاك الأعلى للإنترنت في الوقت الحقيقي مع الإبقاء على اسم المحوّل وسرعتَي التنزيل/الرفع ومجاميع اليوم، وإعادة تصميم اللوحة وتقصير تأخير التحويم، مع بقاء Adawat غير مرتفع الصلاحية.

| الملف | التغيير |
|---|---|
| `Adawat.Core/NetworkProcessUsage.cs` (جديد) | `NetworkProcessRate(Name, Path, Down, Up)` و`NetworkProcessSnapshot(Ready, Top)` و`NetworkProcessMonitor` (`IsReady`، `TopPrograms(count)`، `Snapshot(count)`، `Sample()`، `Reset()`)؛ تعداد صفوف TCP الخارجية النشطة IPv4/IPv6 عبر `GetExtendedTcpTable(OwnerPidAll)` مع استبعاد loopback، قراءة ESTATS لكل اتصال عبر `GetPerTcpConnectionEStats`/`GetPerTcp6ConnectionEStats` بمخزن ROD 96 بايت مصفَّر قبل كل قراءة (`DataBytesOut` عند 0 و`DataBytesIn` عند 16)، تجميع الفروق حسب مسار التنفيذ مع كاش أوصاف العمليات واستدعاء `NetworkProgramScanner.DescribeProcess` الداخلي، تنعيم الأسعار، وحراسة ترفض العدّادات >64 TiB والسرعة >25 GB/s وتعيد ضبط الأساس عند انخفاض العدّاد أو فجوة >10s، و`Interlocked` يمنع التداخل |
| `Adawat.Core/NetworkPrograms.cs` | جعل `NetworkProgramScanner.DescribeProcess(int pid)` ‏`internal` لإعادة استخدامه في الجامع |
| `Adawat.Core/NetworkUsage.cs` | استدعاء `NetworkProcessMonitor.Sample()` بعد عيّنة المحوّلات في `NetworkMonitor.Sample()`، و`NetworkProcessMonitor.Reset()` عند `NetworkMonitor.Stop()` |
| `Adawat.App/TaskbarMonitorView.cs` | إزالة `ToolTip` النصي عن كبسولة الشبكة وبناء `Popup` مخصّص (`Top` بهوامش سالبة و`StaysOpen=true` و`Focusable=false`) داخل `BuildNetwork()`/`BuildNetworkPanel()`: ترويسة NETWORK MONITOR مع مؤشر LIVE، اسم المحوّل وتلميحه، بطاقتا DOWNLOAD/UPLOAD، شريط TODAY ↓/↑، فاصل، قسم TOP PROGRAMS بثلاثة صفوف ثابتة (أيقونة `ProgramIcon.Get` أو بديل `\uE774`، اسم، سرعتا ↓/↑) وحالة «Measuring live traffic...»/«No active internet traffic right now»، وتذييل «Open Network details»؛ مؤقّتا فتح 110ms وإغلاق 160ms مع إبقاء الفأرة عبر الانتقال من الكبسولة إلى اللوحة، تحديث اللوحة كل 500ms في `UpdateNetwork()`، إغلاقها عند إعادة البناء/الإيقاف/مغادرة المؤشر، وبقاء النقر على `_networkPill` يفتح `NetworkWindow.Present()` |
| `Adawat.App/TaskbarMonitor.cs` | `PreviewNetworkPanel()` يبدأ `NetworkMonitor` ويمرّر عيّنة أساس ثم عيّنة فرق لالتقاط لوحة حية معزولة للقطة |
| `Adawat.App/Snapshots.cs` | تسجيل `taskbar-network-panel` |

**التحقق:** `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` نجح بـ0 أخطاء (بقيت `NU1900` و`Hud.Style` فقط). اختبار نواة حي مؤقت (`netproctest` بملف تعريف مؤقت) مع تنزيل فعلي مقيّد 350k أظهر أول عيّنة `ready=False top=0` ثم `ready=True` وبرنامجاً واحداً `netproctest.exe` بمعدل تنزيل 133–433 KB/s ورفع منخفض على مدى 8 تكّات 500ms، ثم `after reset ready=False top=0`؛ واختبار سابق مع `curl.exe` نسب إليه 111 KB/s؛ ولقطتا `taskbar-network-panel` بملف تعريف مؤقت أظهرت اللوحة المتوافقة مع الثيم (304 عرضاً) بترويسة LIVE واسم المحوّل وبطاقتَي السرعة ومجاميع اليوم وصفّي برامج بأيقونات وسرعات (Chrome وopencode-cli) وتذييل الفتح. لم يتوفر مسار IPv6 خارجي في البيئة أثناء الاختبار، لكن تحقق سابق من `GetPerTcp6ConnectionEStats` على loopback أكد بنية `MIB_TCP6ROW` واتجاه `DataBytesIn`/`DataBytesOut` (والجامع يستبعد loopback عمداً). لم تُمس `%APPDATA%\Adawat` الحية ولا نسخ Adawat الحية.

**حدود معروفة:** القياس الحقيقي لكل برنامج يغطي TCP (IPv4 وIPv6) فقط لأن ESTATS لا يوفّر بايتات UDP لكل برنامج دون صلاحيات مدير؛ التسوية الزمنية تجعل البرنامج يظهر خلال أول عيّنات ثم يختفي عند انقطاع حركته؛ التحقق الحي من تأخير 110ms وفتح/إغلاق اللوحة والانتقال بينها وبين الكبسولة والنقر عليها بانتظار المستخدم في T-56.

---

## 3.31 دقة المعدلات الدقيقة وقائمة Tray الفرعية ودليل الترحيب المحدَّث (2026-12-18)

> **الطلب:** تحسين دقة حركة البرامج في لوحة تحويم الشبكة بما يشمل المعدلات الموجبة الصغيرة جداً دون رفع الصلاحيات، تقصير قائمة Tray بنقل خيارات الوحدات إلى قائمة فرعية، وكتابة دليل ترحيب قصير يطابق التطبيق الحالي.

| الملف | التغيير |
|---|---|
| `Adawat.Core/NetworkProcessUsage.cs` | استبدال التنعيم الأسّي بنافذة متدحرجة `RateWindowSeconds = 1.0` تجمع شرائح `Slice(Seconds, DownBytes, UpBytes)` لكل برنامج؛ إضافة شرائح صفرية للبرامج المتوقفة كي تتلاشى سرعتها إلى الصفر؛ احتساب بايتات الاتصال الجديد عند أول ظهور له (إن لم يكن عيّنة أساس) لالتقاط النقلات القصيرة؛ تجاهل الفواصل `< 0.02s` (`ClockEpsilon`)؛ قياس بايتات الاتصال الممتدة إذا تجاوزت فجوته الزمنية العيّنة (`elapsed > seconds * 1.5`)؛ إبقاء حراسة 64 TiB و25 GB/s؛ تتبّع `_v4Established`/`_v6Established` مستقلاً بحيث تؤسس أول قراءة ناجحة لكل عائلة خطوط أساسها فقط، وفشل عائلة يبقي خطوط أساسها ويقصر التنظيف على العائلة الناجحة، وفشل العائلتين يعيد `ready=false` ويمسح `_top` ويبقي السجل وخطوط الأساس دون تقديم `_lastAt`؛ عدم إخفاء أي معدل موجب (`down <= 0 && up <= 0` فقط يُستبعد) |
| `Adawat.Core/NetworkFormat.cs` | `Rate` يعرض `0 B/s` للصفر، و`<1 B/s` للقيم الموجبة دون 1، و`<0.01 <unit>/s` للقيم الموجبة دون 0.005 من الوحد (KB/s وMB/s وKiB/s وMiB/s)، و`Whole` يقرّب البايتات الصحيحة؛ `CompactRate` يعرض `0B` و`<1B` و`<0.1K`/`<0.1M` بنفس المنطق |
| `Adawat.App/TaskbarMonitorView.cs` | الاشتراك في `NetworkMonitor.Sampled` في `Start()` وإلغاء الاشتراك في `Stop()`؛ `OnNetworkSampled` يتحقق من `_subscribed` وإغلاق الـDispatcher ثم يستدعي `UpdateNetwork()` عبر `Dispatcher.BeginInvoke(DispatcherPriority.Background)` فتتحدث الكبسولة ولوحة التحويم مع كل عيّنة |
| `Adawat.App/UI.cs` | `MenuSubmenu(title, icon)` و`CreateMenuEntry` مشتركة مع `MenuEntry`؛ قالب `MenuItemStyle` أصبح جذر `Grid` يضم البطاقة و`PART_Popup` مربوطاً بـ`IsSubmenuOpen` و`PlacementTarget`، وبطاقة فرعية `SubmenuBack` بخلفية `Theme.Surface` وحد `Theme.LineStrong` و`ScrollViewer`/`ItemsPresenter`، وسهم `\uE76C` بخط `Theme.Icons` يظهر فقط عبر Trigger على `HasItems` |
| `Adawat.App/Tray.cs` | استبدال عنوان **Taskbar widgets** المسطّح ومفاتيح الوحدات المتناثرة بقائمة فرعية واحدة **Taskbar widgets & sensors** (`\uE7F4`) تضم Network speeds وMusic player وCPU load وMemory وGPU load وFPS وStorage read/write ثم فاصل ثم **Sensor values**؛ تحديث `Widget` ليأخذ `MenuItem` بدل `ContextMenu` |
| `Adawat.App/WelcomeWindow.cs` | إعادة كتابة الدليل بأربع صفحات: `Intro` و`Strip` (النقطة الرئيسية وسحبها للعجلة، كبسولة الشبكة، الموسيقى، الحساسات) و`Tools` (مفاتيح العجلة من الإعدادات وبطاقة Quick Wheel بالأيقونة `\uE71D` والاختصار الفعلي) و`Finish`؛ إزالة صفحة التمرين على صورة والتلميحات الحيّة للوحة المفاتيح وصفحة التفضيلات وتوليد `Practice Photo.png` عبر ImageMagick؛ إبقاء `ToolWindow("Welcome to Adawat", 580)` و`ContentControl` 380 ونقاط التقدم وBack/Continue/Get Started |

**التحقق:** `dotnet build windows\src\Adawat.App\Adawat.App.csproj -c Release --no-restore` نجح بـ0 أخطاء. اختبار النواة المؤقت (`netproctest`) نجح في 23 حالة تنسيق (مثل `Rate(0)="0 B/s"` و`Rate(0.4)="<1 B/s"` و`Rate(1500)="1.50 KB/s"` و`Rate(3, Kilobytes)="<0.01 KB/s"` و`CompactRate(0.2)="<1B"` و`CompactRate(2500, Megabytes)="<0.1M"` و`CompactRate(1200, Auto, Binary)="1.2K"`). الاختبار الحي: أول عيّنة `ready=False top=0`، ثم `ready=True` و`netproctest.exe` بمعدلات تنزيل موجبة (`5.81 KB/s` ثم `45.4 KB/s` ثم `196 KB/s`) ورفع موجب (`718 B/s` ثم `0 B/s` عندما توقف الرفع)، وبعد انتهاء التنزيل أربع تكّات `ready=True count=0` (تلاشي إلى الصفر)، ثم `Reset` أعاد `ready=False top=0`؛ وتجاهل حركة loopback IPv6. حدث `Sampled` مع `SetFastSampling(true)` سجّل حدثين خلال 1.8s (استدعاء `Start()` المتزامن استغرق ~840ms ثم وصلت العيّنة الثانية عند ~2.02s) فاجتاز العتبة ≥2. اختبار WPF STA مؤقت (`submenutest` بملف تعريف مؤقت) أثبت وجود `PART_Popup` وفتحه عند `IsSubmenuOpen=true`، وظهور السهم بخط `Segoe Fluent Icons`، وربط نقر العنصر الفرعي، وتوليد العناصر بعرض 210 وبطاقة 220×69؛ وفحص `Tray.AppMenu` الحقيقية أظهر 16 عنصراً جذرياً بينها قائمة فرعية واحدة **Taskbar widgets & sensors** بتسعة عناصر (8 `MenuItem`: 7 مفاتيح بعناوين Network speeds/Music player/CPU load/Memory/GPU load/FPS/Storage read/write وSensor values، وفاصل)، وفُتحت ورُسمت 220×249 (`failures=0`). لقطات `--snapshot-menu tray` و`welcome0`–`welcome3` و`taskbar-network-panel` بملف تعريف مؤقت خرجت بالرمز 0 وأظهرت القائمة المختصرة مع سهم القائمة الفرعية، ودليل الترحيب الجديد بأيقونة Quick Wheel `\uE71D` واختصار `Ctrl + Space`، ولوحة الشبكة بالمحوّل `شبكة Wi-Fi` والسرعتين ومجاميع اليوم و`OpenCode.exe` ضمن TOP PROGRAMS (المحتوى تابع للحركة الحية لحظة اللقطة). لم تُمس `%APPDATA%\Adawat` الحية ولا نسخ Adawat الحية ولا `Docs/bluetooth-send-investigation-notes.md`.

**حدود معروفة:** ما زال القياس TCP فقط (IPv4/IPv6) ويستبعد loopback؛ UDP لكل برنامج والنقلات الأقصر من أن تُرى بين العيّنات غير مضمونة دون صلاحيات مدير؛ لم يُتحقق من IPv6 الخارجي لعدم توفره في البيئة. التحقق الحي من فتح القائمة الفرعية وتأكيد القيم الدقيقة أمام حركة فعلية بيد المستخدم في T-57، ويبقى تحقق لوحة التحويم (110ms/160ms والنقر) في T-56.

---

## 4. ما يحتاج إلى تأكيد من المستخدم

1. ~~الموافقة على ترتيب المراحل~~ — تمت.
2. ~~قرار بشأن نطاق الترجمة دون إنترنت (المرحلة 11): تنفيذ أم تأجيل~~ — تم: الخيار A (محرك في التطبيق، ونماذج تُنزَّل عند الطلب، دون مزود Online).
3. ~~اختيار التصميم من العرض~~ — تم: Paper & Ink وGraphite Pro؛ المطلوب الآن بناء واختبار الثيمين فورياً، مع التحقق من السكرول بار والمربعات النصية والتبويبات وعجلة الخيارات.
4. ~~تأكيد سلوك الإغلاق التلقائي عند فقدان التركيز~~ — تم: يبقى الإغلاق التلقائي مع تحصينه.
5. ~~تأكيد حزمة عرض المستندات~~ — أُلغيت الحزمة الثقيلة؛ العارض WPF أصلي بلا أصول خارجية.
6. ~~اختبار Bluetooth~~ — أُجّل بقرار المستخدم وأُخرج من الخطة الحالية.
7. **دفعات A–E + تحديث 2026-11-26:** تجميد الشاشة أثناء اللقطة، عودة النوافذ المصغّرة، التبويبات من العجلتين، PDF بحد 256MB، قارئ LaTeX، ثم تمرير PDF أسرع/زر Open واحد/طبقة نص وبحث PDF، وكشف LaTeX/HTML في المعاينة، ومنع تصغير القائمة عند إغلاق التابع، وتثبيت الإغلاق التلقائي حول حوارات الحفظ، وتكافؤ أزرار حوار الحافظة، وتأكيد الحذف بخياريه المستقلين، وإصلاح حذف عنصر الحافظة بعد التأكيد. **ومتابعة 2026-11-27:** فاصل سهم القوائم، وأزرار حوارَي الإضافة مع الاستيراد، والتنقل بالأسهم و`Enter` في الحافظة والمفكرة — بانتظار البناء ثم T-14…T-27.
8. **حرارة CPU/GPU وFPS (2026-12-13 → 2026-12-15):** تحتاج مصدراً مرتفع الصلاحية؛ مكتبة الحساسات تحتاج درايفر ومديراً، وFPS يحتاج ETW/PresentMon. الشريط يعرض الحمل والنسب حين لا يعمل المساعد ويترك الحرارة وFPS بـ`—`. نُفِّذ مساعد `Adawat.exe --sensor-helper` بمكوّنات مضمّنة (LHM + PawnIO + PresentMon) وتحقّق فعلي غير مرتفع (GPU 36–41°، FPS 60–61، أنبوب يعمل، إيقاف نظيف)، وبقي التحقق الحقيقي من Enable/UAC ومهمة `Adawat Sensors` وقراءة CPU من داخل المساعد المرتفع للمستخدم.
9. **نافذة الحساسات العائمة (2026-12-15):** بُنيت ولُقّطت آلياً (S-140…S-147) مع تسريع زر التفعيل وإضافة Network/Music وحارس البقاء فوق الألعاب؛ بقي التحقق الحي في T-37 من سرعة Enable/UAC، وأزرار الموسيقى وفتح النوافذ من اللوحة، والسحب وحفظ الموضع وقائمة السياق والإخفاء وتبديل الثيم/DPI، وظهورها فوق GTA 5 بوضع Borderless/Windowed (الوضع الحصري exclusive لا تدعمه نافذة عائمة عادية).
10. **إغلاق Adawat وGTA 5 (2026-12-16):** أُضيف تنظيف خروج كامل (S-148…S-151) وحوّل GTA V تلقائياً إلى Borderless عبر `settings.xml` مع نسخة احتياطية؛ يحتاج تأكيد المستخدم في T-38 (لا بقاء للمساعد/PresentMon/المهمة بعد الإغلاق أو إنهاء الواجهة) وT-39 (ظهور اللوحة فوق اللعبة بعد إعادة تشغيلها مرة واحدة).
11. **حساس القرص ودعم ملء الشاشة الشامل (2026-12-16):** أُضيف الحساس الخامس واختيار قرص واحد أو مجموع كل الأقراص (S-152) وحُذف خيار GTA لصالح طبقة `DXMAXIMIZEDWINDOWEDMODE` التلقائية لكل برنامج Direct3D (S-153)؛ يحتاج تأكيد المستخدم في T-40 (قرص حقيقي أو ALL، سرعات بالميجا أثناء نسخ، تنبيه الامتلاء، الطي) وT-41 (إضافة الطبقة لأول لعبة حصرية وتطبيقها عند التشغيل التالي، وإزالة Adawat لها فقط مع بقاء رموز أخرى، وعدم سرقة التركيز).
12. **Smart Focus والتمرير والتنبيهات (2026-12-16):** أُضيف اختيار الأساسي وتشغيل/إيقاف التدوير (S-154)، ومنفذ تمرير أفقي للحساسات فقط في Unified Dock وGlyph Pills (S-155)، وصفحة Alerts مع مراقب وبطاقة إشعار علوية غير مفعِّلة (S-156)؛ يحتاج تأكيد المستخدم في T-42 (ظهور الأساسي أولاً، ثباته عند إيقاف التدوير، سلوك النقر، والتمرير بالعجلة والسحب والمقبض والطي) وT-43 (عدم سرقة التركيز، الطابور، الإيقاف عند المرور والنقر، صحة العتبات والتهدئة والهامش، وتجاهل القراءات المفقودة).
13. **تحسينات المتابعة (2026-12-16):** إخفاء الخيارات التابعة، وتلاشي حواف تمرير الحساسات، وخيار Whole disk للقرص الفيزيائي متعدد الوحدات؛ يحتاج تأكيد المستخدم في T-44 (ظهور/اختفاء الخيارات حياً، ملمس التلاشي أثناء التمرير، واختيار Whole disk ورؤية الشارة والسرعات المجمّعة والتنبيه).
14. **الترجمة دون إنترنت (2026-12-17):** نُفِّذت المراحل 9–11 بالخيار A مع تحقق فعلي en→ar وإدارة الحزم محلياً ولقطتين؛ يحتاج تأكيد المستخدم في T-46 (تنزيل حزمة من Hugging Face عبر الواجهة مع الإيقاف والاستئناف، ترجمة الأزواج بالاتجاهين في النافذة، ترجمة الشاشة على سطح المكتب، أداتا العجلة/Tray، وبقاء الترجمة تعمل بعد قطع الشبكة).
15. **تبسيط العجلة السريعة (2026-12-17):** أُزيلت التسميات تحت الأيقونات وأُضيفت حشوة متوازنة (S-163 ولقطتان)؛ يحتاج تأكيد المستخدم في T-47 (مرور الفأرة والأسهم، ظهور اسم الأداة كاملاً في المنتصف، تعطيل بعض الأدوات، الثيمان والفاتح/الداكن وDPI مختلف).
16. **تبسيط نافذة الترجمة (2026-12-17):** أُزيل الشرح وزر Manage languages وصُغِّرت النافذة وأُضيف زر RTL/LTR لمربع الناتج فقط واشتُقّت اللغات/الاتجاهات من manifest وحُسِّن المحرك والتسخين (S-164 ولقطتان)؛ يحتاج تأكيد المستخدم في T-46 المحدّث (قلب اتجاه الناتج دون تأثر المصدر، ظهور الاتجاهات الصحيحة حسب اللغة المصدر، سرعة الترجمة والتسخين، وبقية خطوات الترجمة الحية).
17. **صندوق الترجمة الحي وقائمة الحساسات (2026-12-17):** أُضيف صندوق الترجمة الحي من شاشة Translate وإصلاح اتجاه الناتج كاملاً وأيقونات العجلة المتمايزة وتقاسم النقر/السحب على الحساسات وإعادة تصميم قائمتها (S-165 ولقطات)؛ يحتاج تأكيد المستخدم في T-48 (تجربة الصندوق الحي بالسحب وتغيير الحجم والترجمة المستمرة دون حلقة ذاتية أو استهلاك مستمر، النقر مقابل السحب على الحساسات وSmart Focus، قلب اتجاه الناتج بصرياً، والأيقونات الجديدة).
18. **إصلاح الصندوق الحي واختيار وضع شاشة Translate وترجمة المنطقة (2026-12-17):** حُوِّل الصندوق إلى نافذة غير طبقية معتمة تستثني نفسها بـ`WDA_EXCLUDEFROMCAPTURE` وتُظهر لقطة سطح المكتب تحتها كخلفية داخلية تحت تظليل شبه شفاف (بلا إخفاء/إظهار دوري ولا Acrylic ولا `SetWindowRgn`، مع إبقاء إخفاء `ShowWindow` بديلاً فقط عند فشل WDA)، وجُمِّعت فقرات OCR قبل الترجمة، وصار الصندوق يُحدَّث عند الحركة/تغيّر المحتوى فقط وله حد أدنى 220×96 DIP؛ وتبدأ شاشة Translate ببطاقة اختيار الوضع مع خيار Select Region وبطاقة نتيجة مبسطة (S-166 ولقطتا `screen-translate-modes` و`region-translation`)؛ يحتاج تأكيد المستخدم في T-49 (بطاقة الاختيار الثلاثية بلا OCR تلقائي، ترجمة منطقة محددة فقط، دقة الصندوق الحي بلا التقاط ذاتي ولا رعشة ولا بياض/تعليق وتحديثه عند الحركة/تغيّر المحتوى فقط، وبقاء Full Screen وLive Box).
19. **فحص الإملاء دون إنترنت في العجلة السريعة (2026-12-17):** أُضيفت أداة `spellcheck` (الثالثة عشرة في العجلة، `SpellCheckWindow`) بمحرك Hunspell مستورد مصدرياً (`WeCantSpell.Hunspell` 1.1.0) وقاموسين مضمّنين (ar/en)، مع مدير قواميس (`SpellCheckDictionariesWindow`) لتنزيل 23 حزمة إضافية من manifest مثبّت بالحجم وSHA-256 والترخيص أو استيراد `.aff/.dic` محلي، وتخزين المستخدم في `%LOCALAPPDATA%\Adawat\SpellCheck`، وقسم تفعيل اللغات في Settings ← Tools (S-167 ولقطات `spellcheck` و`spellcheck-dictionaries` و`settings-tools` و`quick-wheel` و`quick-wheel-hover-spell`)؛ يحتاج تأكيد المستخدم في T-50 (فتح الأداة من العجلة، فحص نص عربي/إنجليزي مختلط، الاقتراحات وReplace/Replace All/Ignore/Add to User Dictionary/Copy Result، تنزيل لغة إضافية وإلغاء التنزيل وحذفها، استيراد زوج Hunspell محلي، وتعطيل/تفعيل اللغات).
20. **النسخ الاحتياطي الشامل والاستعادة والنسخ التلقائي (2026-12-18):** أُضيف محرك `BackupService` (أرشيف ZIP بـmanifest وSHA-256 لكل ملف وثلاث فئات مع استبعاد السجلات والكاشات، وتحقق كامل قبل الاستعادة، ونسخة أمان، واستبدال فئات الأرشيف فقط)، وصفحة **Settings ← Backup** (إنشاء/استعادة/تقدّم/إعادة تشغيل تلقائية)، والنسخ التلقائي الدوري والتقليم (S-168 ولقطة `settings-backup`)؛ يحتاج تأكيد المستخدم في T-51 (إنشاء نسخة كاملة واستعادتها وعودة البيانات وبقاء السجلات/الكاشات ونسخة الأمان وإعادة التشغيل، نسخة بلا نماذج تترك النماذج الحالية، رفض الأرشيف التالف دون تغيير البيانات، تفعيل النسخ التلقائي واختيار التكرار والاحتفاظ وتقليم الأقدم، وإعادة الإعدادات الافتراضية).
21. **إصلاح الرفع وبرامج الشبكة والحجب (2026-12-18):** صُحِّح `MIB_IF_ROW2` ليقرأ `OutOctets` بايتات الرفع الحقيقية بدل عدد الحزم (S-169)، وأُضيفت نافذة **Network Programs** من Tray/نافذة الشبكة مع فحص TCP/UDP والحجب/فك الحجب عبر Windows Firewall وموافقة UAC (T-52)؛ يحتاج تأكيد المستخدم بعد النشر في T-52 (صحة سرعة الرفع في شريط المهام والنافذة، ظهور البرامج المتصلة وتحديثها، حجب برنامج والموافقة ثم منع اتصالاته وظهور شارة Blocked، فك الحجب وعودة الاتصال، إلغاء UAC ورفض الحجب، بقاء البرنامج المحجوب ظاهراً بعد إغلاقه، واختبار تأكيد المضيفات النظامية).
22. **المساعد الدائم ومفتاح الحجب العام وحجب كل الاتصالات (2026-12-18):** أُضيف المساعد المرتفع الدائم عبر Named Pipe (S-170) وكان طلب UAC يحدث عند بدء التطبيق (أُزيل في S-172 وصار **Grant access** هو المشغّل)، وأيقونات البرامج، ومفتاح **Blocking** لتعطيل/تفعيل الحجب مع إبقاء القواعد، وقواعد ثنائية الاتجاه مع إعادة ضبط اتصالات IPv4 TCP، وزر **Block all connections** مع **Allow all connections** للتراجع، وتحديثات لحالة الحجب والتحقق؛ يحتاج تأكيد المستخدم بعد النشر في T-53 (عدم وجود UAC عند البدء، الضغط على Grant access والموافقة مرة واحدة وعدم تكراره مع الإجراءات، إلغاء UAC ثم إعادة Grant access، ظهور أيقونات البرامج، الحجب/فك الحجب وتحقق القواعد الصادرة والواردة في Windows Firewall، مفتاح Blocking العام مع بقاء القواعد وعودة/انقطاع الاتصال، حجب برنامج أثناء التعطيل ثم تفعيله، Block all connections ثم Allow all connections وعودة الإنترنت وبقاء حجب البرامج، إنهاء المساعد عند الخروج وبقاء القواعد بعد إعادة التشغيل).
23. **تثبيت نافذة Network Programs وإزالة البحث (2026-12-18):** صار ارتفاع النافذة ثابتاً داخل مساحة العمل مع تمرير داخلي، وأُزيل مربع البحث (S-171)؛ أُزيلت لاحقاً في S-172 محاولة رفع التطبيق كاملاً وتسليم المثيل وخيار **Restart as administrator** وطلب UAC التلقائي. يحتاج تأكيد المستخدم بعد النشر في T-54 (ثبات حجم النافذة وعدم خروجها أسفل الشاشة عند ظهور البرامج، اختفاء مربع البحث، خلو Tray من **Restart as administrator**، واستمرار السحب والإفلات دون رفع التطبيق).
24. **إصلاح Grant access لجدار الحماية وإزالة رفع Adawat (2026-12-18):** أُصلح اتصال المساعد المرتفع من Adawat العادي بوصف أمان صريح للـSID بدل `CurrentUserOnly` في `CreateFirewallPipe`، وأُزيل `RestartElevated`/`Restart as administrator`/`Local\Adawat.ElevationRequest`/طلب UAC عند البدء فصار **Grant access** هو من يشغّل المساعد فقط (S-172)؛ يحتاج تأكيد المستخدم بعد النشر في T-55 (عدم ظهور UAC عند بدء Adawat، عمل Grant access بعد الموافقة وإلغاء UAC وإعادة المحاولة، بقاء المساعد بلا طلبات UAC متكررة، وعدم بقائه بعد إغلاق التطبيق، واستمرار السحب والإفلات).
25. **لوحة تحويم الشبكة وبرامج الاستهلاك الأعلى (2026-12-18):** أُضيفت لوحة تحويم مخصّصة لكبسولة الشبكة بتأخير فتح 110ms وإغلاق 160ms تعرض بيانات الشبكة السابقة وقسم TOP PROGRAMS بثلاثة صفوف حية عبر جامع TCP ESTATS غير مرتفع (S-173 ولقطة `taskbar-network-panel`)؛ يحتاج تأكيد المستخدم بعد النشر في T-56 (ظهور اللوحة بسرعة عند التحويم فوق كبسولة الشبكة، بقاؤها عند الانتقال إليها وإغلاقها عند مغادرتها، عرض اسم المحوّل وسرعتَي التنزيل/الرفع ومجاميع اليوم، ظهور أعلى ثلاثة برامج بأيقوناتها وسرعاتها أثناء التنزيل/الرفع وتغيّر ترتيبها، ظهور حالة الانتظار/عدم وجود حركة عند الخمول، عمل تذييل Open Network details والنقر على الكبسولة لفتح نافذة الشبكة، وسلامة العرض مع الثيمات وDPI).
26. **دقة المعدلات الدقيقة وقائمة Tray الفرعية ودليل الترحيب (2026-12-18):** تحسّنت دقة `NetworkProcessMonitor` بنافذة متدحرجة 1.0s وإبقاء أي معدل موجب وشرائح صفرية للبرامج المتوقفة واحتساب بايتات الاتصال الجديد وخطوط أساس مستقلة لـIPv4/IPv6، وعُرضت القيم الدقيقة `<1 B/s` و`<0.01 KB/s`/`<0.01 MB/s` و`<1B`/`<0.1K`/`<0.1M`، واشترك شريط المهام في `NetworkMonitor.Sampled`، وصارت خيارات الوحدات في قائمة Tray فرعية **Taskbar widgets & sensors**، وأُعيدت كتابة دليل الترحيب بأربع صفحات (S-174)؛ يحتاج تأكيد المستخدم بعد النشر في T-57 (فتح القائمة الفرعية وتفعيل المفاتيح وSensor values، ظهور برنامج ذي حركة خفيفة جداً بمعدل موجب دقيق وتحديث اللوحة والكبسولة مع العيّنات وتلاشيه عند التوقف، وصفحات دليل الترحيب الأربع وتنقله وأيقوناته واختصاره، والثيمان وDPI).
27. **صفحة Order للترتيب بالسحب والإفلات للعجلة السريعة وشريط المهام والحساسات والطبقة العائمة (2026-12-18):** أُضيفت صفحة **Settings ← Order** (الفهرس 11 بعد Backup) بأربع قوائم سحب وإفلات (`OrderList`) تعرض العناصر المفعّلة فقط: أدوات Quick Wheel، وترتيب شريط المهام الجذري (Network/Music/كتلة الحساسات)، وترتيب الحساسات الفردية داخل كتلة الشريط، وترتيب وحدات الطبقة العائمة؛ مع `QuickToolsOrder`/`TaskbarOrder`/`TaskbarSensorOrder`/`OverlayWidgetOrder` وتطبيع يتجاهل المجهول/المكرر ويُلحق المفقود وإلحاق أي عنصر يُعاد تفعيله بآخر الترتيب، وتطبيق فوري على العجلة والطبقة وشريط المهام (S-175 ولقطات `settings-order` و`settings-taskbar` و`taskbar-dock`/`taskbar-glyph`/`taskbar-focus` و`sensor-overlay` و`quick-wheel`)؛ يحتاج تأكيد المستخدم بعد النشر في T-58 (سحب الصفوف وإفلاتها أعلى/أسفل غيرها في القوائم الأربع مع تحديث الأرقام والترتيب فوراً، اختفاء العناصر المعطّلة من القوائم وعودتها إلى آخر الترتيب عند تفعيلها، ترتيب العجلة والطبقة العائمة وشريط المهام فوراً دون إعادة تشغيل، بقاء Network/Music بعرضهما الكامل وعدم طيّهما، وطيّ كتلة الحساسات وحدها إلى ⋯ عند ضيق الشريط، وسلامة الثيمين وDPI).
28. **إعادة ترتيب تبويبات Settings وإصلاح Restore Defaults وإزالة سهم «>» من لوحة قياس الشبكة (2026-12-18):** أُعيد ترتيب التبويبات (Appearance، Shortcuts، General، Tools، Taskbar، Order، Alerts، Network، Results، Compression، Translation، Backup) وصار Order الفهرس 5 بعد Taskbar، مع تحديث كل الفهارس في `SettingsWindow.cs`/`Snapshots.cs`/`SensorOverlay.cs`/`ScreenTranslateOverlayWindow.cs`/`TaskbarMonitorView.cs`؛ وزر Restore Defaults صار يستدعي `Settings.ResetUserDefaults()` فيعيد كل تفضيلات المستخدم بما فيها الاختصارات والأدوات المفعّلة ولغة OCR وجودة الصور وأبعاد الضغط، ويزامن الاختصارات وحدود الحافظة، مع إبقاء `TaskbarSensorsEnabled` و`HasSeenWelcome` و`LastWheelMode` و`QuickToolsVersion` وبيانات المستخدم الخارجية؛ وأُزيل سهم `\uE76C` من تذييل لوحة تحويم الشبكة (S-176 ولقطات `settings*` و`taskbar-network-panel` واختبار نواة مؤقت)؛ يحتاج تأكيد المستخدم بعد النشر في T-59 (ترتيب التبويبات الجديد وفتح الروابط الداخلية للصفحات الصحيحة، وعودة الاختصارات وأدوات العجلة ولغة OCR وإعدادات الضغط وحدود الحافظة بعد Restore Defaults، وبقاء مساعد الحساسات ودليل الترحيب والبيانات دون تغيير، وعدم ظهور `>` في لوحة الشبكة أثناء «Measuring live traffic...» أو بعدها).
29. **أداة ملتقط ألوان الشاشة (Color Picker) في العجلة السريعة (2026-12-18):** أُضيفت أداة `color_picker` رابعة عشرة بأيقونة القطّارة `\uEF3C` في `ColorPickerOverlay.cs` تلتقط الشاشة الافتراضية كاملة في نافذة طبقية شفافة دون تعتيم وتقرأ البكسل تحت المؤشر من نسخة `Bgra32`، وتعرض أثناء التحويم عدسة تكبير 7×7 حادة (`WriteableBitmap` + `NearestNeighbor`) ومربع اللون و`#RRGGBB` و`RGB` في لوحة تتبع المؤشر وتنقلب/تُقيَّد داخل الشاشة عند الحواف مع مؤشّر تصويب مخصّص وشريط تلميح علوي بأيقونة القطّارة، وتنسخ HEX إلى الحافظة بالنقر الأيسر أو Enter مع نغمة وإشعار نجاح وتلغي بيمين الفأرة أو Esc؛ وأُضيفت إلى `Settings.QuickToolIds` و`QuickToolsOrder` والعجلة وقائمة Tools في Settings و`quickMeta` في Order مع ترحيل `QuickToolsVersion < 4` ولقطتي `color-picker` و`quick-wheel-hover-color`؛ اختبار نواة مؤقت أكد الترحيل والإلحاق في آخر الترتيب وتعطيل/إعادة تفعيل الأداة وبقاء `QuickToolsVersion` بعد `ResetUserDefaults` وقراءة بكسلات اللقطة الاصطناعية وتطابق `CurrentColor`، ولُقطت `color-picker` و`quick-wheel` و`quick-wheel-hover-color` و`settings-tools` و`settings-order` بملف تعريف مؤقت (S-177)؛ يحتاج تأكيد المستخدم بعد النشر في T-60 (فتح الأداة من العجلة وظهور اسم Color Picker عند التأشير، دقة المعاينة والعدسة والـHEX/RGB أثناء التحويم على ألوان معروفة، نسخ HEX الصحيح بالنقر وEnter، الإلغاء بيمين الفأرة وEsc دون تغيير الحافظة، عمل الالتقاط على كل الشاشات، سلامة الثيمين وDPI، وعدم رفع Adawat).

> لا يُعتبر أي متطلب مكتملاً إلا بعد تعديل الكود ومراجعته، ثم بناء واختبار المستخدم.
