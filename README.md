# מערכת תמיכות - מינהל התרבות והספורט (POC)

מבחן מעשי רמה ג' - הוכחת היתכנות (POC) קטנה מסוג full-stack לחיפוש בקשות תמיכה. אפשר לסנן בקשות לפי סוג גוף, תחום תמיכה, סטטוס ושנה, או להקליד שאלה בשפה חופשית בעברית (למשל "הצג בקשות שאושרו לעמותות בספורט ב-2025") שהופכת לאותם פילטרים. התוצאות מוצגות בטבלה עברית (RTL) עם עימוד, ואת החיפושים השכיחים אפשר לשמור ולהריץ מחדש בלחיצה אחת.

| דרישת המטלה | איפה ממומשת |
|---|---|
| סינון לפי 4 קריטריונים: סוג גוף (עמותה, רשות מקומית, אגודה, מוסד תרבות), תחום (תרבות, ספורט, מוזיאונים, ספריות), סטטוס (הוגשה, בבדיקה, אושרה, נדחתה), שנה (2023-2025) | `GET /api/support-requests`, רכיב `filter-form` |
| שאילתה בשפה חופשית -> פרמטרי חיפוש -> תוצאות | `POST /api/search/natural`, `KeywordQueryParser` + `LlmQueryParser` (אופציונלי), רכיב `free-text-query` (פילטרים שזוהו כ-chips + תג ספק) |
| תוצאות בטבלה ברורה | `results-table` (טבלת Angular Material, תוויות בעברית, סכומים ב-₪, עימוד בצד השרת) |
| שאילתות שמורות | טבלת `SavedQueries`, `/api/saved-queries` (רשימה / שמירה / מחיקה), פאנל `saved-queries` |
| נתוני דמה | `server/SupportRequests.Api/Data/DbSeeder.cs` |
| REST API בשכבות + טיפול בשגיאות | Controllers -> Services -> Data, `IExceptionHandler` גלובלי עם ProblemDetails |
| מסד נתונים עם שתי טבלאות | `SupportRequests` ו-`SavedQueries` (SQLite + EF Core) |
| לקוח: טופס סינון, תיבת טקסט חופשי, טבלת תוצאות, שאילתות שמורות | `search-page` עם `filter-form`, `free-text-query`, `results-table`, `saved-queries` |

## הטכנולוגיות שנבחרו

| שכבה | טכנולוגיה | למה |
|---|---|---|
| API | .NET 8 (LTS), ASP.NET Core Web API (controllers) | הפרדה נקייה Controllers -> Services -> Data, DI מובנה, ProblemDetails ו-Swagger |
| נתונים | EF Core 8.0.34 + SQLite | ללא התקנה, מסד בקובץ יחיד; שאילתות LINQ עם הקרנה ישירה ל-DTO |
| תיעוד API | Swashbuckle 6.4 (Swagger UI) | אפשר לנסות כל endpoint מהדפדפן |
| לקוח | Angular 20.3 (standalone components, signals) + Angular Material 20.2 | טפסים ריאקטיביים עם טיפוסים; Material נותן טבלה, paginator, select, chips, dialog ותמיכת RTL מובנית |
| AI (אופציונלי) | Anthropic C# SDK הרשמי, Claude עם פלט JSON מובנה | מחלץ פילטרים מטקסט חופשי; מאומת בשרת, עם נפילה חזרה ל-parser של מילות המפתח |
| בדיקות שרת | xUnit 2.5 + `WebApplicationFactory` | בדיקות parser, מטמון ובחירת ספק, ובדיקות API מקצה לקצה מול SQLite אמיתי |
| בדיקות לקוח | Karma + Jasmine (ברירת המחדל של Angular CLI) | בדיקות יחידה ל-API service, ל-error interceptor ולרכיב הטקסט החופשי |

המרת הטקסט החופשי נעשית בידי **שני ספקים** מאחורי הממשק `INaturalLanguageQueryParser`, הנבחרים בקונפיגורציה: **keyword parser** (לא מקוון, דטרמיניסטי) ו-**LLM parser** (Claude) שנופל חזרה ל-keyword parser בכל כשל. **הפרויקט רץ במלואו ללא מפתח API**: בלי `ANTHROPIC_API_KEY` הוא משתמש אוטומטית ב-keyword parser. הפעלת ה-AI היא אופציונלית (ראו [שאילתה בשפה חופשית](#שאילתה-בשפה-חופשית)).

## דרישות מקדימות

- **.NET 8 SDK**: הקובץ `server/global.json` מצמיד את `8.0.302` עם `rollForward: latestFeature`, כך שכל גרסת 8.0.3xx ואילך מתאימה.
- **Node.js** בגרסה `^20.19`, `^22.12` או `>=24` (נדרש ל-Angular 20), ובנוסף **npm**.
- Google Chrome, רק לבדיקות היחידה של הלקוח (Karma).

## הוראות התקנה והרצה מקומית

אפשר להריץ הכול בפחות מ-5 דקות, **ללא מפתח API וללא רשת** (פרט להתקנת החבילות).

**1. שרת ה-API** (טרמינל 1):
```bash
cd server
dotnet run --project SupportRequests.Api
```
- מאזין ב-**http://localhost:5080** (סביבת Development מתוך `launchSettings.json`).
- Swagger UI: http://localhost:5080/swagger
- קובץ ה-SQLite `supportrequests.db` נוצר ומאוכלס אוטומטית בהפעלה הראשונה של ה-API.

**2. הלקוח** (טרמינל 2):
```bash
cd client
npm install
npm start
```
- פתחו את **http://localhost:4200**. שרת הפיתוח מעביר את `/api` אל `http://localhost:5080` (`client/proxy.conf.json`), לכן יש להפעיל קודם את ה-API.
- אם פורט 4200 תפוס, הריצו `npm start -- --port 4300` ופתחו את http://localhost:4300 (ה-proxy עובד בכל פורט).

**3. בדיקות** (ללא מפתח API וללא רשת)
```bash
cd server && dotnet test                  # xUnit: parsers, מטמון, seed ובדיקות API
cd client && npm test -- --watch=false    # Karma/Jasmine
```
- שרת: 115 עברו + 3 בדיקות live מדולגות כברירת מחדל (118 בסך הכול). בדיקות ה-LLM משתמשות ב-`IClaudeJsonClient` מזויף, ולכן לא פונות לרשת.
- לקוח: 12 specs.
- **בדיקות live אופציונליות** (`LiveLlmTests`, קריאה אמיתית ל-Anthropic, מתוך `server/`):
  ```bash
  RUN_LIVE_LLM_TESTS=1 ANTHROPIC_API_KEY=<key> dotnet test --filter LiveLlmTests
  ```
  ```powershell
  $env:RUN_LIVE_LLM_TESTS='1'; $env:ANTHROPIC_API_KEY='<key>'; dotnet test --filter LiveLlmTests
  ```

## נתוני דמה (Seed)

- **סקריפט ה-Seed:** `server/SupportRequests.Api/Data/DbSeeder.cs`. זהו מקור ה-Seed היחיד (אין קובץ `.sql` נפרד).
- **תוכן:** 180 בקשות תמיכה בשנים 2023-2025. הנתונים כוללים את כל 64 הצירופים של סוג גוף x תחום x סטטוס, ובנוסף שורות אקראיות שתמהיל הסטטוסים בהן תלוי בשנה. שמות הארגונים הם שמות עבריים ריאליסטיים, ומספרי הבקשות בפורמט `TR-{year}-{seq}`. נוצרות גם 3 שאילתות שמורות לדוגמה.
- **דטרמיניסטי ואידמפוטנטי:** מחולל האקראיות משתמש ב-seed קבוע (`new Random(2025)`), ולכן כל הרצה מייצרת אותם נתונים. כל טבלה מאוכלסת רק כשהיא ריקה.
- **סכמה:** נוצרת בעליית השרת באמצעות `Database.EnsureCreated()`. ב-POC הזה אין migrations.
- **איפוס:** עצרו את ה-API, מחקו את `supportrequests.db` (וגם `-wal` / `-shm` אם קיימים) מהתיקייה `server/SupportRequests.Api/`, והפעילו שוב. מחרוזת החיבור היא `Data Source=supportrequests.db` ב-`appsettings.json`.

## מבנה הפרויקט וארכיטקטורה

```
.claude/                  סוכנים (agents) ו-skills של Claude Code ששימשו לבניית הפרויקט
docs/                     PLAN.md (תוכנית), API.md (חוזה ה-API - מקור האמת היחיד)
server/
  SupportRequests.sln
  SupportRequests.Api/
    Controllers/          שכבת HTTP דקה, ללא לוגיקה
    Services/             לוגיקה עסקית מאחורי ממשקים (ISupportRequestService, ISavedQueryService,
                          INaturalSearchService, ILookupService)
                          CachedSupportRequestService (decorator של מטמון תוצאות חיפוש)
      NaturalLanguage/    INaturalLanguageQueryParser, KeywordQueryParser, LlmQueryParser, CachingQueryParser,
                          IClaudeJsonClient + AnthropicClaudeJsonClient (המחלקה היחידה שמשתמשת ב-SDK),
                          LlmOptions, רישום הספקים
    Data/                 AppDbContext, הגדרות entities, DbSeeder (סקריפט ה-Seed)
    Domain/               entities ו-enums
    Contracts/            DTOs של בקשה/תשובה (records) והקרנות entity -> DTO
    Infrastructure/       exception handler גלובלי, תוויות enum בעברית, enum binder קפדני, עזרי ולידציה
  SupportRequests.Tests/  בדיקות xUnit
client/src/app/
  core/                   models (מראות TS של ה-DTOs), API services, error interceptor, pipes, utils
  features/search/        search-page (container) + filter-form, free-text-query, results-table,
                          saved-queries (presentational)
```

- **שכבות בשרת:** Controllers -> Services -> Data (`DbContext` של EF Core; אין שכבת repository נוספת). ה-Controllers רק קושרים קלט ומחזירים תוצאה. ה-Services מחזיקים את הלוגיקה ומוזרקים דרך ממשקים. השאילתות משתמשות ב-`AsNoTracking` ומקרינות ישירות ל-DTOs.
- **שגיאות:** `IExceptionHandler` גלובלי אחד ממפה `NotFoundException` -> 404, `ConflictException` (כולל הפרת unique index) -> 409 וכל דבר בלתי צפוי -> 500. כל תשובה היא ProblemDetails לפי RFC 7807. ולידציית מודל מחזירה 400 `ValidationProblemDetails`. ה-enums עוברים כשמות באנגלית, וערכים לא מוכרים נדחים עם 400.
- **לקוח:** `search-page` הוא הרכיב היחיד עם מצב (container). הוא מחזיק את המצב ב-signals וקורא ל-API services. רכיבי הבן מקבלים inputs ופולטים outputs בלבד. HTTP interceptor פונקציונלי מציג כל שגיאת API ב-snackbar בעברית. התוויות בעברית לערכי ה-enum תמיד מגיעות מ-`GET /api/lookups`, ולא ממחרוזות שנכתבו בקוד.

## סקירת ה-API

החוזה המלא (DTOs, ולידציה, מיון, פורמט שגיאות): [`docs/API.md`](docs/API.md).

| שיטה | נתיב | מטרה |
|---|---|---|
| GET | `/api/lookups` | אפשרויות enum עם תוויות בעברית + שנים נתמכות |
| GET | `/api/support-requests?applicantType&field&status&year&page&pageSize` | חיפוש מסונן עם עימוד (החדש ראשון; `pageSize` 1-100, ברירת מחדל 20) |
| POST | `/api/search/natural` `{ text, pageSize? }` | טקסט חופשי -> פילטרים + העמוד הראשון של התוצאות |
| GET | `/api/saved-queries` | רשימת שאילתות שמורות (החדשה ראשונה) |
| POST | `/api/saved-queries` `{ name, filters, freeText? }` | שמירת הפילטרים הנוכחיים (שם ייחודי, 409 בכפילות) |
| DELETE | `/api/saved-queries/{id}` | מחיקה (204, או 404 אם לא קיימת) |

להרצת שאילתה שמורה אין endpoint ייעודי. הלקוח טוען את הפילטרים השמורים לטופס וקורא ל-`GET /api/support-requests`.

## שאילתה בשפה חופשית

שני ספקים נמצאים מאחורי `INaturalLanguageQueryParser`, והבחירה נעשית ב-`NaturalLanguage:Provider`:

| ספק | מה הוא עושה | דורש |
|---|---|---|
| `Keyword` | parser מילון לא מקוון משלנו. דטרמיניסטי. | כלום |
| `Llm` (ההגדרה כברירת מחדל) | Claude מחלץ את הפילטרים כ-JSON מובנה, השרת מאמת, וכל כשל נופל חזרה ל-`Keyword`. | `ANTHROPIC_API_KEY` |

ברירת המחדל ב-`appsettings.json` היא `Llm`, אבל **בלי מפתח API האפליקציה כותבת warning אחד בעליית השרת ומשתמשת ב-keyword parser**, כך שהכול רץ ללא חיבור וללא הגדרות. שדה התשובה `provider` (`"keyword"` או `"llm"`) מציין מי ענה, וה-UI מציג אותו כתג ליד ה-chips שזוהו: "נותח באמצעות AI" או "זוהה לפי מילות מפתח". אחרי כשל של ה-LLM מוצג התג של מילות המפתח, כי ה-keyword parser הוא שהפיק את התשובה.

### אופציונלי: הפעלת ה-AI parser

לא נדרש להרצה או לבדיקה של הפרויקט. הגדירו את המפתח בטרמינל שמפעיל את ה-API, והפעילו מחדש.

```bash
# bash
export ANTHROPIC_API_KEY=<your key>
cd server && dotnet run --project SupportRequests.Api
```
```powershell
# PowerShell
$env:ANTHROPIC_API_KEY = '<your key>'
cd server; dotnet run --project SupportRequests.Api
```

- **כפיית מצב keyword** גם כשיש מפתח: הגדירו את משתנה הסביבה `NaturalLanguage__Provider=Keyword` (ב-PowerShell: `$env:NaturalLanguage__Provider='Keyword'`) או שנו את `NaturalLanguage:Provider` ב-`appsettings.json`.
- **מודל:** `NaturalLanguage:Llm:Model`, ברירת מחדל `claude-opus-5-5`. מודל זול יותר כמו `claude-haiku-5-5` מספיק למשימת החילוץ הזו.
- **פרטיות / עלות:** כשספק ה-AI פעיל, נשלח ל-API של Anthropic טקסט השאלה של המשתמש (ושום דבר אחר). שאלה אחת היא כמה מאות tokens, ושאלות חוזרות מוגשות מהמטמון (`CacheMinutes`). טקסט השאלה ופלט המודל הגולמי אינם נרשמים בלוג.

### מגבלות ידועות

| | Keyword parser | LLM parser |
|---|---|---|
| שלילה ("שלא אושרו") | לא מובנת; המילה "אושרו" עדיין מתאימה ל-Approved | מחזיר null לאותו פילטר |
| כמה ערכים של פילטר אחד ("ספורט ותרבות") | הערך הראשון גובר | מחזיר null לאותו פילטר |
| מילים מחוץ למילון | מתעלם מהן | מובנות לפי משמעות (נרדפות, ניסוח אחר) |

### איך ה-parser של הטקסט החופשי עובד

- **זו מחלקה שלנו, לא ספרייה.** הקובץ `KeywordQueryParser.cs` (ב-`server/SupportRequests.Api/Services/NaturalLanguage/`) מכיל רשימות מילים שנכתבו ביד וממפות מילים בעברית לערכי enum.
- **סדר ההתאמה:** קודם ביטויים של כמה מילים ("מוסדות תרבות"), אחר כך מילים בודדות. תחיליות של אות אחת בעברית (ה ו ב ל מ ש כ, עד 3) מוסרות כשהשארית היא מילת מפתח מוכרת. שנים נלקחות מ-regex או מהמילים היחסיות המפורטות בהמשך.
- **נתיב ה-LLM:** המודל מקבל system prompt עם הערכים המותרים ותאריך היום, ואת השאלה כנתונים. התשובה חייבת להתאים ל-JSON schema (ארבעה שדות nullable). אחר כך השרת בודק שוב ולא סומך על דבר: ערכי enum חייבים להיות שמות מוגדרים, השנה חייבת להיות 2023-2025, וערך לא תקין אחד פוסל את כל התשובה. סירובים, timeouts (`TimeoutSeconds`, ברירת מחדל 10), שגיאות HTTP ו-JSON פגום נופלים כולם חזרה ל-keyword parser. רק תשובות LLM מוצלחות נשמרות במטמון (`CacheMinutes`, ברירת מחדל 60), ולכן כשל ינוסה שוב בפעם הבאה.
- **הוספת מילים:** הוסיפו את המילה למילון `Words` (או ביטוי ל-`Phrases`) ב-`KeywordQueryParser.cs` ומקרה בדיקה ב-`KeywordQueryParserTests.cs`. עבור נתיב ה-LLM, ערכו את רשימות הנרדפות ב-`LlmQueryParser.cs`.

### דוגמאות ל-keyword parser

דוגמאות המכוסות ב-`server/SupportRequests.Tests/KeywordQueryParserTests.cs`:

| שאלה | פילטרים שזוהו |
|---|---|
| הצג בקשות שאושרו לעמותות בספורט ב-2025 | NonProfit, Sport, Approved, 2025 |
| בקשות של מוסדות תרבות שנדחו ב-2023 | CulturalInstitution, Rejected, 2023 |
| ספריות בבדיקה | Libraries, InReview |
| רשויות מקומיות מוזיאונים 2024 | LocalAuthority, Museums, 2024 |
| אגודות ספורט שנדחו 2024 | Association, Sport, Rejected, 2024 |
| בקשות דחויות של עיריית חיפה | LocalAuthority, Rejected |
| מוזיאונים שנדחו בשנה שעברה | Museums, Rejected, השנה הקודמת |

**מה ה-keyword parser מזהה**
- מילות מפתח בעברית וצורותיהן הנפוצות לכל סוג גוף, תחום וסטטוס (למשל עמותות, עירייה, מועצה, אושרו, מאושרות, נדחו, דחויות, בטיפול).
- ביטויים של כמה מילים מותאמים לפני מילים בודדות, ולכן "מוסדות תרבות" משמעותו סוג הגוף CulturalInstitution ולא התחום Culture.
- תחיליות של אות אחת בעברית (ה ו ב ל מ ש כ) מוסרות כשהשארית היא מילת מפתח מוכרת: "לעמותות", "בספורט", "שאושרו".
- שנים: `20xx` מפורש (רק 2023-2025 נחשב) או מילים יחסיות: "השנה", "שנה שעברה" / "אשתקד".
- מילים שאינן מתאימות לשום דבר מתעלמים מהן, ולכן זיהוי חלקי הוא דבר רגיל.

**כשלא זוהה דבר** (למשל "שלום"), ה-API מחזיר `recognized: false` ואינו מריץ חיפוש. ה-UI שומר את הטופס והתוצאות הנוכחיים ומציג רמז: "לא זוהו פרמטרי חיפוש בשאלה. נסו לציין סוג גוף, תחום, סטטוס או שנה."

**כשזוהה משהו**, הערכים שנותחו ממלאים את טופס הסינון ומופיעים כ-chips ("הובן כ:") עם תג הספק. המשתמש יכול לדייק אותם ולחפש שוב.

`NaturalLanguageServiceCollectionExtensions.AddNaturalLanguageParser` קורא את `NaturalLanguage:Provider` (ללא רגישות לאותיות) ורושם את המימוש המתאים. ערך לא מוכר או חסר עוצר את ה-API בעלייה עם שגיאה ברורה.

## קונפיגורציה

מוגדרת ב-`server/SupportRequests.Api/appsettings.json`; אפשר לדרוס כל מפתח באמצעות משתנה סביבה (`:` הופך ל-`__`).

| מפתח | ברירת מחדל | משמעות |
|---|---|---|
| `ConnectionStrings:Default` | `Data Source=supportrequests.db` | קובץ SQLite |
| `NaturalLanguage:Provider` | `Llm` | `Keyword` או `Llm` (`Llm` בלי מפתח משתמש ב-keyword) |
| `NaturalLanguage:Llm:Model` | `claude-opus-5-5` | מזהה מודל Claude |
| `NaturalLanguage:Llm:TimeoutSeconds` | `10` | תקציב זמן לניתוח AI אחד, ואז נפילה חזרה |
| `NaturalLanguage:Llm:CacheMinutes` | `60` | כמה זמן ניתוח AI מוצלח נשמר במטמון |
| `Caching:SearchTtlSeconds` | `60` | TTL של מטמון תוצאות החיפוש; `0` מכבה אותו |
| `ANTHROPIC_API_KEY` (משתנה סביבה בלבד) | לא מוגדר | מפעיל את ה-AI parser; לעולם לא בקובץ שנכנס ל-git |

## תשובות לשאלות ההבנה

**1. כיצד היית מונע הרצה חוזרת מיותרת של אותן שאילתות מול מסד הנתונים?**
ממומש: `CachedSupportRequestService` הוא decorator עם מטמון בזיכרון, שמפתחו הוא הפילטרים + `page` + `pageSize`, עם TTL קצר (`Caching:SearchTtlSeconds`, ברירת מחדל 60; `0` מכבה אותו). אין צורך בביטול תוקף (invalidation) כי ה-API לעולם לא כותב בקשות תמיכה; גם תוצאות ניתוח ה-LLM נשמרות במטמון, והלקוח טוען את ה-lookups פעם אחת (`shareReplay`). עם כמה מופעים הייתי עובר למטמון מבוזר (Redis), מוסיף כותרות `ETag`/`Cache-Control` ומבטל תוקף בעת כתיבות, כשיהיו.

**2. כיצד היית מאפשר החלפה קלה בין ספקי AI שונים בעתיד (למשל מעבר מ-Mock או ספק אחד לאחר)?**
כבר בנוי: `NaturalSearchService` תלוי רק ב-`INaturalLanguageQueryParser`, ו-`AddNaturalLanguageParser` בוחר מימוש לפי `NaturalLanguage:Provider` (`Keyword` או `Llm`). כל כשל של ה-LLM או פלט לא תקין נופל חזרה ל-parser של מילות המפתח. הוספת ספק (`MockQueryParser` או ספק אחר) היא מחלקה אחת ו-`case` אחד, ורק הקוד הייחודי ל-Anthropic (`AnthropicClaudeJsonClient`) יוחלף. מפתח ה-API מגיע ממשתנה סביבה (או מ-user-secrets, לאחר `dotnet user-secrets init`) ואינו נרשם בלוג או מוחזר.

**3. אילו התאמות נדרשות כדי להתמודד עם כמות גדולה של רשומות תמיכה בטבלה (ביצועים ו-UX)?**
כבר קיים: עימוד בצד השרת, אינדקס על כל עמודת סינון ועל `(Year, Status)`, `AsNoTracking` והקרנה ל-DTO. עם נפח גדול בהרבה הייתי מוסיף אינדקס מורכב התואם לסדר המיון (`SubmittedAt DESC, Id`), עימוד keyset (cursor) לעמודים עמוקים, מטמון או הערכה של `COUNT(*)`, ומעבר מ-SQLite ל-SQL Server או PostgreSQL. בלקוח: מיון בצד השרת, debounce לשינויי סינון, גלילה וירטואלית או "טען עוד" במקום עמודים גדולים מאוד, וייצוא CSV לצרכים מרוכזים.

## הנחות ומה שמחוץ לתחום

- אין אימות והרשאות, ויש משרד אחד (ללא multi-tenant), כפי שהמטלה מאפשרת.
- אין מנוע metadata דינמי: ה-enums והשנים הנתמכות (2023-2025) קבועים בקוד ונחשפים דרך `/api/lookups`.
- ספק ה-AI אופציונלי וכבוי אלא אם `ANTHROPIC_API_KEY` מוגדר. רק Anthropic Claude ממומש; ספקים אחרים הם מחלקה נוספת (ראו תשובה 2).
- מטמון תוצאות החיפוש הוא בזיכרון ולכל מופע בנפרד (ללא Redis). הוא בטוח רק מפני שה-API לעולם לא כותב בקשות תמיכה.
- אין migrations, Docker או CI. CORS מופעל עבור `http://localhost:4200` בסביבת Development בלבד, כי הלקוח עובר בדרך כלל דרך ה-proxy של שרת הפיתוח.
- שאילתות שמורות מאחסנות את ארבעת הפילטרים ואת השאלה המקורית (להצגה בלבד, לא מנותחת שוב). שמות שאילתות שמורות חייבים להיות ייחודיים.

## על התיקייה `.claude/`

התיקייה `.claude/` מכילה את ה-**agents** של Claude Code (architect, backend-dotnet, frontend-angular, database-sqlite, git-publisher) ואת ה-**skills** (מוסכמות API, Angular, SQLite/EF Core, NL parser ו-git) ששימשו לתכנון ולבנייה של הפרויקט.
