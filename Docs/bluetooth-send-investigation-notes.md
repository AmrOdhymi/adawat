# ملاحظات تجارب «الإرسال إلى جهاز Bluetooth» (fsquirt)

> حالة: جميع تعديلات الكود والتوثيق أُلغيت بواسطة المستخدم. هذا الملف لتسجيل نتائج التجارب فقط للعودة إليها لاحقاً دون إعادة التحقق من البداية.

## 1) المشكلة الأصلية
- الضغط على **Send to Bluetooth device / Send All to Bluetooth device** كان يفتح قائمة «فتح باستخدام / إلغاء الأمر».
- السبب: إسقاط الملفات على اختصار SendTo `.lnk` كان يُحوَّل إلى معالج الإفلات العام للـ EXE بدل DropTarget الخاص بـ fsquirt.

## 2) المحاولة الأولى (COM DropTarget)
- تم استخدام CLSID المسجل تحت:
  - `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\fsquirt.exe\DropTarget`
  - القيمة: `{047ea9a0-93bb-415f-a1c3-d7aeb3dd5087}`
- التنفيذ: `CoCreateInstance(CLSCTX_LOCAL_SERVER)` ثم `IOleDropTarget.DragEnter` و `Drop` مع `DataObject(DataFormats.FileDrop, files)` و `DROPEFFECT_COPY`.
- النتيجة: اختفت قائمة «فتح باستخدام»، وفتح معالج fsquirt مباشرة على صفحة تحديد الجهاز، لكن **قائمة الأجهزة بيضاء/فارغة تماماً**.

## 3) تشخيص القائمة الفارغة
- الأمر الفعلي للعملية في وضع COM: `C:\Windows\System32\fsquirt.exe -Embedding`
- مقارنة مع التشغيل العادي `fsquirt.exe` ثم Welcome -> Send files -> Next:
  - التشغيل العادي: تظهر `ExplorerBrowserControl` وتحتها `SHELLDLL_DefView` و6 أجهزة: `A`, `DESKTOP-RGVD5I5`, `dev-you-device`, `Galaxy A23 5G`, `Jcw`, `M3`.
  - وضع COM/-Embedding: تظهر نفس الصفحة (النصوص + «استخدام المصادقة») وموجود العنصر البديل id=11030 لكنه مخفي، ولا تُنشأ `ExplorerBrowserControl` إطلاقاً.
- الوحدات (Modules) في وضع COM لا تحتوي: `DevicePairingFolder.dll`, `explorerframe.dll`, `StructuredQuery.dll`, `edputil.dll`, `DUI70.dll`, `thumbcache.dll`... بينما تظهر في التشغيل العادي.
- استُبعدت الفروق: الصلاحيات (الاثنان Medium)، الجلسة (Session 1)، متغيرات البيئة، ووجود نسخة fsquirt سابقة.
- مراقبة OutputDebugString لم تُظهر أي رسالة من fsquirt.

## 4) نتائج تفكيك fsquirt.exe (نسخة 10.0.19041.320)
- المعاملات المدعومة في سطر الأوامر: `-Embedding`, `-Register`, `-UnRegister`, `-send`, `-receive` (لا يوجد معامل لتمرير أسماء ملفات).
- صفحة اختيار الجهاز تنشئ COM object:
  - CLSID `{71F96385-DDD6-48D3-A0C1-AE06E8B055FB}` = Explorer Browser (تنفيذها في shell32.dll).
  - IID `{DFD3B6B5-C10C-4BE9-85F6-A66969F402F6}` = IExplorerBrowser.
- ثم تستدعي `SHCreateItemFromParsingName` بمسار يبدأ من:
  - `shell:::{AEE2420F-D50E-405C-8784-363C582BF45A},Query=<DeviceQueryFilterExpressions>%s`
  - `{AEE2420F-D50E-405C-8784-363C582BF45A}` = `DevicePairingFolder Initialization`، وملفه `DevicePairingFolder.dll` (ThreadingModel=Apartment).
  - اللاحقة `%s` تُبنى بواسطة دالة عند `0x14000d9d0` من بيانات/استعلامات ثابتة (GUID + ints + bytes).
- دالة تهيئة صفحة الجهاز تبدأ حوالي `0x140005828`، وتحتوي على:
  - `GetDlgItem(hwnd, 0x2b16=11030)`
  - `CoCreateInstance(CLSID_ExplorerBrowser)` عند `0x1400058DA`
  - استدعاء vtable+IUnknown_SetSite ثم Initialize ثم `SHCreateItemFromParsingName` ثم `BrowseToObject` (vtable+0x70).
- نقطة الفشل الدقيقة (أي استدعاء يرجع خطأ في وضع -Embedding) لم تُحدد بعد.
- الفكرة المهمة: إذا كان «Send to > Bluetooth device» من Explorer نفسه يعمل على هذا الجهاز، فذلك يعني أن مسار COM يمكن أن ينجح باختلاف سياق الاستدعاء/الـ DataObject، ويستحق فحصه لاحقاً.

## 5) تجارب بديلة: تشغيل fsquirt عادياً + أتمتة الواجهة
الهدف: فتح قائمة الأجهزة مباشرة ثم إدخال الملفات تلقائياً عند الوصول لصفحة الملفات.

### عناصر التحكم (IDs ثابتة غير مرتبطة باللغة)
- الصفحة الترحيبية: زر إرسال ملفات `id=11003`، استلام `id=11002`.
- زر «التالي»: UIA AutomationId=`nextbutton`، class=`CCPushButton`، وله HWND.
- صفحة الأجهزة: `ExplorerBrowserControl` وعناصر القائمة `ListItem` (أسماء الأجهزة).
- صفحة الملفات: `Edit id=11006`، زر استعراض `id=11007`، وزر «التالي» بجانبها.

### نتائج مؤكدة
- الضغط على زر الإرسال `11003` عبر `PostMessage(BM_CLICK=0x00F5)` نجح.
- عنصر `nextbutton` في UIA **لا يدعم InvokePattern** (يرمي Unsupported Pattern)، لكن إرسال `BM_CLICK` إلى HWND الخاص به (المأخوذ من UIA NativeWindowHandle) نجح في الانتقال:
  - Welcome -> Device page (ظهرت الأجهزة الستة).
  - Device page -> File page بعد اختيار الجهاز عبر UIA `SelectionItemPattern.Select()`.
- في صفحة الملفات:
  - Win32 `GetWindowText` من عملية أخرى لا يعيد نص Edit؛ يجب استخدام `WM_GETTEXT` للتحقق.
  - `WM_SETTEXT` نجح في وضع النص داخل Edit (تحقق عبر WM_GETTEXT)، وكذلك `EM_REPLACESEL`، لكن **زر التالي بقي معطلاً**.
  - إرسال `WM_COMMAND` يدوي بـ `EN_CHANGE` إلى #32770 لم يفعّل الزر.
  - UIA `ValuePattern` لعنصر Edit غير مدعوم (الـ Edit يظهر كـ ControlType.Pane).
  - `UIA SetFocus` على عنصر Edit فشل: Target element cannot receive focus.
  - `SendKeys` بعد SetForegroundWindow لم يكتب داخل Edit (المحتوى بقي فارغاً)، وعلى الأرجح لأن الـ Edit لم يستقبل التركيز.
  - تجربة نقر Edit بإحداثيات `mouse_event` ثم لصق لم تُغيّر النص أيضاً (تحتاج فحص تركيز/إحداثيات/DPI أو AttachThreadInput).

### تجربة لم تكتمل
- الضغط على زر «استعراض...» `id=11007` لفتح حوار الملفات القياسي ثم أتمتته. بدأ تشغيل `browse-test.ps1` لكن المستخدم أوقف التنفيذ قبل قراءة النتيجة.
- المسار المرشح: أتمتة حوار الفتح (#32770): كتابة أسماء الملفات (مثل `"file1" "file2"`) في حقل اسم الملف ثم OK؛ المتوقع أن يملأ Edit 11006 ويفعّل «التالي» بشكل طبيعي لأن التغيير يأتي من التطبيق نفسه.

## 6) خطوات لاحقة مقترحة (عند العودة)
1. قراءة نتيجة `browse-test` أو إعادة تجربة زر الاستعراض فقط وأتمتة حوار الفتح القياسي.
2. إن نجح: تنفيذ الحل بفتح fsquirt عادياً + اختيار Send + Next تلقائياً + انتظار وصول صفحة الملفات (ظهور Edit 11006) ثم تعبئتها عبر حوار الاستعراض أو إدخال حقيقي، ثم الضغط على Next.
3. إن لم ينجح: تجربة SetFocus حقيقي عبر `AttachThreadInput` أو `SendInput` بتركيز مؤكد، أو فحص سبب تعطيل Next في صفحة الملفات.
4. بديل آخر: فحص كيف يستدعي Explorer نفسه «Send to > Bluetooth device» على هذا الجهاز ومقارنته بمسار COM الحالي.

## 7) ملفات مؤقتة من التجارب
تحت `%LOCALAPPDATA%\Temp\opencode\`:
- مشروع الفحص: `btprobe2\` (يحمّل Adawat.dll ويستدعي BluetoothSender.Send).
- سكربتات ومخرجات: `auto-test*.ps1/txt`, `browse-test.ps1`, `fsq-*.ps1/txt`, `wnd-dump*`, `mods*`, `env-*`, `dis`/`fsqdis.py`, `fsq-imports*.txt`, `fsq-allstrs.txt`, `com-page-dump.txt`, `bt-*`.
- ملفات اختبار: `bt-test2.txt`, `bt-send-one.txt`, `bt send two.txt`.
- ملاحظة: يجب إغلاق أي نافذة fsquirt تجريبية متبقية وتنظيف هذه الملفات لاحقاً.
