# OMAR: مرجع الـ AI لتنفيذ الـ Backend

> **ما هذا المستند:** مرجع حاكم ودائم لمساعد برمجة داخل VS Code يعمل على تنفيذ Backend مشروع OMAR جلسة بعد جلسة. ليس تقريرًا لحظيًا، وليس اقتراحًا، وليس قرارًا: هو تجميع لما هو موجود فعلًا في الكود، وما هو مكتوب في وثيقتي التصميم، وما يبقى قرارًا للمستخدم.
> **النسخة:** 1.0: 24 ديسمبر 2026.
> **المستودع:** `https://github.com/youssifomar12366-beep/OMAR` عند الكوميت `966d186`.
> **المراجع الأصلية:** `PRODUCT-INVENTORY-DESIGN.md` (1328 سطرًا)، `PRODUCT-COMPANY-ACCOUNT-DESIGN.md` (549 سطرًا)، `PROJECT-STATUS-REPORT.md` (تقرير حالة القراءة فقط، 24 ديسمبر 2026).
> **طبيعة الإعداد:** قراءة فقط. لم يُعدَّل أي ملف في المشروع، ولم يُكتب أي كود، ولم يُغيَّر أي قرار. كل تعارض بين الكود والتصميم معروض في §7 كقرار مفتوح، وكل فراغ في الوثائق مسجل في §7.3 صراحةً.

**قاعدة التتبع الملزمة:** كل حكم في هذا المستند يحمل مصدره. المصادر ثلاثة أنواع فقط:

| الرمز | المعنى |
|---|---|
| `[CODE]` | مقروء ومُتحقَّق منه في ملف من المستودع، مع المسار |
| `[DOC-INV §n]` | بند من `PRODUCT-INVENTORY-DESIGN.md` |
| `[DOC-CO §n]` | بند من `PRODUCT-COMPANY-ACCOUNT-DESIGN.md` |
| `[PROPOSED]` | اقتراح تنفيذي من إعداد هذا المستند، غير معتمد من المستخدم |
| `[GAP]` | الوثائق صامتة، لا قرار موجود، لا يجوز اختراعه |

---

## 0. كيف يُستخدم هذا المستند

- **للمستخدم:** §1 هو ما يُلصق في كل محادثة مع الـ AI. الباقي مرجع يعود إليه الـ AI عند الحاجة، ويُشار إليه بالرقم.
- **للـ AI:** اقرأ §1 و§10 أولًا. ثم اقرأ الفصل الذي تعمل داخله فقط (§3 للمعمارية، §4 لقاعدة البيانات، §5 للـ API، §6 لقواعد العمل). لا تعمل من الذاكرة، ولا من مثال في هذا المستند بلا بنده.
- **للمراجعة:** §7 و§8 هما ما ينتظر قرار المستخدم. §9 هو ترتيب التنفيذ. §7.3 هو ما لا تعرفه الوثائق.
- **لا يجوز تعديل هذا المستند** ليطابق الكود. إن تغيّر الكود أو التصميم، يُكتب تغيير جديد بندًا جديدًا مع تاريخه ومصدره.

---

## 1. CORE CONTEXT BLOCK: كتلة السياق الأساسية

> تُلصق كما هي في بداية كل طلب للـ AI. صُممت لتكون نحو شاشة واحدة، وتُحيل إلى هذا المستند للتفصيل.

```text
المشروع: OMAR: نظام إدارة مخزن مشروبات (مخزن، الشركة كمورد، عربيات وسائقين، طلعات، فواتير عملاء، خزنة).
المستخدم واحد، والجهاز واحد، والتشغيل محلي بالكامل بدون إنترنت. الواجهة عربية RTL.

الـ Stack (غير قابل للتفاوض):
- C# .NET Framework 4.8 (net48)، PlatformTarget x86، LangVersion 7.3.
- System.Data.SQLite.Core 1.0.119، SQLite x86. يعمل على Windows 7 32-bit.
- لا .NET Core، لا EF Core، لا ASP.NET، لا مكتبات جديدة بدون موافقة.
- الخادم: console exe واحد، HttpListener على http://127.0.0.1:5080/ فقط (loopback).
- قاعدة البيانات: %LOCALAPPDATA%\OMAR\Data\omar.db
  PRAGMA foreign_keys=ON; busy_timeout=5000; synchronous=NORMAL.

القيود الصلبة:
1. المال بالقرش فقط: أعمدة INTEGER أسماؤها تنتهي بـ Piasters. لا float، لا decimal، لا تقريب، لا كسر قرش.
2. الكميات أعداد صحيحة فقط (Integer) في الـ Backend. لا milli، لا أجزاء، لا وحدات مصغرة.
3. الهوية بالمعرّف الرقمي: ProductId، CustomerId، TripId. لا الكود ولا الاسم كهوية تاريخية.
4. كل عملية مالية أو مخزنية داخل معاملة SQLite واحدة، ولا اعتماد جزئي.
5. كل عملية إنشاء/تغيير تدعم Idempotency بمفتاح طلب لا يقبل محتوى مختلفًا.
6. الأسعار الحالية في Product للعمليات الجديدة فقط. كل عملية تاريخية تحمل لقطتها (snapshot) الخاصة.
7. ممنوع تغيير الواجهة: لا تعديل في css/ ولا index.html ولا التصميم ولا الألوان ولا التخطيط.
8. ممنوع اختراع قرار. إن كانت الوثائق صامتة، توقف وسجّل السؤال، ولا تختر.
8.1 وثائق التصميم هي مصدر الحقيقة: حيث يخالف سلوك الواجهة الحالية التصميم، يفوز التصميم ويُصحَّح منطق الواجهة، لا تصميمها ولا ألوانها ولا تخطيطها.
8.2 الـ Backend أولًا: يُبنى إلى حالة عاملة، والواجهة تبقى على localStorage، والربط مرحلة لاحقة مستقلة.
9. لا migration ولا API جديد قبل موافقة المستخدم على قرارات §7 و§8 من BACKEND-AI-REFERENCE.md.
10. لا تُعدّل ولا تحذف أي جدول أو عمود قائم؛ التوسيع بإضافة فقط، وما يحتاج تغيير قيد يُعاد بناؤه بالطريقة الموثقة.

الحالة الحالية: schema v2، و/api/health هو الـ endpoint الوحيد، وكل منطق العمل يعيش في الواجهة على localStorage.
المرجع الكامل: BACKEND-AI-REFERENCE.md: §3 المعمارية، §4 قاعدة البيانات، §5 الـ API، §6 قواعد العمل، §7 القرارات، §8 قاعدة الكمية، §9 ترتيب التنفيذ، §10 قواعد الـ AI.
```

---

## 2. Stack and Hard Constraints

### 2.1 الـ Stack المؤكد

| العنصر | القيمة المؤكدة | المصدر |
|---|---|---|
| الإطار | `.NET Framework 4.8`، `TargetFramework=net48` | `[CODE]` `backend/Omar.Backend/Omar.Backend.csproj` |
| المعمارية | `PlatformTarget=x86`، `Platforms=x86` | `[CODE]` نفس الملف |
| لغة C# | `LangVersion=7.3` | `[CODE]` نفس الملف |
| نوع الخرج | `OutputType=Exe` (تطبيق كونسول) | `[CODE]` نفس الملف |
| SQLite | `System.Data.SQLite.Core` إصدار `1.0.119` | `[CODE]` نفس الملف |
| مراجع الإطار | `System.Configuration`، `System.Web.Extensions` | `[CODE]` نفس الملف |
| الإصدار | `1.0.0`، ويُقرأ من `App.config` لا من الكود | `[CODE]` `ServerSettings.cs`, `App.config` |
| نظام التشغيل المستهدف | Windows 7 32-bit | `[DOC-INV]` مقدمة الوثيقة (شرط الحفاظ على `.NET Framework 4.8` وSQLite x86) |

### 2.2 القيود الصلبة، وأثر كل قيد على الكود

| # | القيد | الأثر العملي على أي كود جديد | المصدر |
|---|---|---|---|
| C1 | المال بالقرش في أعمدة `*Piasters` من نوع INTEGER | لا `double`، لا `decimal`، لا `Math.Round` على مبلغ، ولا تحويل إلى جنيه داخل الـ Backend. العرض بالجنيه مسؤولية الواجهة | `[DOC-INV §22.1]`، `[DOC-CO §مقدمة]` |
| C2 | الكميات أعداد صحيحة | لا `quantityMilli` في الـ Backend، ولا قبول كسر من أي API | `[DOC-INV §1.3]`، `[DOC-INV §28 قرار معتمد]` |
| C3 | `ProductId` هو الهوية، والكود قابل للتعديل | لا مفتاح أجنبي على `Code`، ولا بحث تاريخي بالكود | `[DOC-INV §2.1]` |
| C4 | الأسعار الحالية لا تعيد تسعير التاريخ | كل عملية تحمل لقطة سعرها وتكلفتها | `[DOC-INV §7]` |
| C5 | لا رصيد سالب في أي موقع | تحقق داخل المعاملة + `CHECK(Quantity >= 0)` | `[DOC-INV §6.6]`، `[CODE]` `DatabaseMigrations.cs` |
| C6 | لا تعديل يدوي للرصيد | كل تغيير يمر بحركة `InventoryEvent` | `[DOC-INV §6.6]` |
| C7 | معاملة واحدة لكل عملية | `BEGIN`/`COMMIT` واحد، و`SAVEPOINT` للخطوات القابلة للتراجع | `[DOC-INV §6.6]`، `[CODE]` `InventoryFoundationService.cs` |
| C8 | Idempotency إلزامي | مفتاح طلب + بصمة محتوى، وإعادة الإرسال تعيد النتيجة لا تنفذ مرة ثانية | `[DOC-INV §26.4]`، `[CODE]` `RequestDeduplicationService.cs` |
| C9 | التاريخ التشغيلي `OperationalDateKey` | لا ساعة جهاز Windows، ولا `CURRENT_TIMESTAMP` كتاريخ تشغيلي | `[DOC-CO §3.7]` |
| C10 | تسلسل عام واحد على مستوى المشروع | لا تسلسل لكل نوع، ولا مفتاح مركب `(OperatingDate, SequenceNumber)` | `[DOC-CO §3.7]` |
| C11 | الواجهة لا تتغير | لا تعديل في `css/`، `index.html`، التصميم، الألوان، التخطيط، أو سلوك الواجهة المرئي | طلب المستخدم في تكليف هذا المستند |
| C12 | تشغيل محلي فقط | `ServerPrefix` يرفض أي مضيف غير `127.0.0.1` أو `localhost` | `[CODE]` `ServerSettings.cs` |

### 2.3 ما لا يجوز إدخاله

- أي حزمة NuGet جديدة بلا موافقة صريحة (الاستثناءات الحالية فقط: `System.Data.SQLite.Core`, `Microsoft.NETFramework.ReferenceAssemblies.net48`).
- أي ORM أو مُولِّد كود أو إطار DI.
- أي `async`/`await` في مسار قاعدة البيانات بلا موافقة: المشروع كله متزامن، والـ SQLite x86 محلي.
- أي تشغيل لخدمة خارجية أو شبكة خارج loopback.

---

## 3. Architecture

### 3.1 نموذج التشغيل (Process Model)

`[CODE]` `Program.cs`: تسلسل بدء التشغيل الفعلي، وهو العقد الذي يبنى عليه أي إضافة:

1. `ServerSettings.Load(args)` يقرأ الإعدادات ويتحقق من أن المضيف loopback.
2. `new SqliteDatabase(settings.DatabasePath)` يحسب المسار وينشئ المجلد.
3. `database.TestConnection()` اختبار `SELECT 1`، وفشله يوقف التشغيل.
4. `new DatabaseSchema(database).Initialize()` يهيّئ المخطط والترحيل.
5. `new LocalHttpServer(settings, database)` ثم `server.Start()`.
6. `Console.CancelKeyPress` يضبط `Shutdown`، ويبدأ `server.Run` على Thread خلفي.
7. أي استثناء في هذه السلسلة: `RuntimeLog.Error("Startup", ...)`، و`Environment.ExitCode = 1`.
8. `finally`: إغلاق الخادم، ثم `SqliteDatabase.Dispose()` الذي ينفذ `SQLiteConnection.ClearAllPools()`.

**أثران يجب أن يعرفهما الـ AI:**

- عملية واحدة فقط تملك قاعدة البيانات. لا خدمة Windows، لا عمليات متعددة، لا خدمة مصاحبة.
- كل طلب HTTP يفتح اتصال SQLite جديدًا من `SqliteDatabase.OpenConnection()`. لا اتصال مشترك بين الطلبات، ولا `DbContext`.

### 3.2 الخادم المحلي (Local HTTP Server)

`[CODE]` `Http/LocalHttpServer.cs`، `Http/JsonResponse.cs`، `ServerSettings.cs`.

| الخاصية | الواقع المؤكد | الأثر |
|---|---|---|
| البادئة | `http://127.0.0.1:5080/` من `App.config`، ويُرفض أي مضيف آخر | لا استماع على الشبكة |
| التنفيذ | `System.Net.HttpListener` | على Windows 7 قد يحتاج `netsh http add urlacl` للمستخدم غير المدير؛ غير موثّق في المستودع |
| الطرق المسموحة | `GET` فقط؛ أي طريقة أخرى ترجع 405 `method_not_allowed` | إضافة `POST`/`PUT`/`PATCH` تحتاج تعديل `Handle` |
| المسارات | `/api/health` فقط؛ أي مسار آخر 404 `not_found` | لا توجيه (router) موجود، ويجب بناؤه |
| التسلسل | `Run()` يستدعي `GetContext()` ثم `Handle(context)` **متزامنًا** داخل حلقة واحدة | الطلبات تُعالَج واحدًا بعد الآخر؛ أي عملية طويلة تحجب كل ما بعدها |
| JSON | `JsonResponse` يبني النصوص يدويًا، و`Escape` يعالج `\ " \r \n` فقط | لا مُسلسِل JSON حقيقي؛ إضافة استجابات معقدة تحتاج مُسلسِلًا آمنًا |
| الأخطاء | `{"error":"...","message":"..."}` | هذا هو غلاف الخطأ القائم، ويُبنى عليه |
| الصحة | 200 عند نجاح الاتصال، 503 عند فشله، مع `{status, database, version, framework}` | العقد الوحيد الموجود اليوم |
| CORS | لا رؤوس CORS إطلاقًا | الواجهة تُفتح غالبًا من `file://`، فالاتصال بها لاحقًا يحتاج قرارًا (انظر §5.1) |
| المصادقة | لا شيء | `[DOC-INV §26.4]` ينص أن loopback ليس تصريح صلاحية |

### 3.3 الوصول إلى SQLite

`[CODE]` `Data/SqliteDatabase.cs`:

- سلسلة الاتصال: `DataSource = DatabasePath`، `Version = 3`، `FailIfMissing = false`، `ReadOnly = false`.
- عند كل `OpenConnection()`: `PRAGMA foreign_keys = ON; PRAGMA busy_timeout = 5000; PRAGMA synchronous = NORMAL;`.
- **لا `journal_mode = WAL`**، أي أن الوضع الافتراضي (rollback journal) هو المستخدم. تغييره قرار أداء وتزامن، لا يُتخذ من تلقاء الـ AI.
- لا معاملات موزعة، ولا قفل على مستوى التطبيق. التزامن يُضبط بـ `busy_timeout` وبشرط التحديث المشروط (مثال: `UPDATE ... WHERE Quantity >= @quantity` ثم فحص عدد الصفوف المتأثرة).

### 3.4 آلية الترحيل (Migration Mechanism)

`[CODE]` `Data/DatabaseSchema.cs`، `Data/DatabaseMigrations.cs`.

- الإصدار الحالي: `public const int CurrentVersion = 2;`.
- الإصدار محفوظ في `AppSetting` بالمفتاح `schema.version`.
- `Initialize()` يعمل داخل معاملة واحدة وبالترتيب: إنشاء `AppSetting`، قراءة الإصدار، **رفض** قاعدة أحدث من التطبيق (`Database schema is newer than this application supports.`)، `EnsureVersionOneTables`، ضبط الإصدار 1 إن لم يوجد، ثم `MigrateToVersion2` إن كان الإصدار أقل من 2، ثم `EnsureFoundationDefaults`.
- `EnsureVersionOneTables` تستخدم `CREATE TABLE IF NOT EXISTS` وتُعاد في كل تشغيل، أي أنها آمنة التكرار.
- `MigrateToVersion2` **ليست آمنة التكرار**: تستخدم `CREATE TABLE` بلا `IF NOT EXISTS` للجدول `InventoryLocation`، و`ALTER TABLE ... ADD COLUMN`. لذلك حمايتها الوحيدة هي شرط الإصدار، ولا يجوز استدعاؤها مرتين.
- `EnsureFoundationDefaults` تبذر صفوف التسلسل بـ `ON CONFLICT DO NOTHING`، ثم `EnsurePhase2Triggers` الذي يحذف الـ triggers ويعيد إنشاءها (عدا `TR_InventoryEvent_InvalidTransfer` الذي يُنشأ بـ `IF NOT EXISTS`).
- النمط المؤكد لإضافة عمود مرتبط بمفتاح أجنبي في هذا المشروع: `ALTER TABLE InventoryEvent ADD COLUMN SourceLocationId INTEGER NULL REFERENCES InventoryLocation(LocationId);` أي عمود NULL مع `REFERENCES` في التعريف.

**قاعدة ملزمة للـ AI:** أي إصدار جديد يُضاف بدالة `MigrateToVersionN` مستقلة، ويُستدعى بشرط `version < N`، ويُرفع `CurrentVersion`، **ولا يُعدَّل `MigrateToVersion2` بعد اليوم**. وتغيير قيد على جدول قائم (مثل `CHECK` أو مفتاح أجنبي أو عمود `NOT NULL` بلا افتراضي) يحتاج إعادة بناء الجدول (إنشاء جدول جديد، نقل البيانات، إسقاط القديم، إعادة التسمية، إعادة إنشاء الفهارس والـ triggers) داخل نفس المعاملة، لأن SQLite لا يدعم `ALTER COLUMN`.

### 3.5 السجل (Logging)

`[CODE]` `RuntimeLog.cs`:

- الملف: `%LOCALAPPDATA%\OMAR\Logs\omar-backend.log`.
- دالة واحدة: `Error(context, exception)`، والسطر: `"{0:u} [MachineName] context: message"` بتوقيت UTC.
- لا مستويات (info/debug)، ولا تدوير للملف، ولا تسجيل للطلبات الناجحة.
- كل استثناء في السجل يُبتلع (`catch {}`) لأن التسجيل لا يجوز أن يمنع الإغلاق.

**أثر:** لا يوجد اليوم أثر تدقيقي للعمليات الناجحة. عند تنفيذ الوحدات المالية، الأثر التدقيقي هو الجداول نفسها (الحركات والسجلات)، لا السجل النصي. لا يُستخدم `RuntimeLog` كبديل عن حركة مالية.

### 3.6 الإعدادات (Settings)

`[CODE]` `ServerSettings.cs`, `App.config`:

| المفتاح | القيمة | ملاحظة |
|---|---|---|
| `ServerPrefix` | `http://127.0.0.1:5080/` | يُتحقق من المضيف بعد التحميل |
| `DatabasePath` | `%LOCALAPPDATA%\OMAR\Data\omar.db` | تُوسَّع متغيرات البيئة، ويُحوَّل إلى مسار مطلق |
| `ApplicationVersion` | `1.0.0` | يظهر في `/api/health` |

- تجاوزات من سطر الأوامر: `--database <path>` و`--prefix <prefix>`.
- لا ملف إعدادات مستخدم، ولا كتابة في `App.config` من الكود.

### 3.7 معالجة الأخطاء

`[CODE]` `LocalHttpServer.Handle`:

- استثناء داخل المعالجة: `RuntimeLog.Error("HTTP request handling", exception)` ثم 500 `internal_error` برسالة عامة `An internal server error occurred.`، أي أن تفاصيل الاستثناء لا تُسرَّب للعميل.
- لا توجد اليوم أنواع أخطاء أعمال. كل خطأ عمل مستقبلي يحتاج رمزًا مستقرًا في غلاف `{error, message}` (انظر §5.1.5).

**قاعدة ملزمة:** رسالة الخطأ للعميل لا تحتوي مسار ملف، ولا SQL، ولا اسم جدول. التفصيل في `RuntimeLog` فقط.

### 3.8 الحد بين خدمات الواجهة والـ API

`[CODE]` `index.html` يحمّل 19 ملف JS بالترتيب: `js/storageService.js`، ثم 11 خدمة في `js/services/`، ثم 7 وحدات في `js/modules/`، ثم `js/app.js`.

| الحقيقة | الدليل |
|---|---|
| لا يوجد أي عميل HTTP في الواجهة | بحث في `js/` و`index.html` عن `fetch(`, `XMLHttpRequest`, `/api/`, `127.0.0.1`, `API_BASE` = صفر نتيجة |
| كل الحالة في `localStorage` تحت `pepsi_inventory_frontend_v1`، بـ `schemaVersion = 10` | `js/storageService.js` |
| `storageService` هي الطبقة الوحيدة التي تلمس التخزين، وفيها `validateState` | `js/storageService.js` |
| التاريخ التشغيلي في `sessionStorage` تحت `warehouseOperationalDate` | `js/app.js`, `js/storageService.js` |
| استثناء واحد: `js/services/pledgeService.js` يقرأ ويكتب مفتاح `warehousePledges` خارج `storageService` | `js/services/pledgeService.js` |
| لا يوجد أي مسار ترحيل بيانات من `localStorage` إلى SQLite، ولا تصميم له | لا ملف ولا بند في الوثيقتين |

**الخلاصة الملزمة:** الـ Backend يُبنى من الصفر، لا يُربط بطرف قائم. أي "تكامل" يعني: بناء طبقة HTTP، ثم بناء عميل API في الواجهة، ثم ترحيل بيانات. المرحلة الأخيرة تحتاج قرار المستخدم (§7.3، G-16) ولا تبدأ قبل موافقته.

**الحد المقترح للمسؤوليات** `[PROPOSED]`:

- الـ Backend يملك: التحقق النهائي، القيود، المعاملات، التسلسل، اللقطات التاريخية، الأرصدة.
- الواجهة تملك: العرض، الإدخال، التنسيق بالجنيه، والتحقق الشكلي المبكر فقط.
- أي قاعدة في §6 موجودة في الواجهة اليوم **تنتقل** إلى الـ Backend ولا تُترك مرجعًا. وجودها في JS لا يجعلها معتمدة.


---

## 4. Database

### 4.1 المخطط الحالي: الإصدار 2 كما هو موجود فعلًا

مصدر هذا القسم بالكامل: `[CODE]` `backend/Omar.Backend/Data/DatabaseSchema.cs` و`backend/Omar.Backend/Data/DatabaseMigrations.cs`. لا شيء هنا منقول من وثيقة تصميم، ولا شيء مُفترض.

#### 4.1.1 الحالة النهائية بعد تطبيق v1 وv2 (مُعاد بناؤها حرفيًا من المصدر)

```sql
-- ===== v1: EnsureVersionOneTables (تُعاد في كل تشغيل، IF NOT EXISTS) =====
CREATE TABLE AppSetting (
  SettingKey TEXT PRIMARY KEY COLLATE NOCASE,
  SettingValue TEXT NOT NULL,
  UpdatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE Product (
  ProductId INTEGER PRIMARY KEY AUTOINCREMENT,
  Code TEXT NOT NULL COLLATE NOCASE,
  Name TEXT NOT NULL,
  IsActive INTEGER NOT NULL DEFAULT 1 CHECK(IsActive IN (0,1)),
  CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE UNIQUE INDEX UX_Product_Code ON Product(Code);

CREATE TABLE Customer (
  CustomerId INTEGER PRIMARY KEY AUTOINCREMENT,
  Code TEXT NOT NULL COLLATE NOCASE,
  Name TEXT NOT NULL,
  IsActive INTEGER NOT NULL DEFAULT 1 CHECK(IsActive IN (0,1)),
  CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE UNIQUE INDEX UX_Customer_Code ON Customer(Code);

CREATE TABLE InventorySequence (
  SequenceId INTEGER PRIMARY KEY AUTOINCREMENT,
  SequenceName TEXT NOT NULL COLLATE NOCASE,
  LastSequenceNumber INTEGER NOT NULL DEFAULT 0 CHECK(LastSequenceNumber >= 0),
  UpdatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE UNIQUE INDEX UX_InventorySequence_Name ON InventorySequence(SequenceName);

CREATE TABLE InventoryEvent (            -- v1 ثم أُضيفت أعمدة v2
  InventoryEventId INTEGER PRIMARY KEY AUTOINCREMENT,
  ProductId INTEGER NOT NULL,
  SequenceNumber INTEGER NOT NULL,
  EventType TEXT NOT NULL CHECK(EventType IN ('RECEIPT','ISSUE','ADJUSTMENT')),
  Quantity INTEGER NOT NULL CHECK(Quantity >= 0),
  UnitCostPiasters INTEGER NOT NULL CHECK(UnitCostPiasters >= 0),
  EventAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  -- أعمدة v2:
  MovementType TEXT NOT NULL DEFAULT 'ADJUSTMENT',
  SourceLocationId INTEGER NULL REFERENCES InventoryLocation(LocationId),
  DestinationLocationId INTEGER NULL REFERENCES InventoryLocation(LocationId),
  OperationalDateKey TEXT NULL,
  ReferenceType TEXT NOT NULL DEFAULT 'LEGACY',
  ReferenceId TEXT NOT NULL DEFAULT 'LEGACY',
  OriginalInventoryEventId INTEGER NULL REFERENCES InventoryEvent(InventoryEventId),
  IsReversal INTEGER NOT NULL DEFAULT 0 CHECK(IsReversal IN (0,1)),
  CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY(ProductId) REFERENCES Product(ProductId) ON UPDATE CASCADE ON DELETE RESTRICT
);
CREATE UNIQUE INDEX UX_InventoryEvent_SequenceNumber ON InventoryEvent(SequenceNumber);
CREATE INDEX IX_InventoryEvent_Product ON InventoryEvent(ProductId);
CREATE INDEX IX_InventoryEvent_ProductLocation ON InventoryEvent(ProductId,DestinationLocationId,SourceLocationId);
CREATE INDEX IX_InventoryEvent_Sequence ON InventoryEvent(SequenceNumber);

CREATE TABLE CustomerLedgerEntry (       -- v1 ثم أُضيفت أعمدة v2
  LedgerEntryId INTEGER PRIMARY KEY AUTOINCREMENT,
  CustomerId INTEGER NOT NULL,
  AmountPiasters INTEGER NOT NULL CHECK(AmountPiasters >= 0),
  EntryType TEXT NOT NULL CHECK(EntryType IN ('DEBIT','CREDIT')),
  ReferenceType TEXT NOT NULL,
  ReferenceId TEXT NOT NULL,
  EntryAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  -- أعمدة v2:
  MovementType TEXT NOT NULL DEFAULT 'LEGACY',
  SignedAmountPiasters INTEGER NOT NULL DEFAULT 0,
  OperationalDateKey TEXT NULL,
  OriginalLedgerEntryId INTEGER NULL REFERENCES CustomerLedgerEntry(LedgerEntryId),
  IsReversal INTEGER NOT NULL DEFAULT 0 CHECK(IsReversal IN (0,1)),
  FOREIGN KEY(CustomerId) REFERENCES Customer(CustomerId) ON UPDATE CASCADE ON DELETE RESTRICT
);
CREATE INDEX IX_CustomerLedgerEntry_Customer ON CustomerLedgerEntry(CustomerId);
CREATE UNIQUE INDEX UX_CustomerLedgerReference_Movement
  ON CustomerLedgerEntry(ReferenceType,ReferenceId,MovementType);   -- حل محل UX_CustomerLedgerEntry_Reference
CREATE INDEX IX_CustomerLedgerEntry_CustomerSequence ON CustomerLedgerEntry(CustomerId,LedgerEntryId);

CREATE TABLE RequestDeduplication (      -- v1 ثم أُضيفت أعمدة v2
  RequestKey TEXT PRIMARY KEY COLLATE NOCASE,
  RequestType TEXT NOT NULL,
  FirstSeenAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  ExpiresAtUtc TEXT NOT NULL,
  -- أعمدة v2:
  PayloadHash TEXT NOT NULL DEFAULT '',
  Status TEXT NOT NULL DEFAULT 'COMPLETED',
  ResultReferenceType TEXT NULL,
  ResultReferenceId TEXT NULL,
  UpdatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IX_RequestDeduplication_Expiry ON RequestDeduplication(ExpiresAtUtc);
CREATE INDEX IX_RequestDeduplication_Operation_Fingerprint ON RequestDeduplication(RequestType,PayloadHash);

-- ===== v2: MigrateToVersion2 =====
CREATE TABLE InventoryLocation (
  LocationId INTEGER PRIMARY KEY AUTOINCREMENT,
  Code TEXT NOT NULL COLLATE NOCASE,
  Name TEXT NOT NULL,
  LocationType TEXT NOT NULL CHECK(LocationType IN ('WAREHOUSE','VEHICLE')),
  VehicleReferenceId TEXT NULL,
  IsActive INTEGER NOT NULL DEFAULT 1 CHECK(IsActive IN (0,1)),
  UNIQUE(Code)
);

CREATE TABLE InventoryBalance (
  ProductId INTEGER NOT NULL,
  LocationId INTEGER NOT NULL,
  Quantity INTEGER NOT NULL DEFAULT 0 CHECK(Quantity >= 0),
  UpdatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY(ProductId,LocationId),
  FOREIGN KEY(ProductId) REFERENCES Product(ProductId) ON UPDATE CASCADE ON DELETE RESTRICT,
  FOREIGN KEY(LocationId) REFERENCES InventoryLocation(LocationId) ON UPDATE CASCADE ON DELETE RESTRICT
);

CREATE TABLE InventoryLot (
  InventoryLotId INTEGER PRIMARY KEY AUTOINCREMENT,
  ProductId INTEGER NOT NULL,
  SourceReferenceType TEXT NOT NULL,
  SourceReferenceId TEXT NOT NULL,
  SequenceNumber INTEGER NOT NULL UNIQUE,
  QuantityOriginal INTEGER NOT NULL CHECK(QuantityOriginal >= 0),
  QuantityRemaining INTEGER NOT NULL CHECK(QuantityRemaining >= 0),
  UnitCostPiasters INTEGER NOT NULL CHECK(UnitCostPiasters >= 0),
  ReceivedAtOperationalDate TEXT NOT NULL,
  CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CHECK(QuantityRemaining <= QuantityOriginal),
  FOREIGN KEY(ProductId) REFERENCES Product(ProductId) ON UPDATE CASCADE ON DELETE RESTRICT
);
CREATE INDEX IX_InventoryLot_FIFO ON InventoryLot(ProductId,SequenceNumber,InventoryLotId);

CREATE TABLE InventoryLotConsumption (
  ConsumptionId INTEGER PRIMARY KEY AUTOINCREMENT,
  InventoryLotId INTEGER NOT NULL,
  InventoryEventId INTEGER NOT NULL,
  Quantity INTEGER NOT NULL CHECK(Quantity > 0),
  UnitCostPiasters INTEGER NOT NULL CHECK(UnitCostPiasters >= 0),
  CreatedAtUtc TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
  UNIQUE(InventoryLotId,InventoryEventId),
  FOREIGN KEY(InventoryLotId) REFERENCES InventoryLot(InventoryLotId),
  FOREIGN KEY(InventoryEventId) REFERENCES InventoryEvent(InventoryEventId)
);
```

#### 4.1.2 الـ Triggers الموجودة

| الـ Trigger | التوقيت | ما يفرضه |
|---|---|---|
| `TR_CustomerLedger_SignedAmount_Insert` | `BEFORE INSERT` على `CustomerLedgerEntry` | يمنع عدم تطابق `SignedAmountPiasters` مع `EntryType` و`AmountPiasters`، ويمنع `SignedAmountPiasters = 0` برسالة `Invalid signed customer ledger amount` |
| `TR_CustomerLedger_SignedAmount_Update` | `BEFORE UPDATE OF SignedAmountPiasters,AmountPiasters,EntryType` | نفس القاعدة على التعديل |
| `TR_InventoryEvent_InvalidTransfer` | `BEFORE INSERT` على `InventoryEvent` | يرفض أي `MovementType` خارج 12 قيمة: `OPENING, RECEIPT, TRANSFER, LOAD, SALE, CUSTOMER_RETURN, VEHICLE_RETURN, DAMAGE, LOSS, GAIN, ADJUSTMENT, REVERSAL` |

#### 4.1.3 البذور (Seeds) التي تُكتب في كل تشغيل

| الصف | القيمة |
|---|---|
| `InventorySequence('inventory.event')` | `LastSequenceNumber = 0` |
| `InventorySequence('customer.ledger')` | `LastSequenceNumber = 0` |
| `InventoryLocation('MAIN-WAREHOUSE', 'المخزن الرئيسي', 'WAREHOUSE')` | موقع واحد |

#### 4.1.4 ما يثبته هذا المخطط، وما لا يثبته

| يثبت | لا يثبت |
|---|---|
| منتج بمعرّف وكود فريد واسم وحالة | **لا سعر شراء، لا سعر بيع، لا وحدة قياس، لا `UpdatedAtUtc`** في `Product` |
| عميل بمعرّف وكود واسم وحالة | **لا هاتف، لا عنوان** في `Customer` |
| حركة مخزون بمنتج وتسلسل ونوع وكمية وتكلفة ومواقع ومرجع وإلغاء | لا `BalanceAfterQuantity`، ولا `LocationBalanceAfterQuantity`، ولا `Direction` |
| رصيد لكل (منتج، موقع) مع منع السالب | لا تحقق من معادلة الإجمالي، ولا رصيد دفعة لكل موقع |
| دفعة FIFO (أصلية، متبقية، تكلفة قرش، تاريخ استلام، تسلسل) | لا ربط بين الدفعة والموقع، ولا استهلاك مضمون عند كل خروج |
| استهلاك دفعة مرتبط بحركة وكمية وتكلفة | لا تحقق أن مجموع الاستهلاك لا يتجاوز الأصل |
| دفتر عميل بمبلغ موقّع ونوع حركة ومرجع وإلغاء | لا جدول فواتير، ولا تحصيلات، ولا رصيد مرحّل مخزّن |
| منع تكرار الطلبات بمفتاح وبصمة وحالة | لا ربط بين المفتاح ومسار HTTP بعد |
| موقع مخزون بنوع `WAREHOUSE`/`VEHICLE` وبـ`VehicleReferenceId` نصي | لا كيان `Vehicle` ولا `Driver` ولا `Trip` |

#### 4.1.5 ملاحظات دقيقة يجب أن يعرفها الـ AI قبل أي migration

1. **`EventType` و`MovementType` نظامان متعارضان:** `EventType` مقيّد بـ `CHECK IN ('RECEIPT','ISSUE','ADJUSTMENT')`، بينما `MovementType` يسمح 12 قيمة بـ trigger. والخدمة الحالية `InventoryFoundationService.Transfer` تكتب `EventType = 'ADJUSTMENT'` دائمًا مع `MovementType` الحقيقي.
2. **الخدمة ترفض أنواعًا يسمح بها الـ trigger:** `ValidateMovement` تقبل فقط `TRANSFER, LOAD, SALE, VEHICLE_RETURN, DAMAGE, LOSS, ADJUSTMENT, REVERSAL` وترفض `OPENING` و`RECEIPT` و`CUSTOMER_RETURN` و`GAIN`. أي تنفيذ للأصناف أو التزويد يحتاج إضافة صريحة لهذه الأنواع في الخدمة.
3. **`Quantity >= 0` في `InventoryEvent`:** الحركة لا تحمل إشارة، والاتجاه يُستنتج من نوع الحركة والمواقع. أي قراءة للاتجاه تعتمد على اتفاق لا على قيد.
4. **`InventoryLotConsumption` بلا `ON DELETE`:** المفاتيح الأجنبية هنا بلا سلوك حذف، أي `NO ACTION`.
5. **`CustomerLedgerEntry.MovementType` بلا `CHECK`:** يمكن إضافة قيم جديدة (`SALE`, `PAYMENT`, `PRIOR_DEBT_COLLECTION`, ...) بلا migration. القيد الوحيد هو اتساق المبلغ الموقّع.
6. **`InventoryLocation.Code` فريد بحساسية حالة الأحرف (`COLLATE NOCASE` مع `UNIQUE(Code)`)**، و`VehicleReferenceId` نصي اختياري بلا ربط نوعي بكيان عربية.
7. **`AppSetting` يُنشأ مرتين بنفس التعريف** في `Initialize` و`EnsureVersionOneTables`، و`<AssemblyName>` مكرر مرتين في `.csproj`. غير مؤثر وظيفيًا، ولا يجوز الاعتماد على التكرار كدليل تصميم.
8. **لا فهرس على `InventoryEvent(OperationalDateKey)`** ولا على `CustomerLedgerEntry(OperationalDateKey)`، ولا على `InventoryBalance(LocationId)`. أي استعلام تقارير بالتاريخ التشغيلي سيحتاج فهرسًا في v3.

### 4.2 المخطط المستهدف: الوحدات التي تحددها الوثائق

> **تحذير إلزامي:** كل ما في هذا القسم `[PROPOSED]` إلا ما نُسب صريحًا إلى بند في وثيقة. أسماء الجداول والأعمدة المذكورة كتصميم في الوثائق مأخوذة كما هي. أما ما لم تسمّه الوثائق (جداول حساب الشركة، الخزنة، الفواتير، بنودها) فأسماؤه **اقتراح من إعداد هذا المستند**، ويحتاج تثبيتًا من المستخدم قبل كتابته في migration. لا يجوز أن يبني الـ AI على اسم مقترح كأنه معتمد.

#### 4.2.1 توسيع `Product` `[DOC-INV §2.1, §11.1]`

| العمود | النوع | القيد المقترح | المصدر |
|---|---|---|---|
| `OriginalUnit` | `TEXT NOT NULL DEFAULT ''` | وحدة القياس الأصلية، لا تُعدَّل بعد الإنشاء | `[DOC-INV §2.2]` |
| `DisplayUnit` | `TEXT NOT NULL DEFAULT ''` | التسمية الظاهرة، قابلة للتعديل | `[DOC-INV §2.2]` |
| `PurchasePricePiasters` | `INTEGER NOT NULL DEFAULT 0 CHECK(>= 0)` | سعر الشراء الحالي، يغذي دفعات التزويد الجديدة فقط | `[DOC-INV §2.1, §5.3]` |
| `SalePricePiasters` | `INTEGER NOT NULL DEFAULT 0 CHECK(>= 0)` | سعر البيع الحالي، يُطبق على كل المخزون والعمليات الجديدة | `[DOC-INV §2.1, §7.2]` |
| `UpdatedAtUtc` | `TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP` | آخر تعديل | `[DOC-INV §2.1]` |

ملاحظات تنفيذية:
- الإضافة بعمود بقيمة افتراضية فقط. `NOT NULL` بلا افتراضي مستحيل على جدول قائم في SQLite.
- قاعدة "الوحدة الأصلية لا تتغير" لا تُفرض بقيد قاعدة بيانات، بل بخدمة ترفض تعديلها. `[DOC-INV §2.2]` ينص على أنها ثابتة تاريخيًا ولا يطلب trigger.
- لا يجوز إعادة تسمية `Code` إلى `ProductCode` ولا `Name` إلى `ProductName`: `[DOC-INV §2.1]` يجيز الإبقاء على أسماء SQL الحالية.

#### 4.2.2 توسيع `Customer` `[DOC-INV §30.2]`

| العمود | النوع | القيد المقترح | المصدر |
|---|---|---|---|
| `Phone` | `TEXT NULL` | لا يتكرر بين أي عميلين، نشطًا كان أو معطلًا | `[DOC-INV §30.2, §30.4]` |
| `Address` | `TEXT NULL` | اختياري | `[DOC-INV §30.2]` |

- منع التكرار يحتاج فهرسًا فريدًا جزئيًا، مثال `[PROPOSED]`: `CREATE UNIQUE INDEX UX_Customer_Phone ON Customer(Phone) WHERE Phone IS NOT NULL AND Phone <> '';`.
- **لا يجوز تنفيذ هذا الفهرس قبل قرار توحيد أرقام الهاتف**، لأن التوحيد يغيّر ما يُقارن (§7.3، G-08).

#### 4.2.3 `Vehicle` و`Driver` `[DOC-INV §25.1, §25.2]`

| `Vehicle` | النوع | القيد | `Driver` | النوع | القيد |
|---|---|---|---|---|---|
| `VehicleId` | `INTEGER PRIMARY KEY AUTOINCREMENT` | ثابت | `DriverId` | `INTEGER PRIMARY KEY AUTOINCREMENT` | ثابت |
| `Name` | `TEXT NOT NULL` | قابل للتكرار (لا `UNIQUE`) | `Name` | `TEXT NOT NULL` | قابل للتكرار صريحًا `[DOC-INV §25.2]` |
| `IsActive` | `INTEGER NOT NULL DEFAULT 1` | `CHECK IN (0,1)` | `IsActive` | `INTEGER NOT NULL DEFAULT 1` | `CHECK IN (0,1)` |
| `CreatedAtUtc` | `TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP` | | `CreatedAtUtc` | `TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP` | |
| `UpdatedAtUtc` | `TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP` | | `UpdatedAtUtc` | `TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP` | |

- لا حذف فيزيائي: التعطيل فقط `[DOC-INV §16.1, §25.1]`. سياسة التعطيل نفسها غير محسومة (§7.3، G-06).
- ربط `InventoryLocation.VehicleReferenceId` بهوية `Vehicle` محسوم بقرار المستخدم: `INTEGER NULL` مع مفتاح أجنبي إلى `Vehicle(VehicleId)` (§7.1، D-10). العمود الحالي في v2 نصّي بلا مفتاح، ويُعاد بناؤه في v3.

#### 4.2.4 `Trip` `[DOC-INV §25.3]`

| العمود | النوع | القيد | المصدر |
|---|---|---|---|
| `TripId` | `INTEGER PRIMARY KEY AUTOINCREMENT` | ثابت | `[DOC-INV §25.3]` |
| `TripNumber` | `TEXT NOT NULL UNIQUE` | رقم الطلعة المعروض | `[DOC-INV §19]` |
| `DailyNumber` | `INTEGER NOT NULL CHECK(> 0)` | تسلسل يومي | `[DOC-INV §19, §25.3]` |
| `OperationalDateKey` | `TEXT NOT NULL` | `YYYY-MM-DD` | `[DOC-INV §25.3]` |
| `VehicleId` | `INTEGER NOT NULL` | `REFERENCES Vehicle(VehicleId)` `ON DELETE RESTRICT` | `[DOC-INV §25.3]` |
| `DriverId` | `INTEGER NOT NULL` | `REFERENCES Driver(DriverId)` `ON DELETE RESTRICT` | `[DOC-INV §25.3]` |
| `VehicleNameSnapshot` | `TEXT NOT NULL` | لقطة اسم وقت الإنشاء | `[DOC-INV §19]` |
| `DriverNameSnapshot` | `TEXT NOT NULL` | لقطة اسم وقت الإنشاء | `[DOC-INV §19]` |
| `Status` | `TEXT NOT NULL` | `CHECK IN ('ON_ROAD','RETURN_RECORDED_INTERNAL','CLOSED')` | `[DOC-INV §18]` |
| `RequestKey` | `TEXT NOT NULL UNIQUE` | مفتاح idempotency | `[DOC-INV §25.3]` |
| `CreatedAtUtc` | `TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP` | | `[DOC-INV §25.3]` |
| `ClosedAtUtc` | `TEXT NULL` | وقت الإغلاق الناجح | `[PROPOSED]` |

قيود إضافية: `UNIQUE(OperationalDateKey, DailyNumber)` `[DOC-INV §25.3]`. الحالة المعروضة في الواجهة (`open`/`returned`) ليست عمودًا في الـ Backend؛ هي اشتقاق: `CLOSED` تصبح `returned`، وغيرها `open` `[DOC-INV §27.4]`.

#### 4.2.5 `TripItem` `[DOC-INV §25.4]`

| العمود | النوع | القيد |
|---|---|---|
| `TripItemId` | `INTEGER PRIMARY KEY AUTOINCREMENT` | |
| `TripId` | `INTEGER NOT NULL` | `REFERENCES Trip(TripId)` `ON DELETE RESTRICT` |
| `ProductId` | `INTEGER NOT NULL` | `REFERENCES Product(ProductId)` `ON DELETE RESTRICT` |
| `ProductCodeSnapshot` | `TEXT NOT NULL` | لقطة كود وقت التحميل `[DOC-INV §19]` |
| `ProductNameSnapshot` | `TEXT NOT NULL` | لقطة اسم |
| `UnitSnapshot` | `TEXT NOT NULL` | لقطة وحدة |
| `AppliedSalePricePiasters` | `INTEGER NOT NULL CHECK(>= 0)` | سعر البيع المعتمد وقت التحميل `[DOC-INV §19, §21]` |
| `InitialIssuedQuantity` | `INTEGER NOT NULL DEFAULT 0 CHECK(>= 0)` | صفر لصنف جاء من تزويدة تحميلة فقط `[DOC-INV §20]` |
| `CreatedAtUtc` | `TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP` | |

قيود: `UNIQUE(TripId, ProductId)` يمنع تحميل الصنف مرتين `[DOC-INV §25.4]`.

**توقيت اللقطة:** سعر البيع يُلتقط عند إنشاء/تحميل الطلعة، لا عند الراجع ولا عند تغيّر سعر المنتج. `[DOC-INV §19]` ينص على الحفاظ على هذا التوقيت ما لم يُعتمد تغييره.

#### 4.2.6 `TripRestock` `[DOC-INV §25.5]`

| العمود | النوع | القيد |
|---|---|---|
| `TripRestockId` | `INTEGER PRIMARY KEY AUTOINCREMENT` | |
| `TripId` | `INTEGER NOT NULL` | `REFERENCES Trip(TripId)` |
| `ProductId` | `INTEGER NOT NULL` | `REFERENCES Product(ProductId)` |
| `Quantity` | `INTEGER NOT NULL CHECK(> 0)` | |
| `OperationalDateKey` | `TEXT NOT NULL` | |
| `RequestId` | `TEXT NOT NULL` | مفتاح idempotency للتزويدة |
| `InventoryEventId` | `INTEGER NOT NULL` | `REFERENCES InventoryEvent(InventoryEventId)`، حركة النقل |
| `CreatedAtUtc` | `TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP` | |

قيود: `UNIQUE(TripId, ProductId, RequestId)` `[DOC-INV §25.5]`. كل تزويدة صف مستقل حتى لنفس الصنف في نفس اليوم `[DOC-INV §20]`.

#### 4.2.7 `TripReturn` و`TripReturnItem` `[DOC-INV §25.6]`

| `TripReturn` | النوع | القيد |
|---|---|---|
| `TripReturnId` | `INTEGER PRIMARY KEY AUTOINCREMENT` | |
| `TripId` | `INTEGER NOT NULL UNIQUE` | **سجل راجع واحد لكل طلعة** `[DOC-INV §21, §25.6]` |
| `CashReturnedPiasters` | `INTEGER NOT NULL CHECK(>= 0)` | المصدر المعتمد لنقد الطلعة `[DOC-INV §21, §23.3]` |
| `ReviewReason` | `TEXT NULL` | سبب مراجعة فرق `[DOC-INV §16.3, §25.6]` |
| `OperationalDateKey` | `TEXT NOT NULL` | |
| `CreatedAtUtc` | `TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP` | |

| `TripReturnItem` | النوع | القيد |
|---|---|---|
| `TripReturnItemId` | `INTEGER PRIMARY KEY AUTOINCREMENT` | |
| `TripReturnId` | `INTEGER NOT NULL` | `REFERENCES TripReturn(TripReturnId)` |
| `ProductId` | `INTEGER NOT NULL` | `REFERENCES Product(ProductId)` |
| `InventoryLotId` | `INTEGER NOT NULL` | `REFERENCES InventoryLot(InventoryLotId)`، **إلزامي لكل مكوّن** `[DOC-INV §21, §25.6]` |
| `ReturnedQuantity` | `INTEGER NOT NULL CHECK(> 0)` | |
| `CreatedAtUtc` | `TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP` | |

قيود: `UNIQUE(TripReturnId, ProductId, InventoryLotId)`. التكلفة **لا تُخزَّن كسعر راجع مستقل**، بل تُقرأ من `InventoryLot.UnitCostPiasters` `[DOC-INV §21, §25.6, §28 قرار معتمد]`.

#### 4.2.8 `TripCashHandover` `[DOC-INV §25.8]`

| العمود | النوع | القيد |
|---|---|---|
| `CashHandoverId` | `INTEGER PRIMARY KEY AUTOINCREMENT` | |
| `TripId` | `INTEGER NOT NULL UNIQUE` | منع تكرار التسليم `[DOC-INV §23.3]` |
| `TripReturnId` | `INTEGER NOT NULL` | `REFERENCES TripReturn(TripReturnId)` |
| `ExpectedAmountPiasters` | `INTEGER NOT NULL CHECK(>= 0)` | لقطة تساوي `TripReturn.CashReturnedPiasters`، وليست مبلغًا جديدًا `[DOC-INV §25.8]` |
| `OperationalDateKey` | `TEXT NOT NULL` | |
| `ReferenceType` / `ReferenceId` | `TEXT NOT NULL` | مرجع داخلي ثابت |
| `CreatedAtUtc` | `TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP` | |

**ممنوع** أن يقبل API الإغلاق حقل مبلغ من العميل `[DOC-INV §23.3]`.

#### 4.2.9 `TripLotAllocation` `[DOC-INV §25.9]`

| العمود | النوع | القيد |
|---|---|---|
| `TripLotAllocationId` | `INTEGER PRIMARY KEY AUTOINCREMENT` | |
| `TripId` | `INTEGER NOT NULL` | `REFERENCES Trip(TripId)` |
| `ProductId` | `INTEGER NOT NULL` | `REFERENCES Product(ProductId)` |
| `InventoryLotId` | `INTEGER NOT NULL` | `REFERENCES InventoryLot(InventoryLotId)` |
| `LocationId` | `INTEGER NOT NULL` | `REFERENCES InventoryLocation(LocationId)` |
| `AllocatedQuantity` | `INTEGER NOT NULL CHECK(>= 0)` | الحصة الأصلية |
| `RemainingQuantity` | `INTEGER NOT NULL CHECK(>= 0)` مع `CHECK(RemainingQuantity <= AllocatedQuantity)` | المتبقي داخل العربية |
| `ReferenceType` / `ReferenceId` | `TEXT NOT NULL` | حركة التحميل أو التزويد |
| `CreatedAtUtc` | `TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP` | |

قيود: `UNIQUE(TripId, InventoryLotId, LocationId, ReferenceId)` `[DOC-INV §25.9]`. الغرض: منع خلط حصص دفعتين أو طلعتين `[DOC-INV §9.2.1]`.

#### 4.2.10 `InventoryLotBalance` `[DOC-INV §9.2.1]`

| العمود | النوع | القيد |
|---|---|---|
| `InventoryLotId` | `INTEGER NOT NULL` | `REFERENCES InventoryLot(InventoryLotId)` |
| `LocationId` | `INTEGER NOT NULL` | `REFERENCES InventoryLocation(LocationId)` |
| `Quantity` | `INTEGER NOT NULL CHECK(>= 0)` | |
| `UpdatedAtUtc` | `TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP` | |

`PRIMARY KEY(InventoryLotId, LocationId)`. القيد الملزم: مجموع `Quantity` لكل دفعة عبر المواقع يساوي الكمية المتاحة من الدفعة `[DOC-INV §9.2.1]`. الوثيقة تسميه `InventoryLotBalance` أو `InventoryLotLocationBalance`، والاسم الأول معتمد هنا.

#### 4.2.11 `CustomerInvoice` و`CustomerInvoiceItem` `[DOC-INV §25.7, §22]`

الوثيقة تقول "يمكن إعادة استخدام كيان الفاتورة الحالي إن وُجد"، وهو **غير موجود** في المخطط. الأسماء التالية `[PROPOSED]`، والحقول مأخوذة من معادلات `[DOC-INV §22.1]`.

| `CustomerInvoice` | النوع | القيد | المصدر |
|---|---|---|---|
| `CustomerInvoiceId` | `INTEGER PRIMARY KEY AUTOINCREMENT` | | |
| `InvoiceNumber` | `TEXT NOT NULL UNIQUE` | رقم معروض | `[PROPOSED]` |
| `CustomerId` | `INTEGER NOT NULL` | `REFERENCES Customer(CustomerId)` `ON DELETE RESTRICT` | `[DOC-INV §30.9]` |
| `TripId` | `INTEGER NULL` | `REFERENCES Trip(TripId)` `ON DELETE RESTRICT` | `[DOC-INV §22]` |
| `OperationalDateKey` | `TEXT NOT NULL` | | `[DOC-INV §22]` |
| `Status` | `TEXT NOT NULL` | `CHECK IN ('SAVED','POSTED')` | `[DOC-INV §22]` |
| `GoodsSubtotalPiasters` | `INTEGER NOT NULL CHECK(>= 0)` | | `[DOC-INV §22.1]` |
| `DiscountPiasters` | `INTEGER NOT NULL DEFAULT 0 CHECK(>= 0)` | | `[DOC-INV §22.1]` |
| `AppliedCustomerCreditPiasters` | `INTEGER NOT NULL DEFAULT 0 CHECK(>= 0)` | | `[DOC-INV §22.1]` |
| `NetAmountDuePiasters` | `INTEGER NOT NULL CHECK(>= 0)` | | `[DOC-INV §22.1]` |
| `CustomerCashPaidPiasters` | `INTEGER NOT NULL DEFAULT 0 CHECK(>= 0)` | | `[DOC-INV §22.1]` |
| `InvoiceSettlementBalancePiasters` | `INTEGER NOT NULL` | قد يكون سالبًا | `[DOC-INV §22.1]` |
| `PreviousSignedBalancePiasters` | `INTEGER NOT NULL` | لقطة وقت الاعتماد | `[DOC-INV §22.1]` |
| `FinalSignedBalancePiasters` | `INTEGER NOT NULL` | لقطة وقت الاعتماد | `[DOC-INV §22.1]` |
| `LedgerDeltaPiasters` | `INTEGER NOT NULL` | | `[DOC-INV §22.1]` |
| `RequestKey` | `TEXT NOT NULL UNIQUE` | | `[DOC-INV §26.4]` |
| `CreatedAtUtc` | `TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP` | | |
| `PostedAtUtc` | `TEXT NULL` | يُضبط في معاملة الإغلاق | `[DOC-INV §22, §23.3]` |

| `CustomerInvoiceItem` | النوع | القيد |
|---|---|---|
| `CustomerInvoiceItemId` | `INTEGER PRIMARY KEY AUTOINCREMENT` | |
| `CustomerInvoiceId` | `INTEGER NOT NULL` | `REFERENCES CustomerInvoice(CustomerInvoiceId)` |
| `ProductId` | `INTEGER NOT NULL` | `REFERENCES Product(ProductId)` |
| `ProductCodeSnapshot` / `ProductNameSnapshot` / `UnitSnapshot` | `TEXT NOT NULL` | لقطات العرض التاريخي `[DOC-INV §30.6.1]` |
| `Quantity` | `INTEGER NOT NULL CHECK(> 0)` | |
| `UnitSalePricePiasters` | `INTEGER NOT NULL CHECK(>= 0)` | لقطة سعر البيع `[DOC-INV §22]` |
| `LineTotalPiasters` | `INTEGER NOT NULL CHECK(>= 0)` | |

**لا يُخزَّن في الفاتورة أي snapshot لبيانات العميل** (اسم، هاتف، عنوان) `[DOC-INV §30.2, §30.4]`؛ العميل يُقرأ بالمعرّف. هذا مخالف لما يفعله الكود اليوم (§7.2، D-12).

#### 4.2.12 كيانات حساب الشركة `[DOC-CO §1.2, §3, §4, §5, §7, §8]`

الوثيقة تسمي الكيان `CompanyAccount` (مفهوم، لا جدول)، والطلبية `CompanyPurchaseOrder` "أو اسم مكافئ"، والدفعة `CompanyPayment`. أسماء الجداول أدناه `[PROPOSED]` ويجب تثبيتها.

| `CompanyPurchaseOrder` | النوع | القيد | المصدر |
|---|---|---|---|
| `CompanyPurchaseOrderId` | `INTEGER PRIMARY KEY AUTOINCREMENT` | | `[PROPOSED]` |
| `OrderNumber` | `TEXT NOT NULL UNIQUE` | كود الطلبية الثابت | `[DOC-CO §8.1]` |
| `SequenceNumber` | `INTEGER NOT NULL UNIQUE` | من التسلسل العام للمشروع | `[DOC-CO §3.7]` |
| `OperationalDateKey` | `TEXT NOT NULL` | | `[DOC-CO §3.7]` |
| `Status` | `TEXT NOT NULL` | `CHECK IN ('DRAFT','APPROVED')` | `[PROPOSED]`، والوثيقة تفرّق بين معتمدة وغير معتمدة |
| `TotalAmountPiasters` | `INTEGER NOT NULL CHECK(>= 0)` | | `[DOC-CO §3.3]` |
| `ReceiptPaymentPiasters` | `INTEGER NOT NULL DEFAULT 0 CHECK(>= 0)` | | `[DOC-CO §3.4]` |
| `RemainingPiasters` | `INTEGER NOT NULL CHECK(>= 0)` | | `[DOC-CO §3.4]` |
| `RequestKey` | `TEXT NOT NULL UNIQUE` | | `[DOC-CO §1.2]` |
| `CreatedAtUtc` / `ApprovedAtUtc` | `TEXT` | | `[PROPOSED]` |

| `CompanyPurchaseOrderItem` | النوع | القيد |
|---|---|---|
| `ItemId` | `INTEGER PRIMARY KEY AUTOINCREMENT` | |
| `CompanyPurchaseOrderId` | `INTEGER NOT NULL` | `REFERENCES CompanyPurchaseOrder(...)` |
| `ProductId` | `INTEGER NOT NULL` | `REFERENCES Product(ProductId)` |
| `ProductCodeSnapshot` / `ProductNameSnapshot` | `TEXT NOT NULL` | `[DOC-CO §3.3.1]` |
| `Quantity` | `INTEGER NOT NULL CHECK(> 0)` | |
| `PurchaseUnitPricePiasters` | `INTEGER NOT NULL CHECK(>= 0)` | |
| `NewSalePricePiasters` | `INTEGER NOT NULL CHECK(>= 0)` | |
| `LineTotalPiasters` | `INTEGER NOT NULL CHECK(>= 0)` | |
| `InventoryLotId` | `INTEGER NULL` | الدفعة الناتجة عند الاعتماد `[DOC-CO §3.6]` |

| `CompanyPayment` | النوع | القيد |
|---|---|---|
| `CompanyPaymentId` | `INTEGER PRIMARY KEY AUTOINCREMENT` | |
| `SequenceNumber` | `INTEGER NOT NULL UNIQUE` | التسلسل العام |
| `OperationalDateKey` | `TEXT NOT NULL` | |
| `AmountPiasters` | `INTEGER NOT NULL CHECK(> 0)` | |
| `Note` | `TEXT NULL` | `[DOC-CO §5]` |
| `RequestKey` | `TEXT NOT NULL UNIQUE` | |
| `CreatedAtUtc` | `TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP` | |

| `CompanyBonus` | النوع | القيد |
|---|---|---|
| `CompanyBonusId` | `INTEGER PRIMARY KEY AUTOINCREMENT` | |
| `SequenceNumber` | `INTEGER NOT NULL UNIQUE` | التسلسل العام |
| `OperationalDateKey` | `TEXT NOT NULL` | |
| `BonusAmountPiasters` | `INTEGER NOT NULL CHECK(> 0)` | |
| `BonusAppliedToDebtPiasters` | `INTEGER NOT NULL CHECK(>= 0)` | |
| `BonusAddedToProfitPiasters` | `INTEGER NOT NULL CHECK(>= 0)` | |
| `CHECK(BonusAmountPiasters = BonusAppliedToDebtPiasters + BonusAddedToProfitPiasters)` | | `[DOC-CO §6]` |
| `RequestKey` | `TEXT NOT NULL UNIQUE` | |
| `CreatedAtUtc` | `TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP` | |

#### 4.2.13 الخزنة `[DOC-INV §23.3, §30.7, §30.8]` `[DOC-CO §5.1, §9.2]`

الوثيقة تحدد المصادر والقواعد ولا تسمي جدولًا. الأسماء `[PROPOSED]`:

| `CashDrawer` | النوع | القيد |
|---|---|---|
| `DrawerId` | `INTEGER PRIMARY KEY AUTOINCREMENT` | |
| `Name` | `TEXT NOT NULL` | درج واحد اليوم `[DOC-INV §30.7]` |
| `IsActive` | `INTEGER NOT NULL DEFAULT 1` | `CHECK IN (0,1)` |

| `CashMovement` | النوع | القيد |
|---|---|---|
| `CashMovementId` | `INTEGER PRIMARY KEY AUTOINCREMENT` | |
| `DrawerId` | `INTEGER NOT NULL` | `REFERENCES CashDrawer(DrawerId)` |
| `Direction` | `TEXT NOT NULL` | `CHECK IN ('IN','OUT')` |
| `AmountPiasters` | `INTEGER NOT NULL CHECK(> 0)` | |
| `MovementType` | `TEXT NOT NULL` | `CHECK IN ('OPENING_BALANCE','CUSTOMER_COLLECTION','TRIP_CASH_HANDOVER','PRIOR_DEBT_COLLECTION','COMPANY_RECEIPT_PAYMENT','COMPANY_PAYMENT','EXPENSE','EXPENSE_REPAYMENT')` |
| `OperationalDateKey` | `TEXT NOT NULL` | |
| `ReferenceType` / `ReferenceId` | `TEXT NOT NULL` | منع التكرار والتدقيق |
| `CreatedAtUtc` | `TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP` | |
| `UNIQUE(ReferenceType, ReferenceId, MovementType)` | | يمنع تسجيل الأثر مرتين `[DOC-INV §30.8]` |

**نقطتان صريحتان:** الرصيد الافتتاحي للدرج غير مغطى بالتصميم (§7.3، G-18)، والمصاريف وسداد السلف موجودة في الواجهة وغير مغطاة بأي تصميم (§7.3، G-19). لا يُخترع لهما نموذج.

#### 4.2.14 إضافات مقترحة على `InventoryEvent` `[DOC-INV §6.1, §11.2]`

| العمود | النوع | الحالة في التصميم |
|---|---|---|
| `BalanceAfterQuantity` | `INTEGER NOT NULL` | مطلوب في `[DOC-INV §6.1]` ومعناه **إجمالي الصنف عبر المواقع** بعد الحركة، لا رصيد الموقع |
| `LocationBalanceAfterQuantity` | `INTEGER NULL` | `[DOC-INV §6.3]` يقترحه صراحةً كمجال اختياري للتنفيذ المستقبلي، وليس معتمدًا |

قاعدة `[DOC-INV §6.3]` الملزمة: للنقل بين موقعين لا يوجد snapshot واحد صالح للموقعين، والحل المعتمد هو قراءة `InventoryBalance` للمفتاح المتأثر أو إعادة حساب الموقع من حركاته. لا يُخزَّن الحقل بما يخالف صف `InventoryBalance` في نفس المعاملة.

#### 4.2.15 جدول مقارنة: موجود مقابل مطلوب

| الكيان | الحالة | المصدر |
|---|---|---|
| `AppSetting`, `Product`, `Customer`, `InventorySequence`, `InventoryEvent`, `InventoryLocation`, `InventoryBalance`, `InventoryLot`, `InventoryLotConsumption`, `CustomerLedgerEntry`, `RequestDeduplication` | **موجود** | `[CODE]` |
| أعمدة `Product` الخمسة | **غير موجود** | `[DOC-INV §2.1]` |
| `Phone`, `Address` في `Customer` | **غير موجود** | `[DOC-INV §30.2]` |
| `Vehicle`, `Driver` | **غير موجود** | `[DOC-INV §25.1, §25.2]` |
| `Trip`, `TripItem`, `TripRestock`, `TripReturn`, `TripReturnItem`, `TripCashHandover`, `TripLotAllocation` | **غير موجود** | `[DOC-INV §25.3–§25.9]` |
| `InventoryLotBalance` | **غير موجود** | `[DOC-INV §9.2.1]` |
| `CustomerInvoice`, `CustomerInvoiceItem` | **غير موجود** | `[DOC-INV §25.7]` |
| كيانات حساب الشركة والبونص والسداد | **غير موجود** | `[DOC-CO §3, §4, §5]` |
| الخزنة والحركات النقدية | **غير موجود** | `[DOC-INV §23.3, §30.7]` |
| `BalanceAfterQuantity` | **غير موجود** | `[DOC-INV §6.1]` |
| المصاريف، الرهن | **موجود في الواجهة فقط، وغير مغطى بتصميم** | `[CODE]` `js/services/expenseService.js`, `js/services/pledgeService.js` |


---

## 5. API Contract

### 5.1 الاصطلاحات الملزمة على كل endpoint

#### 5.1.1 الأساس والتوجيه

| البند | القاعدة | المصدر |
|---|---|---|
| الأصل | `http://127.0.0.1:5080`، وكل مسار يبدأ بـ `/api/` | `[CODE]` `App.config` |
| صيغة المسار | أسماء جمع إنجليزية بأحرف صغيرة وشُرَط: `/api/products`, `/api/trips/{tripId}/restocks` | `[DOC-INV §10, §26]` |
| المعرّفات في المسار | معرّف رقمي (`long`) للمنتج والعميل والطلعة، وليس الكود | `[DOC-INV §2.1, §30.2]` |
| التاريخ التشغيلي | يُقرأ من حالة الجلسة على الخادم أو يُرسل في الطلب، ويُخزَّن في `OperationalDateKey` بصيغة `YYYY-MM-DD` | `[DOC-CO §3.7]` |
| التوجيه | غير موجود اليوم؛ يجب بناء مُوجِّه صريح داخل `LocalHttpServer.Handle` يحوّل الطلب إلى handler، ويُرجع 404 لأي مسار غير معروف و405 لأي طريقة غير مسموحة | `[CODE]` |

#### 5.1.2 الطرق (Verbs)

| العملية | الطريقة | ملاحظة |
|---|---|---|
| قراءة قائمة | `GET` | مع فلاتر في الـ query string |
| قراءة عنصر | `GET` بمعرّف | |
| إنشاء | `POST` | |
| تعديل بيانات | `PUT` بالمعرّف | |
| تغيير حالة بسيطة (تفعيل/تعطيل) | `PATCH` بمسار فرعي، مثل `/api/products/{productId}/active` | `[DOC-INV §10]` |
| عملية تجارية (تزويد، راجع، إغلاق) | `POST` على مسار فرعي فعلي | `[DOC-INV §26]` |

**ممنوع:** استخدام `GET` لعملية تغييرية، أو `POST` لقراءة، أو `DELETE` لأي سجل مالي أو مخزني. `[DOC-INV §3.3, §30.5]` لا يوجد حذف نهائي لأي سجل.

#### 5.1.3 شكل الطلب والاستجابة

- المدخلات والمخرجات JSON بترميز UTF-8، وأسماء الحقول camelCase لأنها الأسماء التي تستخدمها الواجهة اليوم (`quantityMilli`, `salePriceCents`, `cashReturnedCents`) `[CODE]` `js/services/*.js`.
- أسماء C# وSQL تبقى PascalCase، والتحويل في طبقة الـ DTO لا في قاعدة البيانات.
- كل استجابة ناجحة تُرجع الكيان كاملًا بعد العملية، لا `{ok:true}` فقط، حتى تستطيع الواجهة إعادة العرض دون قراءة ثانية.
- استجابة الخطأ تُبقي الغلاف القائم: `{"error":"<code>","message":"<نص عربي>"}` `[CODE]` `Http/JsonResponse.cs`.
- المبالغ تُرسل وتُستقبل كأعداد صحيحة بالقرش. ممنوع إرسال `"12.50"` أو `12.5` كمبلغ.
- الكميات تُرسل وتُستقبل كأعداد صحيحة. ممنوع إرسال كسر (§8).

#### 5.1.4 قائمة الأخطاء

| الرمز | متى | المصدر |
|---|---|---|
| `not_found` | مسار أو كيان غير موجود | `[CODE]` موجود اليوم للمسار |
| `method_not_allowed` | طريقة غير مدعومة | `[CODE]` موجود اليوم |
| `internal_error` | استثناء غير متوقع، والتفصيل في `RuntimeLog` فقط | `[CODE]` موجود اليوم |
| `validation_error` | مدخل ناقص أو غير صالح | `[DOC-INV §26.4]` ("Validate ... quantities") |
| `inactive_product` | استخدام صنف معطل في عملية جديدة | `[DOC-INV §10, §3.3]` |
| `inactive_entity` | عربية أو سائق أو موقع غير نشط | `[DOC-INV §26.4]` |
| `insufficient_warehouse_stock` | تحميل أو تزويدة تتجاوز رصيد المخزن | `[DOC-INV §26.4]` |
| `state_conflict` | انتقال حالة غير مسموح (إغلاق بدون راجع، راجع ثانٍ، تزويدة بعد الراجع) | `[DOC-INV §18, §20, §21]` |
| `duplicate_request` | مفتاح idempotency مستخدم بمحتوى مختلف | `[DOC-INV §26.4]`، `[CODE]` `RequestDeduplicationService` |
| `quantity_mismatch` | مطابقة الكميات فشلت عند الإغلاق | `[DOC-INV §23.1]` |
| `cash_mismatch` | مطابقة النقدية فشلت عند الإغلاق | `[DOC-INV §23.2]` |
| `negative_balance` | رصيد موقع أو مديونية شركة سيصبح سالبًا | `[DOC-INV §6.6]`، `[DOC-CO §4.2]` |

ملاحظة: أسماء الرموز أعلاه اصطلاح `[PROPOSED]` مبني على الغلاف القائم؛ الوثائق تصف الحالات بالعربية والإنجليزية الوصفية ولا تثبت سلاسل الرموز. يجب تثبيتها مرة واحدة في مستند v3 وتوثيقها في الواجهة.

#### 5.1.5 التحقق (Validation) قبل أي كتابة

بالترتيب الإلزامي:

1. وجود الكيان (`Product`, `Customer`, `Vehicle`, `Driver`, `Trip`) وحالته النشطة حيث ينطبق.
2. صحة الأرقام: مبلغ موجب أو صفر حسب الحقل، كمية عدد صحيح موجب، عدم تجاوز نطاق `Int64`.
3. التاريخ التشغيلي صالح وموجود.
4. المرجع (`ReferenceType` + `ReferenceId`) موجود وغير مكرر.
5. الحالة الحالية تسمح بالعملية (مثال: التزويدة في `ON_ROAD` فقط).
6. الكفاية (رصيد المخزن، الرصيد الدائن، المديونية).
7. القيود الحسابية (§6) قبل الحفظ.

كل تحقق يفشل يُرجع رمزًا من §5.1.4 ورسالة عربية تصف السبب بدقة، دون كشف SQL أو مسار ملف.

#### 5.1.6 الـ Idempotency

`[CODE]` `Services/RequestDeduplicationService.cs` هو المرجع التنفيذي، و`[DOC-INV §26.4]` و`[DOC-CO §1.2]` يفرضان وجوده:

| القاعدة | التنفيذ المؤكد |
|---|---|
| المفتاح | `RequestKey` فريد بلا حساسية لحالة الأحرف (`PRIMARY KEY COLLATE NOCASE`) |
| البصمة | `PayloadHash` = SHA-256 على JSON مُقنَّن (مفاتيح مرتّبة، مصفوفات بترتيبها) |
| الحالات | `PROCESSING` ثم `COMPLETED`، ومدة الصلاحية 30 يومًا |
| نفس المفتاح بمحتوى مختلف | يُرفض: `The request key is already used with different content.` |
| نفس المفتاح بنفس المحتوى وحالة `COMPLETED` | يُرجع `false` أي "نُفِّذ سابقًا"، وتُعاد النتيجة المحفوظة في `ResultReferenceType`/`ResultReferenceId` |
| نفس المفتاح وحالة `PROCESSING` | يُرفض: العملية قيد التنفيذ أو لم تكتمل |
| الفشل | `Release` يحذف الحجز، فلا يُستهلك المفتاح عند الفشل |

**ممنوع** اعتبار `RequestKey` بديلًا عن التحقق من الحالة: هو يمنع التكرار، ولا يجيز الانتقال.

#### 5.1.7 المعاملات والتزامن

- كل عملية تغييرية: `BEGIN IMMEDIATE` أو معاملة صريحة واحدة، ثم `COMMIT` واحد. لا `COMMIT` جزئي.
- الخطوات القابلة للتراجع داخل المعاملة تُغلق بـ `SAVEPOINT` كما في `InventoryFoundationService.Transfer`.
- التزامن: `busy_timeout = 5000` مضبوط، والتحديث المشروط هو وسيلة منع التجاوز: `UPDATE InventoryBalance SET Quantity = Quantity - @q WHERE ProductId=@p AND LocationId=@l AND Quantity >= @q` ثم رفض العملية إذا كان عدد الصفوف المتأثرة صفرًا `[CODE]`.
- التسلسل (رقم الطلبية أو الطلعة اليومي) يُخصص داخل نفس المعاملة عبر `SequenceAllocator.Allocate` `[CODE]`، وفشل المعاملة لا يستهلك الرقم `[DOC-CO §3.7]`.
- لا قفل على مستوى التطبيق، ولا `lock` في C# على حالة مشتركة بين الطلبات، لأن كل طلب يفتح اتصاله.
- ملاحظة تزامن مهمة: حلقة الخادم الحالية تعالج طلبًا واحدًا في كل مرة، فالتزامن الحقيقي يظهر فقط إذا تعددت الاتصالات لاحقًا. القواعد أعلاه تبقى صحيحة في الحالتين.

#### 5.1.8 CORS والمصادقة

| البند | الواقع | القرار المطلوب |
|---|---|---|
| CORS | لا رؤوس CORS في الخادم اليوم | الواجهة تُفتح غالبًا من `file://` أو من GitHub Pages، فأي اتصال حقيقي يحتاج `Access-Control-Allow-Origin` أو تقديم الواجهة من نفس الأصل. `[GAP]` |
| المصادقة | لا شيء | `[DOC-INV §26.4]` ينص أن loopback ليس تصريح صلاحية، ويشترط توثيق صلاحيات بعد موافقة. `[GAP]` |

**قاعدة:** لا يُضاف رأس CORS مفتوح (`*`) ولا مصادقة مُخترعة قبل قرار المستخدم. حتى القرار، كل شيء يبقى على loopback بلا رؤوس إضافية.

### 5.2 كتالوج الـ Endpoints

#### 5.2.1 الموجود فعلًا

| المسار | الطريقة | الحالة | السلوك |
|---|---|---|---|
| `/api/health` | `GET` | **منفَّذ** | `{status, database, version, framework}`، 200 عند نجاح اتصال SQLite و503 عند فشله |

كل ما عدا ذلك: 404، وأي طريقة غير `GET`: 405 `[CODE]`.

#### 5.2.2 الأصناف والمخزون `[DOC-INV §10]`

| المسار | الطريقة | الحالة | ملاحظات التنفيذ |
|---|---|---|---|
| `/api/products` | `GET` | مخطط | قائمة مع فلتر النشط والبحث بالكود |
| `/api/products/{productId}` | `GET` | مخطط | يشمل `OriginalUnit` و`DisplayUnit` |
| `/api/products` | `POST` | مخطط | معاملة واحدة: صنف + `OPENING` + رصيد + دفعة، أو لا شيء |
| `/api/products/{productId}` | `PUT` | مخطط | لا يقبل رصيدًا ولا كمية، ولا يغيّر `OriginalUnit` |
| `/api/products/{productId}/active` | `PATCH` | مخطط | تعطيل/تفعيل فقط |
| `/api/products/{productId}/replenishments` | `POST` | مخطط | `{quantity}` فقط، بلا سعر؛ كل تزويدة دفعة مستقلة |
| `/api/products/{productId}/inventory-movements` | `GET` | مخطط | سجل الحركات مع `BalanceAfterQuantity` |
| `/api/products/{productId}/inventory-balance` | `GET` | مخطط | رصيد المخزن + رصيد كل عربية + الإجمالي |
| `/api/products/{productId}/lots` | `GET` | مخطط | الدفعات وتكلفتها وتوزيعها على المواقع |

#### 5.2.3 الأسطول والطلعات `[DOC-INV §26]`

| المسار | الطريقة | الحالة |
|---|---|---|
| `/api/trips/fleet` | `GET` | مخطط: العربيات والسائقون النشطون |
| `/api/vehicles` | `POST` | مخطط |
| `/api/vehicles/{vehicleId}` | `PUT` | مخطط |
| `/api/drivers` | `POST` | مخطط |
| `/api/drivers/{driverId}` | `PUT` | مخطط |
| `/api/trips` | `POST` | مخطط: تحميل أولي + خصم مخزن + رصيد عربية + حركة + رقم يومي |
| `/api/trips` | `GET` | مخطط |
| `/api/trips/{tripId}` | `GET` | مخطط: تفاصيل من اللقطات لا من بيانات المنتج الحالية |
| `/api/trips/{tripId}/reconciliation` | `GET` | مخطط: مطابقة الكميات والنقدية قبل الإغلاق |
| `/api/trips/{tripId}/restocks` | `POST` | مخطط: في `ON_ROAD` فقط |
| `/api/trips/{tripId}/return` | `POST` | مخطط: مرة واحدة، نهائي، بلا حركة مخزنية |
| `/api/trips/{tripId}/customer-invoices` | `POST` | مخطط: `SAVED` فقط |
| `/api/trips/{tripId}/close` | `POST` | مخطط: ذري، بلا مبلغ من العميل |

#### 5.2.4 حساب الشركة `[DOC-CO]`: لا مسارات في الوثيقة `[GAP]`

الوثيقة تحدد العمليات ولا تحدد مسارات. الاقتراح `[PROPOSED]` ويحتاج تثبيتًا:

| المسار | الطريقة | العملية المقابلة في الوثيقة |
|---|---|---|
| `/api/company/summary` | `GET` | البطاقات الثلاث + المديونية `[DOC-CO §2]` |
| `/api/company/purchase-orders` | `GET` | سجل الطلبيات `[DOC-CO §8]` |
| `/api/company/purchase-orders` | `POST` | اعتماد طلبية `[DOC-CO §3.5]` |
| `/api/company/purchase-orders/{id}` | `GET` | تفاصيل طلبية بلقطاتها |
| `/api/company/bonuses` | `POST` | تسجيل بونص `[DOC-CO §4]` |
| `/api/company/bonuses` | `GET` | كشف البونص `[DOC-CO §6]` |
| `/api/company/payments` | `POST` | سداد للشركة `[DOC-CO §5]` |
| `/api/company/payments` | `GET` | كشف المدفوعات `[DOC-CO §7]` |

#### 5.2.5 العملاء `[DOC-INV §30]`: لا مسارات في الوثيقة `[GAP]`

| المسار | الطريقة | العملية |
|---|---|---|
| `/api/customers` | `GET` | القائمة والأرصدة `[DOC-INV §30.3]` |
| `/api/customers` | `POST` | إنشاء عميل بكود ثابت `[DOC-INV §30.2]` |
| `/api/customers/{customerId}` | `PUT` | تعديل الاسم والهاتف والعنوان فقط `[DOC-INV §30.4]` |
| `/api/customers/{customerId}/active` | `PATCH` | تعطيل/إعادة تنشيط `[DOC-INV §30.5]` |
| `/api/customers/{customerId}/statement` | `GET` | كشف الحساب `[DOC-INV §30.6]` |
| `/api/customers/{customerId}/invoices` | `GET` | سجل الفواتير `[DOC-INV §30.6.1]` |
| `/api/customers/{customerId}/payments` | `GET` | سجل التحصيلات `[DOC-INV §30.6.2]` |
| `/api/customers/{customerId}/payments` | `POST` | تحصيل دين سابق `[DOC-INV §30.7]` |

#### 5.2.6 ما لا يجوز اختراعه

- **لا يوجد endpoint لفاتورة خارج طلعة.** الوثيقة تصمم فواتير الطلعة فقط `[DOC-INV §22]`، وكل بند في قسم العملاء يفترض فاتورة مرتبطة بطلعة `[DOC-INV §30.6.1]`. الواجهة الحالية تحتوي دالة فاتورة مستقلة بلا شاشة، وهذا لا يجيز تصميمها `[GAP]`.
- **لا يوجد endpoint لتعديل أو إلغاء فاتورة.** `[DOC-INV §22]` ينص أن الفاتورة المحفوظة نهائية ولا توجد آلية إلغاء معتمدة `[GAP]`.
- **لا يوجد endpoint لتعديل رصيد أو دفعة أو حركة.** كل تصحيح يحتاج آلية معتمدة `[DOC-INV §30.6.1]` `[GAP]`.


---

## 6. Business Rules per Module

> كل معادلة في هذا الفصل مأخوذة نصًا من بند في وثيقة. لا يجوز تعديل معادلة معتمدة، ولا إضافة حد أو تقريب أو استثناء من تلقاء الـ AI. عند الشك، هذا الفصل يحكم.

### 6.1 الأصناف والمخزون `[DOC-INV §2–§9]`

#### 6.1.1 الهوية والوحدة

- `ProductId` هو الهوية الدائمة. `Code` قابل للتعديل بشرط التفرد بلا حساسية لحالة الأحرف، ولا يُستخدم مرجعًا تاريخيًا `[DOC-INV §2.1, §3.2]`.
- `OriginalUnit` تُدخل عند الإنشاء ولا تُعدَّل أبدًا. `DisplayUnit` تُعدَّل كتسمية ظاهرة فقط. تغيير التسمية لا يحرّك كمية ولا يعاير رصيدًا ولا يغيّر دفعة `[DOC-INV §2.2]`.
- كل الكميات أعداد صحيحة بوحدة الصنف نفسها (كرتونة/صندوق) `[DOC-INV §1.3]`.

#### 6.1.2 الأسعار الحالية والتاريخية

| القاعدة | المعادلة أو الأثر | المصدر |
|---|---|---|
| سعر الشراء الحالي يغذي الدفعات الجديدة فقط | لا يعيد تسعير دفعة أو مخزون قائم | `[DOC-INV §5.3, §7]` |
| سعر البيع الحالي يُطبق على كل المخزون المتاح والعمليات الجديدة | لا ينشئ دفعة ولا يغيّر تكلفة | `[DOC-INV §3.2, §7.2]` |
| العمليات المقفلة تحتفظ بلقطة سعرها | `UnitSalePricePiasters`, `UnitPurchasePricePiasters`, `UnitCostPiasters` | `[DOC-INV §7]` |
| تكلفة الدفعة ثابتة بعد الالتزام | لا تعديل على `InventoryLot.UnitCostPiasters` | `[DOC-INV §5.3]` |

مثال معتمد `[DOC-INV §7.2]`: مخزون قديم بتكلفة 100 قرش وسعر بيع حالي 120، ومخزون جديد بتكلفة 110 ونفس سعر البيع 120؛ الربح 20 للكرتونة القديمة و10 للجديدة. الربح يُحسب دائمًا سعر البيع الحالي ناقص تكلفة الدفعة الفعلية.

#### 6.1.3 الرصيد الافتتاحي

- يُقبل عند إنشاء الصنف فقط `[DOC-INV §4]`.
- صفر: لا حركة ولا دفعة ولا رصيد.
- موجب: حركة `OPENING` واحدة + صف `InventoryBalance` للمخزن الرئيسي + دفعة `InventoryLot` كمية أصلية ومتبقية = الرصيد، وتكلفتها = سعر الشراء الحالي وقت الإنشاء.
- لا يُضاف رصيد بلا حركة، ولا يُعدَّل من شاشة التعديل.

#### 6.1.4 التزويد

- الطلب: `ProductId` و`Quantity` فقط. لا سعر من العميل `[DOC-INV §5.1]`.
- الخطوات داخل معاملة: تحقق الصنف نشط والكمية صحيحة موجبة، اقرأ `PurchasePricePiasters` الحالي، أنشئ دفعة جديدة، أنشئ حركة `RECEIPT`، أضف للرصيد `[DOC-INV §5.2]`.
- كل تزويدة دفعة مستقلة حتى لنفس الصنف في نفس اليوم `[DOC-INV §5.2]`.
- المرجع الداخلي يولّده الـ Backend، ويُخزَّن دائمًا `ReferenceType` + `ReferenceId` `[DOC-INV §5.1]`.
- تزويد المخزن الرئيسي ليس شراءً من الشركة ولا مديونية `[DOC-INV §5.3]`.

#### 6.1.5 معادلات الأرصدة

```text
TotalProductBalance = WarehouseBalance + SUM(VehicleBalance(locationId))
VehicleBalance(ProductId, VehicleLocationId) =
    SUM(TripRemainingAllocation.Quantity) + UnallocatedVehicleStockQuantity
```

- `InventoryBalance(ProductId, LocationId, Quantity)` هو رصيد الموقع الفعلي `[DOC-INV §6.4]`.
- `BalanceAfterQuantity` في الحركة يعني **إجمالي الصنف** بعد الحركة، لا رصيد الموقع `[DOC-INV §6.1, §6.3]`.
- النقل بين موقعين لا يغيّر الإجمالي؛ الخروج والدخول يغيّرانه `[DOC-INV §6.3]`.
- مثال معتمد `[DOC-INV §6.5]`: مخزن 100 وسيارتان 20 و30 (إجمالي 150)؛ تزويد 50 للمخزن يجعل `BalanceAfterQuantity = 200` ورصيد الموقع 150.

#### 6.1.6 FIFO

```text
ترتيب الاستهلاك: ReceivedAtOperationalDate ASC, ثم SequenceNumber ASC, ثم InventoryLotId ASC
```

- يُستهلك عند البيع النهائي المعتمد فقط. لا استهلاك عند النقل ولا عند تسجيل الراجع `[DOC-INV §24]`.
- `InventoryLotConsumption` يسجل الكمية والتكلفة المستهلكة لكل دفعة `[DOC-INV §9.2]`.
- مثال معتمد `[DOC-INV §9.3]`: دفعة 100 بتكلفة 100 وتزويدة 50 بتكلفة 110؛ خروج 120 يستهلك `100 × 100 + 20 × 110 = 12,200` قرشًا.

#### 6.1.7 التعطيل

- `IsActive = 0` فقط. لا حذف، ويبقى مقروءًا في السجل والتقارير والطلعات والفواتير التاريخية `[DOC-INV §3.3]`.
- يمنع في العمليات الجديدة على مستوى الخدمة لا الواجهة فقط `[DOC-INV §3.3, §12 بند 13]`.
- تحذير تنفيذي: الخدمة الحالية `InventoryFoundationService.ValidateProductLocation` تشترط `IsActive = 1` للصنف **وللموقع**، فتعطيل صنف أو موقع يمنع أي حركة عليه بما فيها إغلاق طلعة قديمة تحتاجه. هذا تعارض مسجل في §7.2، D-11.

### 6.2 المشتريات وحساب الشركة `[DOC-CO §2–§9]`

#### 6.2.1 البطاقات

```text
TotalCompanyGoodsValuePiasters = SUM(ApprovedPurchaseOrder.TotalAmountPiasters)
TotalPaidToCompanyPiasters = SUM(ApprovedReceiptPaymentsPiasters)
                           + SUM(ApprovedAdditionalCompanyPaymentsPiasters)
CompanyDebtPiasters = SUM(ApprovedPurchaseOrder.TotalAmountPiasters)
                    - SUM(ApprovedReceiptPaymentsPiasters)
                    - SUM(ApprovedAdditionalCompanyPaymentsPiasters)
                    - SUM(BonusAppliedToCompanyDebtPiasters)
```

- قيمة البضاعة لا تنقص بالبيع ولا تُخصم منها مدفوعات ولا بونص، والطلبية لا تُحسب مرتين `[DOC-CO §2.1]`.
- البونص لا يدخل «إجمالي المدفوع» ولا الخزنة `[DOC-CO §2.2, §4.2]`.
- رصيد الشركة يبدأ صفرًا، ولا رصيد افتتاحي ولا مدفوع مقدمًا `[DOC-CO §2.3]`.
- المديونية لا تصبح سالبة أبدًا `[DOC-CO §4.2]`.

#### 6.2.2 الطلبية

```text
LineTotalPiasters = Quantity * PurchaseUnitPricePiasters
PurchaseOrderTotalPiasters = SUM(LineTotalPiasters)
PurchaseOrderRemainingPiasters = PurchaseOrderTotalPiasters - ReceiptPaymentPiasters
```

- `ReceiptPaymentPiasters` موجب أو صفر، ولا يتجاوز إجمالي الطلبية، ولا يُنشئ رصيدًا مقدمًا `[DOC-CO §3.4]`.
- `NewSalePricePiasters` يُحدِّث `Product.SalePricePiasters` عند الاعتماد داخل نفس المعاملة، وفشل المعاملة لا يغيّر السعر `[DOC-CO §3.2]`.
- لقطة السطر تشمل: `ProductId`، اسم الصنف، **كوده**، الكمية، سعر الشراء، سعر البيع المدخل، وإجمالي السطر `[DOC-CO §3.3.1]`.
- كل سطر يُنشئ دفعة شراء بتكلفة `PurchaseUnitPricePiasters`، ولا تُعدَّل بعد الاعتماد `[DOC-CO §3.6]`.
- لا حذف ولا إلغاء لطلبية معتمدة `[DOC-CO §2.1, §12]`.

#### 6.2.3 البونص

```text
شرط: CurrentCompanyDebtPiasters >= 0 و BonusAmountPiasters > 0
BonusAppliedToDebtPiasters = MIN(BonusAmountPiasters, CurrentCompanyDebtPiasters)
BonusAddedToProfitPiasters = MAX(BonusAmountPiasters - BonusAppliedToDebtPiasters, 0)
BonusAmountPiasters = BonusAppliedToDebtPiasters + BonusAddedToProfitPiasters
```

- حالات معتمدة `[DOC-CO §4.2]`: أقل من المديونية → كله تسوية؛ يساويها → كله تسوية؛ أكبر → المديونية كاملة تسوية والباقي ربح؛ مديونية صفر → كله ربح.
- البونص ليس نقدًا، لا يدخل الخزنة، ولا «إجمالي المدفوع»، ولا مصروفًا `[DOC-CO §4.2, §9.2]`.
- البونص المستخدم في التسوية لا يُضاف إلى الربح، ولا يُحسب مرتين `[DOC-CO §4.3]`.

#### 6.2.4 السداد الإضافي

- مبلغ موجب، مستقل عن أي طلبية، ويُرفض إن تجاوز المديونية المستحقة وقت الاعتماد `[DOC-CO §5]`.
- حركة خروج نقدي واحدة من الخزنة داخل نفس المعاملة `[DOC-CO §5.1]`.
- ليس مصروفًا تشغيليًا موازيًا لتخفيض المديونية `[DOC-CO §9.2]`.

#### 6.2.5 التسلسل العام

- تسلسل رقمي واحد على مستوى المشروع، مستمر عبر التواريخ التشغيلية، ولا يبدأ من 1 عند تغيير التاريخ، ولا يُعاد ضبطه عند فتح أو إغلاق الموقع `[DOC-CO §3.7]`.
- مفتاح فريد على `SequenceNumber` وحده، **لا** مفتاح مركب `(OperatingDate, SequenceNumber)` `[DOC-CO §3.7]`.
- فشل المعاملة لا يستهلك الرقم، وإعادة الإرسال لا تخصص رقمًا جديدًا `[DOC-CO §3.7]`.

### 6.3 الفواتير `[DOC-INV §22, §23, §30.6]`

#### 6.3.1 المعادلات المعتمدة

```text
GoodsSubtotal            = SUM(line quantity * UnitSalePriceSnapshot)
AmountAfterDiscount      = GoodsSubtotal - Discount
AppliedCustomerCredit    <= MIN(PreviousCreditBalance, AmountAfterDiscount)
NetAmountDue             = AmountAfterDiscount - AppliedCustomerCredit        (>= 0)
InvoiceSettlementBalance = NetAmountDue - CustomerCashPaid
FinalSignedBalance       = PreviousSignedBalance + AmountAfterDiscount - CustomerCashPaid
LedgerDelta              = FinalSignedBalance - PreviousSignedBalance
```

- `AppliedCustomerCredit` لا يُطرح مرة ثانية من `FinalSignedBalance`، لأنه يمثل استهلاك رصيد قديم موجود أصلًا في `PreviousSignedBalance` `[DOC-INV §22.1]`.
- الحركة في دفتر العميل هي `LedgerDelta` وحدها `[DOC-INV §22.1]`.
- موجب = دين، سالب = رصيد دائن، صفر = خالص `[DOC-INV §30.3]`.
- إذا كان `InvoiceSettlementBalance` موجبًا: `NewCustomerDebt = InvoiceSettlementBalance` و`NewCustomerCredit = 0`؛ سالبًا: العكس بالقيمة المطلقة؛ صفرًا: كلاهما صفر `[DOC-INV §22.1]`.

#### 6.3.2 الأمثلة المعتمدة (بالقرش)

| # | GoodsSubtotal | Discount | PreviousSignedBalance | AppliedCredit | CashPaid | AmountAfterDiscount | NetAmountDue | SettlementBalance | FinalSignedBalance | LedgerDelta |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 15000 | 0 | -10000 | 10000 | 5000 | 15000 | 5000 | 0 | 0 | +10000 |
| 2 | 20000 | 2000 | 0 | 0 | 15000 | 18000 | 18000 | 3000 | 3000 | +3000 |
| 3 | 10000 | 0 | 0 | 0 | 13000 | 10000 | 10000 | -3000 | -3000 | -3000 |
| 4 | 10000 | 1000 | -2000 | 2000 | 10000 | 9000 | 7000 | -3000 | -3000 | -1000 |

هذه الأربعة اختبارات قبول إلزامية لأي تنفيذ `[DOC-INV §22.1]`.

#### 6.3.3 حالات الفاتورة

| الحالة | المعنى | الأثر المالي والمخزني | المصدر |
|---|---|---|---|
| `SAVED` | محفوظة داخل طلعة مفتوحة | لا دفتر عميل، لا FIFO، لا درج | `[DOC-INV §22, §23.3]` |
| `POSTED` | معتمدة داخل معاملة إغلاق الطلعة الناجحة | ترحيل الدفتر + استهلاك FIFO + الدرج | `[DOC-INV §23.3]` |

- الفاتورة المحفوظة نهائية: لا تعديل ولا حذف ولا إعادة فتح `[DOC-INV §22]`.
- لا آلية إلغاء أو تصحيح معتمدة، وأي آلية مستقبلية تحتاج قرارًا مستقلًا `[DOC-INV §22, §23.3]`.

#### 6.3.4 النقد الزائد

- نقد يزيد عن المتبقي المستحق يسوي الفاتورة كاملة ويصبح رصيدًا دائنًا جديدًا `[DOC-INV §30.6.1]`.
- لا يزيد قيمة الفاتورة ولا المبيعات، ويدخل الخزنة كاملًا مرة واحدة `[DOC-INV §30.6.1]`.
- مثال معتمد: متبقٍ 50,000، مدفوع 70,000 → الفاتورة مسددة والرصيد الدائن 20,000.

#### 6.3.5 فاتورة خارج طلعة

**الوثيقة لا تحددها.** `[DOC-INV §22]` عنوانه "فواتير العملاء داخل الطلعة"، و`[DOC-INV §30.6.1]` يعرض "جميع فواتير العميل المرتبطة بالطلعات". لا معادلة ولا دورة ولا حالة معتمدة لفاتورة مستقلة `[GAP]`. لا تُنفَّذ قبل قرار.

### 6.4 العملاء `[DOC-INV §30]`

| القاعدة | التفصيل | المصدر |
|---|---|---|
| الهوية | `CustomerId` ثابت، وكود عشوائي فريد غير قابل للتعديل ولا يُستخدم كهوية | `[DOC-INV §30.2]` |
| الاسم | مطلوب، ويجوز تكراره بين عملاء | `[DOC-INV §30.2]` |
| الهاتف | اختياري، ولا يتكرر بين أي عميلين نشطين أو معطلين | `[DOC-INV §30.2, §30.4]` |
| العنوان | اختياري | `[DOC-INV §30.2]` |
| بيانات العميل | **لا snapshot** لها داخل الفواتير أو التحصيلات أو الحركات | `[DOC-INV §30.2]` |
| الرصيد | من آخر رصيد مرحّل في الدفتر، ولا يُعدَّل يدويًا، ولا ينتج من فاتورة `SAVED` | `[DOC-INV §30.3]` |
| التعطيل | إداري فقط: لا تسوية، لا حذف، يبقى الكشف والتحصيل متاحين | `[DOC-INV §30.5]` |
| تحصيل دين سابق | يدخل الدرج مباشرة عند نجاح التسجيل، داخل معاملة واحدة مع الدفتر والخزنة | `[DOC-INV §30.7]` |
| تحصيل فاتورة | لا يدخل الدرج عند الحفظ؛ يدخل مع تسليم نقد الطلعة عند الإغلاق | `[DOC-INV §30.6.2, §23]` |
| مرتجع مبيعات | لا توجد عملية إرجاع بضاعة من العميل بعد البيع | `[DOC-INV §30.8]` |

مثال تحصيل دين معتمد `[DOC-INV §30.7]`: رصيد 100,000 مدين؛ تحصيل 60,000 → 40,000 مدين؛ 40,000 → صفر؛ 20,000 إضافية → 20,000 دائن.

### 6.5 العربيات والسائقون `[DOC-INV §16.1, §19, §25]`

- الاختيار مستقل تمامًا: لا علاقة ثابتة بين عربية وسائق، ولا فلترة للسائقين حسب العربية `[DOC-INV §16.1]`.
- الطلعة تحفظ `VehicleId` و`DriverId` مع `VehicleNameSnapshot` و`DriverNameSnapshot` `[DOC-INV §19]`.
- تعديل الاسم يؤثر على القوائم والطلعات الجديدة فقط `[DOC-INV §19]`.
- لا حذف فيزيائي؛ التعطيل فقط، وسياسة التعطيل غير محسومة (§7.3، G-06) `[DOC-INV §16.1]`.

### 6.6 الطلعات `[DOC-INV §18–§24]`

#### 6.6.1 الحالات

| حالة الـ Backend | المعنى | ما تعرضه الواجهة | المصدر |
|---|---|---|---|
| `ON_ROAD` | حُمّلت ولم يُسجل الراجع | `open` | `[DOC-INV §18]` |
| `RETURN_RECORDED_INTERNAL` | سُجل الراجع ولم تكتمل المطابقة | `open` | `[DOC-INV §18, §27.4]` |
| `CLOSED` | نجحت كل المطابقات والترحيلات | `returned` | `[DOC-INV §18]` |

- الاتجاه واحد: `ON_ROAD → RETURN_RECORDED_INTERNAL → CLOSED`. لا رجوع للخلف، ولا إغلاق مباشر بدون راجع ومطابقة `[DOC-INV §18]`.
- تسجيل الراجع مرة واحدة فقط، ونهائي، ولا تعديل ولا إعادة تسجيل `[DOC-INV §21]`.
- التزويدة مسموحة في `ON_ROAD` فقط `[DOC-INV §20]`.

#### 6.6.2 التحميل

```text
Outgoing(Product) = InitialIssuedQuantity + SUM(TripRestock.Quantity)
Sold(Product)     = Outgoing(Product) - Returned(Product)
SalesValue(Product) = Sold(Product) * AppliedSalePriceSnapshot
```

- التحميل يخصم من المخزن الرئيسي ويضيف لموقع العربية، والإجمالي لا يتغير `[DOC-INV §19, §24]`.
- المتاح للتحميل هو `InventoryBalance(ProductId, WarehouseLocationId)` فقط، لا الإجمالي ولا أرصدة عربيات أخرى `[DOC-INV §16.2]`.
- الصنف غير المسجل لا يُحمَّل، والصنف المعطل ممنوع، والكمية صحيحة موجبة، والصفر لا يُنشئ `TripItem` `[DOC-INV §19]`.
- رقم الطلعة يتسلسل يوميًا حسب `OperationalDateKey`، ويُخصص داخل المعاملة `[DOC-INV §19]`.
- سعر البيع يُلتقط وقت التحميل `[DOC-INV §19]`.

#### 6.6.3 التزويد داخل الطلعة

- نقل من المخزن إلى العربية، ليس بيعًا ولا شراءً `[DOC-INV §20]`.
- يقبل صنفًا غير موجود في التحميل الأساسي، ويُنشئ `TripItem` بكمية صفر ويلتقط بياناته وسعره عند أول تزويدة فقط `[DOC-INV §20]`.
- كل تزويدة صف `TripRestock` مستقل بمعرّف طلب `[DOC-INV §20]`.
- لا ينشئ دفعة FIFO ولا يغيّر تكلفة دفعة `[DOC-INV §20]`.

#### 6.6.4 الراجع

- الكمية صحيحة موجبة أو صفر، ولا تتجاوز الخارج `[DOC-INV §21]`.
- كل مكوّن رجوع يُربط بـ `InventoryLotId` الأصلي، وتكلفته من `InventoryLot.UnitCostPiasters` `[DOC-INV §21, §28 قرار معتمد]`.
- توزيع الراجع على الدفعات FIFO من الأقدم للأحدث: مثال 6 ثم 4 من دفعتين حصتهما 6 و20 `[DOC-INV §21, §28]`.
- لا حركة مخزنية عند التسجيل؛ الكمية تبقى في تخصيص العربية حتى الإغلاق `[DOC-INV §21, §24]`.
- `TripReturn.CashReturnedPiasters` هو مصدر نقد الطلعة، وليس تحصيلًا جديدًا ولا إيرادًا `[DOC-INV §21]`.

#### 6.6.5 المطابقة والإغلاق

```text
لكل Product: Sold = SUM(CustomerInvoiceItem.Quantity) لكل فواتير الطلعة
SUM(CustomerCashPaid) = TripReturn.CashReturnedPiasters
```

- المطابقة بعد تجميع كل صنف؛ لا يجوز تغطية نقص صنف بزيادة آخر `[DOC-INV §23.1]`.
- إغلاق بلا مبيعات مسموح فقط إذا `Sold = 0` لكل الأصناف، وكل الخارج راجع، والنقد صفر، والراجع معتمد `[DOC-INV §23.1]`.
- مطابقة النقدية تستثني الرصيد الدائن والخصم `[DOC-INV §23.2]`.
- الإغلاق الذري يشمل: تحويل كل فواتير الطلعة إلى `POSTED`، ترحيل دفتر العملاء، استهلاك FIFO للكمية المباعة، إنشاء `TripCashHandover` مرة واحدة، والحالة `CLOSED` `[DOC-INV §23.3]`.
- أي فشل: لا اعتماد جزئي، ولا تغيير في الراجع أو الفواتير، ويُعاد شرح نوع الفشل `[DOC-INV §23.3]`.
- تسليم الدرج يزيد رصيد الدرج بمقدار `TripReturn.CashReturnedPiasters` مرة واحدة `[DOC-INV §23.3]`.

#### 6.6.6 جدول المخزون المعتمد

| المرحلة | المخزن | العربية | الإجمالي |
|---|---:|---:|---:|
| قبل التحميل | 60 | 0 | 60 |
| بعد تحميل 40 | 20 | 40 | 60 |
| بعد بيع 30 وراجع 10 وقبل الإغلاق | 20 | 40 | 60 |
| بعد الإغلاق الناجح | 30 | 0 | 30 |

`[DOC-INV §24]`. قبل الإغلاق تُفصل كمية العربية داخليًا إلى: مباع معلّق، وراجع مؤكد، ومتبقٍ فعلي. لا استهلاك ولا نقل قبل الإغلاق.

### 6.7 الخزنة والسيولة `[DOC-INV §23.3, §30.7, §30.8]` `[DOC-CO §5.1, §9.2]`

المصادر الثلاثة المعتمدة، ويجب ألا تختلط:

| المصدر | متى يدخل/يخرج | ملاحظة |
|---|---|---|
| تحصيل دين سابق | يدخل الدرج مباشرة عند نجاح التسجيل | معاملة واحدة مع الدفتر `[DOC-INV §30.7]` |
| نقد الطلعة (تسليم السائق) | يدخل الدرج مرة واحدة عند الإغلاق الناجح | نقل من عهدة السائق لا تحصيل جديد `[DOC-INV §23.3]` |
| مدفوعات الشركة | تخرج من الدرج عند الاعتماد | ليست مصروفًا تشغيليًا موازيًا `[DOC-CO §5.1, §9.2]` |

- البونص لا يدخل الخزنة إطلاقًا `[DOC-CO §4.2]`.
- رصيد الدرج مشتق من حركات معتمدة فقط، لا رقم يُكتب يدويًا `[DOC-INV §30.8]`.
- **الوثيقة لا تكتب معادلة درج واحدة ولا تحدد رصيدًا افتتاحيًا للدرج** `[GAP]` (§7.3، G-18). الواجهة تحسب: رصيد افتتاحي يدوي + تحصيلات نقدية غير مرتبطة بطلعة + نقد راجع الطلعات + سداد سلف − مصاريف − مدفوع للشركة عند الاستلام − سداد الشركة. هذه صيغة كود لا صيغة تصميم، ولا تُعتمد قبل قرار.

### 6.8 قائمة تحقق قبل تسليم أي وحدة

لكل وحدة تُنفَّذ، يجب أن تصح جميع النقاط التالية قبل اعتبارها منجزة:

1. كل مبلغ في عمود `*Piasters`، ولا عملية على `double`.
2. كل كمية عدد صحيح، وكل رفض للكسر له رمز خطأ ورسالة.
3. كل عملية تغييرية داخل معاملة واحدة، ولا كتابة خارجها.
4. كل إنشاء يقبل مفتاح idempotency ويرفض المحتوى المختلف.
5. كل عملية تاريخية تحمل لقطتها من الاسم والكود والسعر والتكلفة.
6. لا تعديل ولا حذف لسجل معتمد.
7. كل رقم مالي يمكن تتبعه إلى بند في هذا الفصل.
8. لا سجل يُكتب في دفتر أو خزنة أو مخزون قبل اللحظة التي تحددها الوثيقة.


---

## 7. Conflicts and Decisions

> **هذا الفصل محسوم.** قاعدة الحل في §7.0 تغطي كل تعارض بين سلوك منفَّذ ونص تصميم، وD-10 محسوم بقرار المستخدم. لا بلوك بلا حكم، ولا يجوز للـ AI أن يخالف حكمًا منها، ولا أن يخترع حكمًا لمسألة ليست هنا.
> أدلة التشغيل الحية أدناه مأخوذة من استخدام فعلي للواجهة المنشورة على `https://youssifomar12366-beep.github.io/OMAR/` في 24 ديسمبر 2026، على بيانات اختبار.

### 7.0 قاعدة الحل المعتمدة (24 ديسمبر 2026)

بموافقة المستخدم، بنصه: **"تمام اعتمد رأيك"**، تُطبَّق القاعدتان التاليتان على كل تعارض في هذا الفصل، فلا يبقى بلوك بلا حكم:

1. **التصميم هو مصدر الحقيقة.** حيث يخالف سلوك الواجهة الحالية وثيقة التصميم، يفوز التصميم، ويُصحَّح **منطق** الواجهة ليطابقه.
2. **تصميم الواجهة لا يتغير.** التصحيح في المنطق فقط: `js/services/*.js`, `js/storageService.js`, `js/modules/*.js` من جهة الحساب والتحقق. لا تعديل في `css/`، ولا في ألوان، ولا في تخطيط، ولا في بنية `index.html` المرئية.
3. **الـ Backend أولًا.** يُبنى الـ Backend إلى حالة عاملة قبل أي ربط، والواجهة تبقى على `localStorage` حتى ينتهي، وربطها بالـ API مرحلة لاحقة مستقلة (§9، Phase 9).

**حدود القاعدة:** هي تحسم أي تعارض بين سلوك منفَّذ وبنص مكتوب في الوثيقة. ولا تحسم ما تركته الوثيقة مفتوحًا بنصها، ولا ما لم تكتبه أصلًا. ما يبقى مفتوحًا مذكور في §7.2 بالسبب.

### 7.1 بلوكات القرار: الحكم والأثر

#### D-01: حالة الفاتورة عند الحفظ

- **الحكم:** التصميم يفوز. الفاتورة تُحفظ `SAVED`، ولا دفتر عميل ولا FIFO ولا درج عند الحفظ. تصبح `POSTED` فقط داخل معاملة إغلاق الطلعة الناجحة.
- **لماذا:** `[DOC-INV §22, §23.3]` ينص أن الحفظ لا يرحّل شيئًا، وأن الترحيل والاستهلاك يحدثان في الإغلاق وحده. سلوك الكود الحالي يجعل "الإغلاق الذري" بلا معنى، لأن كل أثر مالي وقع قبل الإغلاق.
- **ما يتغيّر في منطق الواجهة:** `invoiceService` يكتب `status: "saved"`، ولا يضيف `customerEntries` ولا `payments` عند الحفظ؛ وتُنقل كتابة القيدين إلى مسار الإغلاق.
- **الدليل:** `[CODE]` `invoiceService.js:559, 568–580, 779, 800`؛ وتشغيل حي: `INV-000001` ظهرت `posted` مع قيد 360000 وقيد تحصيل 300000 قبل أي إغلاق.

#### D-02: إلغاء الفاتورة

- **الحكم:** التصميم يفوز. لا آلية إلغاء. تُزال `cancelInvoice` من الواجهة ومن اختباراتها، ولا يُنفَّذ لها مسار في الـ Backend.
- **لماذا:** `[DOC-INV §22, §23.3, §30.6.1]` يعلن الفاتورة نهائية بعد الحفظ ولا يعتمد أي إلغاء أو تصحيح.
- **الكلفة المقبولة صراحةً:** خطأ في فاتورة محفوظة يصبح بلا مخرج حتى يُعتمد مسار تصحيح. هذا هو الفراغ G-04، ويبقى ظاهرًا كما هو.
- **الدليل:** `[CODE]` `invoiceService.js:1131–1185`، ولا شاشة تستدعيها اليوم.

#### D-03: متى تصبح الطلعة `returned`

- **الحكم:** التصميم يفوز. الحالات الداخلية `ON_ROAD` ثم `RETURN_RECORDED_INTERNAL` ثم `CLOSED`، والواجهة تعرض `open` حتى `CLOSED`. تسجيل الراجع لا يغيّر الحالة المعروضة.
- **لماذا:** `[DOC-INV §18, §27.4]` يمنع صراحةً تعيين `returned` عند الراجع أو اكتمال المبيعات.
- **ما يتغيّر في منطق الواجهة:** `recordReturn` لا يضع `status = "returned"`؛ تُضاف خطوة إغلاق صريحة، والواجهة تشتق `returned` من `CLOSED` فقط.
- **الدليل:** `[CODE]` `tripService.js:678–682, 705–728`؛ وتشغيل حي: الطلعة صارت `returned` فور حفظ الراجع.

#### D-04: حركة المخزون عند تسجيل الراجع

- **الحكم:** التصميم يفوز. لا حركة مخزنية عند تسجيل الراجع. الكمية تبقى في تخصيص العربية، وتنتقل إلى المخزن داخل معاملة الإغلاق فقط.
- **لماذا:** `[DOC-INV §21, §24]` ينص أن الإجمالي لا يتغيّر بالراجع قبل الإغلاق.
- **ما يتغيّر:** تُحذف حركتا `trip_return` من `recordReturn`، ويُنشأ نقل الراجع في الإغلاق، ويحتاج ذلك `TripLotAllocation` و`InventoryLotBalance`.
- **الدليل:** `[CODE]` `tripService.js:684–697`؛ وتشغيل حي: `trip_return:+1500` و`+10000` ظهرتا لحظة الحفظ.

#### D-05: تكلفة البضاعة المباعة

- **الحكم:** التصميم يفوز. كل بيع معتمد يستهلك دفعات FIFO ويُسجِّل `InventoryLotConsumption` بالكمية والتكلفة داخل معاملة الإغلاق. لا تُحسب التكلفة عند التقرير.
- **لماذا:** `[DOC-INV §9.2, §9.3, §24]` يجعل الاستهلاك المسجَّل هو أساس COGS، ويمنع اشتقاق التكلفة من سعر الشراء الحالي.
- **ما يتغيّر:** محاكاة FIFO في `reportService` تبقى للبيانات التاريخية فقط كأداة مطابقة، لا كمصدر للربح؛ والربح يُقرأ من الاستهلاك المسجَّل.
- **ما تبقّى معلّقًا:** تكلفة البيعات القديمة التي لم تُسجَّل لها دفعات. لا يُعاد تسعيرها بصمت؛ تُعالَج في ترحيل البيانات بقرار منفصل (§8.3، G-16).
- **الدليل:** `[CODE]` `reportService.js:19–56, 422–520`؛ وتشغيل حي: ربح 600 بتكلفة 3,000 محسوبة عند العرض مع تحذير تقدير.

#### D-07: الخزنة

- **الحكم:** التصميم يفوز. دفتر حركات نقدية مع مرجع فريد لكل حركة، وسجل `TripCashHandover` مرة واحدة عند الإغلاق. الرقم المحسوب في التقرير لا يبقى مصدر الحقيقة.
- **لماذا:** `[DOC-INV §23.3, §25.8, §30.8]` يمنع تكرار التسليم ويمنع أي رصيد غير مشتق من حركة معتمدة.
- **ما تبقّى معلّقًا:** الرصيد الافتتاحي للدرج (G-18) لأن الوثيقة لا تذكره.
- **الدليل:** `[CODE]` `reportService.js:944–1030`؛ وتشغيل حي: `-1,000.00` بلا تحذير.

#### D-08: لقطة سطر الطلبية

- **الحكم:** التصميم يفوز. اللقطة تضم كود الصنف مع الاسم والكمية والسعرين وإجمالي السطر.
- **لماذا:** `[DOC-CO §3.3.1, §8.1]` يعدّد الكود صراحةً.
- **ما يتغيّر:** يُضاف `productCode` إلى سطر الطلبية، وتُعرض الطلبيات القديمة بعلامة "غير مسجل في البيانات القديمة" بدل قيمة مخترعة.
- **الدليل:** `[CODE]` `purchaseService.js`؛ وتشغيل حي: سطر `PUR-000001` بلا كود.

#### D-09: `EventType` و`MovementType`

- **الحكم:** التصميم يفوز. نوع حركة واحد حقيقي، و`OPENING` و`RECEIPT` مقبولان فعلًا في الخدمة والـ trigger والمخطط.
- **لماذا:** `[DOC-INV §11.2, §12 بند 10]` يطلب التوحيد ويرفض الاعتماد على إعدادات متعارضة، و`[DOC-INV §4, §5]` يحتاج النوعين.
- **ما يتغيّر:** `EventType` لم يبقَ مقيّدًا بثلاث قيم؛ إعادة بناء `InventoryEvent` في v3، وإعادة تصنيف الحركات القديمة، وقبول الأنواع في `ValidateMovement`.
- **الدليل:** `[CODE]` `DatabaseSchema.cs` (`CHECK` ثلاثي)، `DatabaseMigrations.cs` (12 نوعًا في الـ trigger)، `InventoryFoundationService.cs` (8 أنواع مقبولة فقط).

#### D-10: نوع ربط `InventoryLocation.VehicleReferenceId`

- **الحكم:** قرار المستخدم (24 ديسمبر 2026، بنصه "تمام اعمل كدا"): يصبح العمود `VehicleReferenceId INTEGER NULL` مع مفتاح أجنبي إلى `Vehicle(VehicleId)`، فتمنع قاعدة البيانات نفسها أي موقع يشير إلى عربية غير موجودة.
- **لماذا:** الوثيقة تترك النوع مفتوحًا وتطلب اعتمادًا صريحًا `[DOC-INV §25.1, §27.1]`، والقرار يختار التكامل الذي يفرضه المخطط بدل التحقق في الخدمة. لا كلفة إضافية: `InventoryLocation` يُعاد بناؤه في v3 أصلًا، فيُكتب العمود والمفتاح في الإنشاء نفسه.
- **ما يتغيّر:** نوع العمود من `TEXT` إلى `INTEGER`، وإضافة `REFERENCES Vehicle(VehicleId) ON UPDATE CASCADE ON DELETE RESTRICT`، وربط مسار التحميل بموقع العربية عبر هذا المعرّف، وحذف التحقق اليدوي من وجود العربية من الخدمة لأنه صار مضمونًا بالمفتاح.
- **الأثر على البيانات القائمة:** لا مسار في v2 يكتب هذا العمود، والبذرة الوحيدة (`MAIN-WAREHOUSE`) تُدخله `NULL`، فإعادة بناء الجدول لا تفقد قيمة.
- **الدليل:** `[CODE]` `DatabaseMigrations.cs` يعرّف العمود `VehicleReferenceId TEXT NULL`، ولا خدمة ولا API تكتبه.

#### D-11: تعطيل صنف أو موقع وطلعة قائمة

- **الحكم:** التصميم يفوز. التعطيل يمنع الاستخدام في العمليات **الجديدة** فقط، ولا يمنع إكمال دورة قائمة (راجع، إغلاق).
- **لماذا:** `[DOC-INV §3.3, §12 بند 13]` يحدد المنع على الاستخدام الجديد ويحفظ التاريخ، ولا يجيز حبس طلعة مفتوحة.
- **ما يتغيّر:** `ValidateProductLocation` تُميَّز بين عملية جديدة وعملية إكمال؛ الإكمال يقبل الصنف أو الموقع المعطّل بشرط أن يكون السجل موجودًا.
- **الدليل:** `[CODE]` `InventoryFoundationService.cs` يشترط `IsActive = 1` للصنف والموقع في كل حركة.

#### D-12: snapshot بيانات العميل في الفاتورة

- **الحكم:** التصميم يفوز. لا تُحفظ بيانات العميل في الفاتورة، ويُقرأ العميل بـ`CustomerId`.
- **لماذا:** `[DOC-INV §30.2, §30.4]` ينص على عدم وجود نسخ تاريخية لبيانات العميل.
- **ما يتغيّر:** تُحذف حقول `customerName`, `customerCode`, `customerPhone`, `customerAddress` من الفاتورة، وتُقرأ من سجل العميل الحالي عند العرض.
- **الدليل:** `[CODE]` `invoiceService.js:766–772`؛ وتشغيل حي: الفاتورة تحمل الأربعة.

#### D-13: صنف بكمية صفر داخل الطلعة

- **الحكم:** التصميم يفوز. الصفر لا يُنشئ `TripItem`، والسطر يُضاف فقط عند أول تزويدة لصنف غير موجود.
- **لماذا:** `[DOC-INV §19, §20]`.
- **ما يتغيّر:** `createTrip` يتجاهل الصفر، وعدد أصناف الطلعة يُحسب من الصفوف الفعلية.
- **الدليل:** `[CODE]` `tripService.js`؛ وتشغيل حي: طلعة بصنف محمّل واحد عرضت "عدد الأصناف ٢".

#### D-14: مطابقة النقدية عند الإغلاق

- **الحكم:** التصميم يفوز. الإغلاق يشترط `SUM(CustomerCashPaid) = TripReturn.CashReturnedPiasters`، وفشله `cash_mismatch` بلا إغلاق.
- **لماذا:** `[DOC-INV §23.2]` شرط صريح.
- **ما يتغيّر:** تُضاف المطابقة إلى مسار الإغلاق، ويصبح أي فرق نقدي مانعًا لا تحذيرًا.
- **الدليل:** `[CODE]` لا مقارنة لـ`cashReturnedCents` بأي مجموع في أي ملف.

### 7.2 جدول الأحكام

| # | الموضوع | الحكم | الأثر الفوري |
|---|---|---|---|
| D-01 | حالة الفاتورة | التصميم: `SAVED` ثم `POSTED` عند الإغلاق | نقل قيد الدفتر والتحصيل إلى الإغلاق |
| D-02 | إلغاء الفاتورة | التصميم: لا إلغاء | إزالة `cancelInvoice` من الواجهة |
| D-03 | حالة الطلعة | التصميم: `CLOSED` فقط بعد الإغلاق | إضافة خطوة إغلاق صريحة |
| D-04 | حركة الراجع | التصميم: عند الإغلاق فقط | حذف `trip_return` من تسجيل الراجع |
| D-05 | تكلفة البيع | التصميم: استهلاك مسجَّل | الربح من `InventoryLotConsumption` |
| D-07 | الخزنة | التصميم: دفتر + تسليم | إضافة حركات نقدية و`TripCashHandover` |
| D-08 | لقطة الطلبية | التصميم: بكود | إضافة `productCode` |
| D-09 | نوع الحركة | التصميم: نوع حقيقي موحّد | إعادة بناء `InventoryEvent` |
| D-10 | ربط العربية | قرار المستخدم: `INTEGER` بمفتاح أجنبي | إعادة بناء `InventoryLocation` بالعمود والمفتاح |
| D-11 | التعطيل | التصميم: يمنع الجديد فقط | تمييز الإكمال من الجديد |
| D-12 | لقطة العميل | التصميم: بلا snapshot | حذف الحقول الأربعة |
| D-13 | صنف صفري | التصميم: لا `TripItem` | تجاهل الصفر عند التحميل |
| D-14 | مطابقة النقدية | التصميم: شرط إغلاق | إضافة المطابقة |

**ملخص:** كل البلوكات محسومة. ثلاثة عشر منها بقاعدة الحل في §7.0، وD-10 بقرار المستخدم. لا قرار مفتوح في هذا الفصل، ويبقى من §7.3 ما لم تكتبه الوثائق أصلًا.

### 7.3 الفراغات: ما لا تقوله الوثائق

هذه ليست تعارضات، بل أسئلة بلا جواب في أي مصدر. **لا يجوز اختراع جواب لها.** كل بند هنا يعني: توقف، سجّل السؤال، وانتظر.

| # | السؤال المفتوح | لماذا يمنع التنفيذ | المصدر |
|---|---|---|---|
| G-01 | الإجراء التصحيحي لطلبية معتمدة بها خطأ | لا حذف ولا إلغاء مسموح، فلا مخرج لخطأ إدخال | `[DOC-CO §11]` |
| G-02 | هل الشركة هي المورد الوحيد دائمًا | يحدد شكل كيان المورد والمفاتيح | `[DOC-CO §11]` |
| G-03 | نطاق صافي الربح: COGS فقط أم مع مصاريف وخصومات ومرتجعات | يغيّر رقم الربح في كل تقرير | `[DOC-INV §13]` |
| G-04 | آلية تصحيح أو إلغاء فاتورة محفوظة أو مرحّلة | يحدد إن كان هناك `correction` أم لا | `[DOC-INV §22, §23.3, §30.6.1]` |
| G-05 | دورة الخروج من فشل الإغلاق بعد راجع نهائي وفواتير محفوظة | لا مسار موثق للاستكمال، والوضع معلّق | `[DOC-INV §28 Pending]` |
| G-06 | سياسة تعطيل العربية والسائق | يحدد هل التعطيل يمنع طلعة قائمة | `[DOC-INV §28]` |
| G-07 | حفظ العميل الجديد تلقائيًا داخل الطلعة، وإنشاء عميل بلا عنوان | يحدد دورة إنشاء العميل من الفاتورة | `[DOC-INV §28]` |
| G-08 | قاعدة توحيد أرقام الهاتف قبل فحص التكرار | يحدد ما يُقارن في الفهرس الفريد | `[DOC-INV §30.11]` |
| G-09 | طرق الدفع المعتمدة | الواجهة تعرض 4 طرق، ولا قائمة معتمدة | `[DOC-INV §30.11]` |
| G-10 | ترتيب الحركات عند تساوي التاريخ التشغيلي والتوقيت | يحدد ترتيب الرصيد بعد الحركة | `[DOC-INV §30.11]` |
| G-11 | سلوك العميل المعطّل المرتبط بطلعة مفتوحة | يحدد هل يُمنع التعطيل | `[DOC-INV §30.5, §30.11]` |
| G-12 | حالة العميل عند تاريخ تشغيلي سابق | تحتاج سجل تغيّرات حالة غير موجود | `[DOC-INV §30.1, §30.11]` |
| G-13 | الفترة الزمنية لبطاقات المبيعات والتحصيلات | يغيّر كل رقم في بطاقات العملاء | `[DOC-INV §30.11]` |
| G-14 | موقع الاستلام لطلبية الشركة | وثيقة المخزون لا تفترض موقعًا افتراضيًا | `[DOC-CO §3.6]` |
| G-15 | مصير `backend/PHASE-5-0-FINANCIAL-DESIGN.md` | مستند مفقود تُحيل إليه الوثيقتان | `PROJECT-STATUS-REPORT` §9.1 |
| G-16 | مصير بيانات `localStorage` القائمة | تُرحَّل أم تُهمل، ولا نسخة احتياطية موجودة | `PROJECT-STATUS-REPORT` §9.1 |
| G-17 | اختبارات الخادم غير موجودة كمصدر | `Omar.Backend.Tests` يحتوي `.exe` فقط بلا `.csproj` | `PROJECT-STATUS-REPORT` §4.4 |
| G-18 | الرصيد الافتتاحي للدرج | الواجهة تطلبه يدويًا، ولا بند تصميم يغطيه | `[DOC-INV §30.8]` مقابل `[CODE]` |
| G-19 | المصاريف وسداد السلف والرهن | موجودة في الواجهة، ولا تصميم خادم لها | `[CODE]` `expenseService.js`, `pledgeService.js` |
| G-20 | فاتورة عميل خارج طلعة | لا معادلة ولا دورة ولا حالة معتمدة | `[DOC-INV §22]` |
| G-21 | المصادقة وCORS | loopback ليس تصريح صلاحية، ولا قرار بديل | `[DOC-INV §26.4]` |
| G-22 | صلاحية `urlacl` لـ HttpListener على Windows 7 بحساب غير مدير | غير موثقة في المستودع، وقد تمنع التشغيل | `PROJECT-STATUS-REPORT` §9.1 |

---

## 8. The Quantity-Unit Rule

### 8.0 قرار معتمد (24 ديسمبر 2026)

قرار المستخدم، بنصه: **"مفيش كسر الكراتين والبضاعة أعداد صحيحة، الفلوس هي اللي فلوت."**

وبذلك تُقرأ القاعدة على النحو التالي، وهي **معتمدة ولا تُناقش**:

1. الكميات أعداد صحيحة في كل مكان: الـ Backend والـ API والواجهة والبيانات. لا كسر كرتونة، ولا `quantityMilli` كتمثيل معتمد.
2. قبول الواجهة لكمية كسرية (رصيد افتتاحي 10.5، تحميل 1.5، راجع 1.5) **عيب يُصلَح، وليس سلوكًا يُحفظ**.
3. المال هو الشيء الوحيد الذي يحتمل كسورًا في العالم الحقيقي، ويُخزَّن عددًا صحيحًا بالقرش في أعمدة `*Piasters`، فلا يضيع منه شيء بالتقريب.
4. تحويل بيانات `quantityMilli` الموجودة: القسمة على 1000 عند القراءة، والضرب في 1000 عند الإرسال للواجهة، وأي صف مخزَّن بكمية غير صحيحة **يجب حلّه قبل الاستيراد، ولا يُقرَّب بصمت**.
5. إصلاح التحقق في الواجهة (ملفات `js/services/*.js` فقط، لا `css/` ولا `index.html` ولا التصميم) مسموح به ومطلوب، لأنه إصلاح تحقق لا تغيير تصميم.

### 8.1 التعارض كما هو

| الطرف | الواقع | المصدر |
|---|---|---|
| الواجهة | كل كمية تُخزَّن `quantityMilli` (عدد صحيح = الكمية × 1000)، أي حتى 3 منازل عشرية | `[CODE]` `js/storageService.js`، `js/services/*.js` |
| التصميم | الكميات أعداد صحيحة بوحدة الصنف، بلا أجزاء ولا تمثيل مصغّر، والوثيقة تصف تمثيل الواجهة بأنه **غير موافق عليه** كتصميم خادم | `[DOC-INV §1.3, §12 بند 5, §28 قرار معتمد]` |
| الواقع المركّب | الإنفاذ اليوم غير متسق: الرصيد الافتتاحي يقبل 3 منازل، والتزويد اليدوي يرفض الكسر، وتزويد الطلعة والراجع يقبلان 3 منازل، وسطور فاتورة الطلعة وحدها تفرض عددًا صحيحًا | `[CODE]` + تشغيل حي |

ما رأيته في التشغيل: رصيد افتتاحي 10.5 كرتونة حُفظ وعُرض `١٠٫٥`؛ تزويد المخزن رفض 2.5 برسالة "يجب أن تكون كمية التزويد رقمًا صحيحًا موجبًا أكبر من صفر"؛ تزويد تحميلة قبل 1.5 كرتونة وسجّلها `1500`؛ سطر فاتورة طلعة يفرض `quantityMilli % 1000 === 0`.

### 8.2 القاعدة التقنية للتحويل `[PROPOSED]`

```text
BackendQuantity (Integer) = quantityMilli / 1000
صالح فقط إذا: quantityMilli % 1000 == 0
الكسر مرفوض دائمًا في الـ Backend: لا تقريب، لا قص، لا احتساب كسور.
عند الإرسال للواجهة: quantityMilli = BackendQuantity * 1000
```

- لا يُستخدم `Math.round` ولا `parseInt` ولا `decimal` في أي مكان في الـ Backend.
- أي طلب يحتوي كسرًا يُرفض بـ `validation_error` ورسالة تحدد الصنف والكمية.
- الواجهة تبقى كما هي في هذه المرحلة: التحويل يحدث في طبقة العميل التي ستُبنى لاحقًا، لا في `css/` ولا في الوحدات.

### 8.3 ترحيل بيانات `quantityMilli`

**الحكم بقاعدة §7.0:** التصميم يفوز، والكسور لا تبقى. القاعدة المعتمدة:

1. كل صف مخزَّن بكمية غير صحيحة (`quantityMilli % 1000 != 0`) **يُرفض عند الاستيراد**، ولا يُقرَّب ولا يُقصّ ولا يُهمَل.
2. الاستيراد لا يبدأ قبل أن يصبح كل صف صحيحًا: الصفوف الكسرية تُصحَّح في الواجهة أولًا، ثم يُعاد التصدير.
3. أداة الاستيراد تُخرج تقريرًا بالصفوف المرفوضة: المجموعة، المعرّف، الكمية، وأقرب عددين صحيحين، ليصححها المستخدم بنفسه.
4. لا تُنشأ أعمدة كسرية في الـ Backend، ولا مسار قراءة يمرر كسورًا إلى الواجهة.

**لماذا:** `[DOC-INV §1.3, §28 قرار معتمد]` يمنع الأجزاء، وقرار المستخدم في §8.0 ينص على أن الكسور عيب لا سلوك.

**ما تبقّى معلّقًا فعلًا، وهو ليس قرارًا:** عدد الصفوف الكسرية الموجودة في بيانات المستخدم. هذا رقم يُقاس بتصدير `localStorage` وعدّ الصفوف، ولا يُعرف من الكود. حتى يُقاس، لا يمكن تقدير حجم التصحيح، وهذا سبب وجوب التصدير قبل الترحيل.

### 8.4 ما يجب ألا يفعله الـ AI هنا

- لا يكتب تحويلًا في الـ Backend يقبل كسرًا، ولا "مؤقتًا".
- لا يقرّب كمية ولا يقصّها بصمت، ولا يُهمل صفًا كسريًا.
- لا يعدّل `css/` ولا `index.html` ولا التصميم عند إصلاح التحقق: التعديل في منطق التحقق فقط.


---

## 9. Implementation Order

### 9.1 نقطة البداية المؤكدة

**تحذير الحالة:** ما في هذا الجدول مأخوذ من المستودع العام عند آخر كوميت مدفوع، `966d186`. **المستودع المحلي عند المستخدم قد يكون متقدمًا عليه**، ومثال ذلك وجود `backend/Omar.Backend.Tests/Omar.Backend.Tests.csproj` محليًا بينما المستودع العام لا يحوي تحت `Tests` سوى `bin/obj`. القاعدة الملزمة: **الحالة المحلية هي الحقيقة**، والـ AI يتحقق منها ويبني عليها، ويُبلِغ بالفرق عن هذا الجدول بدل افتراض أن الوصف أدق من الملفات التي أمامه.

| البند | القيمة عند `966d186` |
|---|---|
| المخطط | v2، والـ endpoint الوحيد `/api/health` |
| الخدمات الموجودة | `InventoryFoundationService.Transfer`, `CustomerLedgerFoundationService.AddEntry`, `RequestDeduplicationService`, `SequenceAllocator` |
| الاختبارات | `backend/Omar.Backend.Tests` بلا ملفات مصدر عند `966d186` (`bin/obj` فقط)، وقد يوجد مشروع اختبار محليًا |
| الواجهة | تعمل على `localStorage`، وتمثل السلوك الفعلي اليوم |

### 9.2 شرطان قبل أي سطر كود

1. **قرارات §7 محسومة** بقاعدة الحل وبقرار D-10، وقاعدة §8.3 مطبقة. لا قرار معلق يمنع البدء، ويبقى الفراغ G-18 مطلوبًا قبل Phase 8 فقط.
2. **تصميم migration v3 كمستند** (`backend/PHASE-6-SCHEMA-V3-DESIGN.md` أو ما يوافق عليه المستخدم) يُراجع ويُعتمد قبل كتابة أي `ALTER` أو `CREATE`. هذا شرط مكتوب في الوثيقتين `[DOC-INV §14, §29]`.

### 9.3 المراحل

#### Phase 0: القرارات (ليست مرحلة برمجية)

- **العمل:** لا قرار مفتوح في §7. المطلوب هنا: قياس الصفوف الكسرية في البيانات (§8.3)، والإجابة عن الفراغات التي تحجب المرحلة التالية، وأهمها G-18 (رصيد الدرج الافتتاحي) وG-21 (المصادقة وCORS) وG-14 (موقع الاستلام).
- **معيار القبول:** تقرير الصفوف الكسرية موجود، وكل بند يُفتح من §7.3 ويحجب مرحلة له جواب مكتوب.
- **لا يُكتب كود في هذه المرحلة.**

#### Phase 1: مستند v3 (تصميم فقط)

- **العمل:** مستند يثبت: أعمدة `Product` و`Customer`، الجداول الجديدة، توحيد `EventType`/`MovementType`، الفهارس المطلوبة (`OperationalDateKey`)، وإعادة بناء `InventoryEvent` إن لزم.
- **معيار القبول:** كل جدول وعمود وقيد وفهرس مذكور بالاسم والنوع، وكل بند مُسند إلى §4 من هذا المستند، ولا اسم `[PROPOSED]` بلا تثبيت.

#### Phase 2: طبقة النقل والاختبارات

- **العمل:** مُوجِّه مسارات، مُسلسِل JSON حقيقي، غلاف أخطاء موحد، ربط `RequestDeduplicationService` بمسار HTTP، وإعادة إنشاء مشروع الاختبارات كمصدر (`.csproj` + ملفات).
- **معيار القبول:** `GET /api/health` يعمل كما هو؛ مسار غير موجود 404؛ طريقة غير مسموحة 405؛ خطأ داخلي 500 بغلاف موحد؛ اختبار آلي واحد على الأقل لكل حالة؛ `dotnet test` أو `msbuild` + تشغيل يعمل من المستودع.

#### Phase 3: Migration v3

- **العمل:** `MigrateToVersion3` بشرط الإصدار، ورفع `CurrentVersion = 3`، وعدم لمس `MigrateToVersion2`.
- **معيار القبول:** قاعدة v2 موجودة تُرقّى إلى v3 بلا فقدان صف؛ تشغيل ثانٍ لا يغيّر شيئًا؛ قاعدة v3 أقدم لا تُرفض؛ اختبار يقارن عدد الصفوف قبل وبعد؛ فشل أي خطوة لا يترك نصف مخطط.

#### Phase 4: الأصناف والمخزون

- **العمل:** `POST /api/products` (مع `OPENING` + رصيد + دفعة)، `PUT`, `PATCH /active`, `POST /replenishments`, وقراءات الحركات والأرصدة والدفعات.
- **معيار القبول:** رصيد افتتاحي موجب يُنتج حركة ورصيدًا ودفعة؛ الصفر لا يُنتج شيئًا؛ كل تزويدة دفعة مستقلة بتكلفة السعر الحالي؛ تعديل السعر لا يغيّر دفعة؛ صنف معطل يُرفض في العمليات الجديدة؛ لا رصيد سالب؛ `BalanceAfterQuantity` = إجمالي الصنف؛ إعادة الإرسال بنفس المفتاح لا تُنشئ شيئًا.

#### Phase 5: الأسطول والطلعات

- **العمل:** `Vehicle`, `Driver`, `POST /api/trips`, `GET`, التفاصيل، `restocks`, `return`, `reconciliation`.
- **معيار القبول:** التحميل يخصم من المخزن ويضيف للعربية والإجمالي ثابت؛ تجاوز المخزن مرفوض؛ الرقم اليومي بلا تكرار؛ التزويدة في `ON_ROAD` فقط؛ الراجع مرة واحدة ونهائي وبلا حركة مخزنية؛ كل مكوّن رجوع يحمل `InventoryLotId`؛ الحالة تنتقل حسب §6.6.1 فقط.

#### Phase 6: الفواتير والعملاء والإغلاق

- **العمل:** `POST /api/trips/{tripId}/customer-invoices` بحالة `SAVED`، ومسارات العملاء، و`POST /api/trips/{tripId}/close`.
- **معيار القبول:** الأمثلة الأربعة في §6.3.2 تمر كاختبارات؛ الحفظ لا يمس دفتر العميل ولا FIFO ولا الدرج؛ الإغلاق يرفض `quantity_mismatch` و`cash_mismatch`؛ الإغلاق الناجح يرحّل الكل مرة واحدة ويُنشئ `TripCashHandover`؛ إعادة محاولة الإغلاق لا تكرر أثرًا؛ الفاتورة بعد `POSTED` غير قابلة للتعديل عبر أي مسار.

#### Phase 7: حساب الشركة

- **العمل:** الطلبية والبونص والسداد والكشوف.
- **معيار القبول:** البطاقات الثلاث تطابق معادلات §6.2.1؛ البونص `MIN/MAX` بالحالات الأربع؛ السداد الأكبر من المديونية مرفوض بلا أثر؛ كل طلبية تُنشئ دفعة بتكلفة سطرها؛ التسلسل العام مستمر ولا يُستهلك عند الفشل؛ اعتماد الطلبية يحدّث `SalePricePiasters` في نفس المعاملة.

#### Phase 8: الخزنة والتقارير

- **العمل:** حركات نقدية، رصيد درج مشتق، تقارير الربح من الاستهلاك المسجّل.
- **معيار القبول:** كل حركة نقدية لها مرجع فريد يمنع التكرار؛ تسليم الدرج مرة واحدة لكل طلعة؛ تحصيل الدين السابق يدخل الدرج مرة واحدة؛ البونص لا يدخل؛ الربح = البيع − الاستهلاك المسجّل بلا تقدير.

#### Phase 9: ربط الواجهة والترحيل (بعد قرارات §8.3 وG-16)

- **العمل:** عميل API في الواجهة، إزالة القراءة والكتابة المباشرة من الخدمات، ومسار ترحيل البيانات.
- **معيار القبول:** لا يبقى أي `localStorage` كمصدر حقيقة؛ كل شاشة تقرأ من الـ API؛ أرقام ما قبل الترحيل وما بعده موثقة ومفسرة؛ نسخة احتياطية قبل الترحيل.

### 9.4 قاعدة التنفيذ

كل مرحلة تُسلَّم وتُراجع قبل التالية. لا تُفتح مرحلة لأن "الوقت يسمح"، ولا تُدمج مرحلتان في تسليم واحد.

---

## 10. Rules for the AI

هذه قواعد تشغيل دائمة، لا تُلغى بتعليم لحظي في محادثة.

1. **لا تخترع قرارًا.** إن لم يكن في هذا المستند أو في الوثيقتين، فهو غير موجود. اكتب السؤال في `DECISIONS-NEEDED.md` وتوقف عن الجزء المتأثر فقط.
2. **لا تغيّر قاعدة محاسبية معتمدة.** المعادلات في §6 تُنسخ كما هي. أي تعديل يحتاج قرارًا مكتوبًا من المستخدم.
3. **التعارض يُحسم بالتصميم.** حين يخالف سلوك الواجهة نص التصميم، التصميم يفوز ويُصحَّح المنطق (§7.0). وحين تترك الوثيقة المسألة مفتوحة بنصها، لا تختر: أضف بلوك D جديدًا بنفس الشكل وسلّمه للمستخدم.
4. **الواجهة لا تُلمس.** لا تعديل في `css/` ولا `index.html` ولا التصميم ولا الألوان ولا التخطيط ولا سلوك الشاشات، حتى لو كان التعديل "تحسينًا".
5. **لا تغيير في المخطط بلا مستند معتمد.** الترحيل يُكتب بعد تصميم v3 المعتمد، وبإضافة فقط حيث يمكن.
6. **لا تحذف ولا تعدّل جدولًا أو عمودًا قائمًا**، ولا تعِد تسميته، إلا بخطوة إعادة بناء موثقة في مستند v3.
7. **المال بالقرش والكمية عدد صحيح.** أي كود يخالف ذلك مرفوض حتى لو "يعمل".
8. **كل عملية في معاملة واحدة، ومع idempotency، وبتسجيل لقطة تاريخية.**
9. **لا تُنفِّذ وحدة نصفها.** إن كانت الوحدة تحتاج قرارًا معلقًا، لا تُسلَّم نسخة تعمل بافتراض مؤقت.
10. **كل ادعاء يحتاج مصدرًا.** في الكود: مسار الملف والسطر. في التصميم: رقم البند. في التشغيل: ما رأيته فعلًا. لا تكتب "معتمد" عن شيء لم تقرأه.
11. **عند الصمت: توقف واسأل.** لا تملأ الفراغ بمنطق عام، ولا بـ"أفضل ممارسة"، ولا بما تفعله الواجهة اليوم.
12. **لا تُعِد بناء ما هو موجود.** `RequestDeduplicationService` و`SequenceAllocator` و`InventoryFoundationService` أساس يُستخدم ويُوسَّع، لا يُستبدل.
13. **لا تفتح شبكة.** كل شيء على loopback، بلا خدمات خارجية ولا حزم جديدة بلا موافقة.
14. **كل تسليم يحمل معايير قبوله.** لا تقل "تم" بلا دليل اختبار أو رقم مطابق.

### 10.1 عندما تكون الوثائق صامتة: الإجراء

1. اكتب البند في `DECISIONS-NEEDED.md` بصيغة: السؤال، لماذا يمنع التنفيذ، الخيارات، وكلفة كل خيار.
2. نفّذ ما لا يعتمد على الجواب، وأوقِف الجزء المتأثر فقط.
3. أبلِغ المسؤول في التقرير التالي، ولا تنتظر صمتًا.
4. لا تُغلِق البند بافتراض، ولا تحذفه لأنه "غير مهم".

---

## ملحق A: خريطة المصادر

| الملف | ما يثبته |
|---|---|
| `backend/Omar.Backend/Data/DatabaseSchema.cs` | الإصدار 2، تسلسل التهيئة، جداول v1، البذور |
| `backend/Omar.Backend/Data/DatabaseMigrations.cs` | جداول v2، أعمدة الترحيل، الفهارس، الـ triggers |
| `backend/Omar.Backend/Data/SqliteDatabase.cs` | الـ PRAGMAs وسلسلة الاتصال |
| `backend/Omar.Backend/Http/LocalHttpServer.cs` | GET فقط، `/api/health` فقط، الحلقة المتزامنة، 404/405/500 |
| `backend/Omar.Backend/Http/JsonResponse.cs` | غلاف الخطأ وبناء JSON يدويًا |
| `backend/Omar.Backend/Program.cs` | تسلسل بدء التشغيل والإغلاق |
| `backend/Omar.Backend/ServerSettings.cs` + `App.config` | البادئة والمسار والإصدار ورفض غير loopback |
| `backend/Omar.Backend/RuntimeLog.cs` | ملف السجل وصيغته |
| `backend/Omar.Backend/Services/InventoryFoundationService.cs` | قواعد النقل والتحقق وأنواع الحركة المرفوضة |
| `backend/Omar.Backend/Services/CustomerLedgerFoundationService.cs` | قيد الدفتر الموقّع والانعكاس |
| `backend/Omar.Backend/Services/RequestDeduplicationService.cs` | مفتاح الطلب والبصمة والحالات |
| `backend/Omar.Backend/Services/SequenceAllocator.cs` | تخصيص التسلسل |
| `js/storageService.js` | مفتاح التخزين، `schemaVersion = 10`، `validateState`، `quantityMilli` |
| `js/services/invoiceService.js` | `posted` عند الحفظ، دفتر فوري، snapshot العميل، `cancelInvoice` |
| `js/services/tripService.js` | `returned` عند الراجع، `trip_return` الفوري، غياب مطابقة النقدية |
| `js/services/reportService.js` | محاكاة FIFO والتقريب، صيغة الدرج |
| `js/services/purchaseService.js` | لقطة الطلبية بلا كود |
| `js/services/inventoryService.js` | رفض الكسر في التزويد اليدوي |
| `js/services/pledgeService.js` | مفتاح `warehousePledges` خارج `storageService` |

## ملحق B: المصطلحات

| المصطلح | المعنى |
|---|---|
| قرش / Piasters | الوحدة المخزنة للمال. كل عمود مالي ينتهي بـ`Piasters` |
| `quantityMilli` | كمية الواجهة بثلاث منازل عشرية، مرفوضة في الـ Backend |
| `OperationalDateKey` | التاريخ التشغيلي `YYYY-MM-DD`، لا ساعة الجهاز |
| `SAVED` | فاتورة محفوظة غير مرحّلة |
| `POSTED` | فاتورة معتمدة داخل إغلاق طلعة ناجح |
| `ON_ROAD` / `RETURN_RECORDED_INTERNAL` / `CLOSED` | حالات الطلعة الداخلية |
| `open` / `returned` | الحالتان المعروضتان في الواجهة |
| دفعة / Lot | `InventoryLot`: كمية أصلية ومتبقية وتكلفة وحدة ثابتة |
| استهلاك / Consumption | `InventoryLotConsumption`: كمية وتكلفة مسحوبة من دفعة بحركة |
| اللقطة / Snapshot | قيم محفوظة وقت العملية لا تتغير بتغيّر الكتالوج |

## ملحق C: سجل التشغيل الحي (24 ديسمبر 2026)

بيانات اختبار على الواجهة المنشورة، والغرض إثبات السلوك لا تقييمه:

| # | ما فعلته | ما رأيته |
|---|---|---|
| 1 | تاريخ تشغيلي `24/12/2026` | حُفظ في `sessionStorage` بالمفتاح `warehouseOperationalDate` بقيمة `2026-12-24` |
| 2 | صنف `P001` برصيد افتتاحي 10.5 | حُفظ وعُرض `١٠٫٥`، وحركة `opening` بكمية `10500`. **عيب مؤكد بقرار المستخدم (§8.0)** |
| 3 | تزويد يدوي 2.5 على `P002` | رُفض: "يجب أن تكون كمية التزويد رقمًا صحيحًا موجبًا أكبر من صفر" |
| 4 | تعديل سعر شراء `P002` إلى 110 | تغيّر السعر بلا أي حركة جديدة |
| 5 | تزويد 50 على `P002` | حركة `stock_replenishment` بتكلفة `11000` |
| 6 | طلعة على عربية 1 وسائق محمد، تحميل 40 من `P002` | `trip_issue` بكمية `-40000`، ورصيد المخزون الكلي نقص 40 |
| 7 | تزويد تحميلة 1.5 من `P001` | قُبل، حركة `trip_replenishment` بكمية `-1500`. **عيب مؤكد بقرار المستخدم (§8.0)** |
| 8 | فاتورة لعميل جديد: 30 كرتونة، مدفوع 3000 | حُفظت `posted`، قيدا دفتر (360000 و300000)، وسجل تحصيل |
| 9 | تسجيل راجع 10 من `P002` و1.5 من `P001` (الراجع الكسري عيب كذلك)، نقد 3000 | حركتا `trip_return` فورًا، والحالة `returned` و`salesCompletedAt` في نفس الحفظ |
| 10 | التقرير | مبيعات 3,600، ربح 600، ثم 1,600 بعد بونص 7,000 على مديونية 6,000 |
| 11 | محاولة تحميل 999 من `P002` (المتاح 220) | رُفض: "المخزون غير كافٍ للصنف كوكاكولا 1 لتر؛ المتاح 220 كرتونة" |
| 12 | طلبية 100 × 110 لـ`P002` بسعر بيع جديد 130، مدفوع 5,000 | السعر الحالي أصبح 130، حركة `purchase_receipt` بلا تكلفة وحدة، ولقطة بلا كود |
| 13 | سداد 1,000 على مديونية 0 | رُفض: "مبلغ السداد يتجاوز المديونية المستحقة للشركة" |
| 14 | رصيد درج افتتاحي 1,000 | السيولة `-1,000.00` بلا تحذير |

ما لم أستطع الوصول إليه: فاتورة خارج طلعة (لا شاشة)، إلغاء فاتورة (لا شاشة)، وإدخال رصيد الدرج من نافذة `prompt` (أداة المتصفح تغلقها؛ ضبطته عبر خدمة التطبيق نفسها).

## ملحق D: ما لا يقرره هذا المستند

- لا يقرر أي بلوك في §7.
- لا يقرر مصير الكسور الموجودة في §8.3.
- لا يقرر أسماء `[PROPOSED]` نهائيًا.
- لا يقرر ترقيم المراحل التاريخي (المستند المفقود G-15).
- لا يقرر المصادقة ولا CORS ولا موقع الاستلام ولا أي بند في §7.3.
