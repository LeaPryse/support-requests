<div dir="rtl">

# מערכת תמיכות - מינהל התרבות והספורט (POC)

מבחן מעשי רמה ג' - הוכחת היתכנות (POC) קטנה מסוג full-stack לחיפוש בקשות תמיכה. אפשר לסנן בקשות לפי סוג גוף, תחום תמיכה, סטטוס ושנה, או להקליד שאלה בשפה חופשית בעברית (למשל "הצג בקשות שאושרו לעמותות בספורט ב-2025") שהופכת לאותם פילטרים. התוצאות מוצגות בטבלה עברית (RTL) עם עימוד, ואת החיפושים השכיחים אפשר לשמור ולהריץ מחדש בלחיצה אחת.

| דרישת המטלה | איפה ממומשת |
|---|---|
| סינון לפי 4 קריטריונים: סוג גוף (עמותה, רשות מקומית, אגודה, מוסד תרבות), תחום (תרבות, ספורט, מוזיאונים, ספריות), סטטוס (הוגשה, בבדיקה, אושרה, נדחתה), שנה (2023-2025) | נקודת קצה `GET /api/support-requests` ורכיב `filter-form` |
| שאילתה בשפה חופשית ← פרמטרי חיפוש ← תוצאות | נקודת קצה `POST /api/search/natural`<br>פענוח השאלה: `KeywordQueryParser` (ברירת מחדל) או `LlmQueryParser` (אופציונלי)<br>רכיב `free-text-query`: הפילטרים שזוהו מוצגים כ-chips ולצידם תג ספק |
| תוצאות בטבלה ברורה | רכיב `results-table`: טבלת Angular Material עם תוויות בעברית, סכומים ב-₪ ועימוד בצד השרת |
| שאילתות שמורות | הטבלה `SavedQueries`<br>נקודות קצה: `GET`, `POST` ו-`DELETE` בנתיב `api/saved-queries`<br>פאנל `saved-queries` בלקוח |
| נתוני דמה | הקובץ `server/SupportRequests.Api/Data/DbSeeder.cs` |
| REST API בשכבות וטיפול בשגיאות | שכבות `Controllers → Services → Data` ו-`IExceptionHandler` גלובלי שמחזיר ProblemDetails |
| מסד נתונים עם שתי טבלאות | הטבלאות `SupportRequests` ו-`SavedQueries` ב-SQLite עם EF Core |
| לקוח: טופס סינון, תיבת טקסט חופשי, טבלת תוצאות, שאילתות שמורות | רכיב `search-page`, שמכיל את הרכיבים הבאים:<br>`filter-form`<br>`free-text-query`<br>`results-table`<br>`saved-queries` |

## הטכנולוגיות שנבחרו

| שכבה | טכנולוגיה | למה |
|---|---|---|
| API | ASP.NET Core 8 (גרסת LTS) עם controllers | הפרדה נקייה לשכבות, DI מובנה, ProblemDetails ו-Swagger |
| נתונים | EF Core 8.0.34 עם SQLite | ללא התקנה, מסד בקובץ יחיד; שאילתות LINQ עם הקרנה ישירה ל-DTO |
| תיעוד API | Swashbuckle 6.4 עם Swagger UI | אפשר לנסות כל endpoint מהדפדפן |
| לקוח | Angular 20.3 ו-Angular Material 20.2, עם standalone components ו-signals | טפסים ריאקטיביים עם טיפוסים; Material נותן טבלה, paginator, select, chips, dialog ותמיכת RTL מובנית |
| AI (אופציונלי) | Anthropic C# SDK הרשמי, Claude עם פלט JSON מובנה | מחלץ פילטרים מטקסט חופשי; מאומת בשרת, עם נפילה חזרה ל-parser של מילות המפתח |
| בדיקות שרת | xUnit 2.5 עם `WebApplicationFactory` | בדיקות parser, מטמון ובחירת ספק, ובדיקות API מקצה לקצה מול SQLite אמיתי |
| בדיקות לקוח | Karma ו-Jasmine, ברירת המחדל של Angular CLI | בדיקות יחידה ל-API service, ל-error interceptor ולרכיב הטקסט החופשי |

המרת הטקסט החופשי נעשית בידי **שני ספקים** מאחורי הממשק `INaturalLanguageQueryParser`, הנבחרים בקונפיגורציה: **keyword parser** (לא מקוון, דטרמיניסטי) ו-**LLM parser** (Claude) שנופל חזרה ל-keyword parser בכל כשל. **הפרויקט רץ במלואו ללא מפתח API**: בלי `ANTHROPIC_API_KEY` הוא משתמש אוטומטית ב-keyword parser. הפעלת ה-AI היא אופציונלית (ראו [שאילתה בשפה חופשית](#שאילתה-בשפה-חופשית)).

## דרישות מקדימות

- **שרת:** &lrm;.NET 8 SDK. הקובץ `server/global.json` מצמיד את `8.0.302` עם `rollForward: latestFeature`, כך שכל גרסת 8.0.3xx ואילך מתאימה.
- **לקוח:** Node.js בגרסה 20.19 ומעלה, או 22.12 ומעלה, או 24 ומעלה (נדרש ל-Angular 20), ובנוסף npm.
- **בדיקות לקוח:** דפדפן Google Chrome, עבור Karma בלבד.

## הוראות התקנה והרצה מקומית

אפשר להריץ הכול בפחות מ-5 דקות, **ללא מפתח API וללא רשת** (פרט להתקנת החבילות).

**1. שרת ה-API** (טרמינל 1):

<div dir="ltr">

```bash
cd server
dotnet run --project SupportRequests.Api
```

</div>

- מאזין ב-**http://localhost:5080** (סביבת Development מתוך `launchSettings.json`).
- Swagger UI: http://localhost:5080/swagger
- קובץ ה-SQLite `supportrequests.db` נוצר ומאוכלס אוטומטית בהפעלה הראשונה של ה-API.

**2. הלקוח** (טרמינל 2):

<div dir="ltr">

```bash
cd client
npm install
npm start
```

</div>

- פתחו את **http://localhost:4200**. שרת הפיתוח מעביר את כל הקריאות שמתחילות ב-&lrm;`/api` אל `http://localhost:5080` (`client/proxy.conf.json`), לכן יש להפעיל קודם את ה-API.
- אם פורט 4200 תפוס, הריצו `npm start -- --port 4300` ופתחו את http://localhost:4300 (ה-proxy עובד בכל פורט).

**3. בדיקות** (ללא מפתח API וללא רשת)

<div dir="ltr">

```bash
cd server && dotnet test                  # xUnit: parsers, caching, seed and API tests
cd client && npm test -- --watch=false    # Karma/Jasmine
```

</div>

- שרת: 134 עברו + 3 בדיקות live מדולגות כברירת מחדל (137 בסך הכול). בדיקות ה-LLM משתמשות ב-`IClaudeJsonClient` מזויף, ולכן לא פונות לרשת.
- לקוח: 12 specs.

**בדיקות live אופציונליות** (`LiveLlmTests`, קריאה אמיתית ל-Anthropic, מתוך התיקייה `server`):

<div dir="ltr">

```bash
RUN_LIVE_LLM_TESTS=1 ANTHROPIC_API_KEY=<key> dotnet test --filter LiveLlmTests
```

```powershell
$env:RUN_LIVE_LLM_TESTS='1'; $env:ANTHROPIC_API_KEY='<key>'; dotnet test --filter LiveLlmTests
```

</div>

## נתוני דמה (Seed)

- **סקריפט ה-Seed:** `server/SupportRequests.Api/Data/DbSeeder.cs`. זהו מקור ה-Seed היחיד (אין קובץ SQL נפרד).
- **תוכן:** 180 בקשות תמיכה בשנים 2023-2025. הנתונים כוללים את כל 64 הצירופים של סוג גוף, תחום וסטטוס, ובנוסף שורות אקראיות שתמהיל הסטטוסים בהן תלוי בשנה. שמות הארגונים הם שמות עבריים ריאליסטיים, ומספרי הבקשות בפורמט `TR-{year}-{seq}`. נוצרות גם 3 שאילתות שמורות לדוגמה.
- **דטרמיניסטי ואידמפוטנטי:** מחולל האקראיות משתמש ב-seed קבוע (`new Random(2025)`), ולכן כל הרצה מייצרת אותם נתונים. כל טבלה מאוכלסת רק כשהיא ריקה.
- **סכמה:** נוצרת בעליית השרת באמצעות `Database.EnsureCreated()`. ב-POC הזה אין migrations.
- **איפוס:** עצרו את ה-API, מחקו את `supportrequests.db` (וגם את קובצי ה-wal וה-shm שלידו, אם קיימים) מהתיקייה `server/SupportRequests.Api`, והפעילו שוב. מחרוזת החיבור היא `Data Source=supportrequests.db` ב-`appsettings.json`.

## מבנה הפרויקט וארכיטקטורה

<div dir="ltr">

```
server/
  SupportRequests.sln
  SupportRequests.Api/
    Controllers/
    Services/
      NaturalLanguage/
    Keywords/
    Data/
    Domain/
    Contracts/
    Infrastructure/
  SupportRequests.Tests/
client/src/app/
  core/
  features/search/
```

</div>

| תיקייה | תפקיד |
|---|---|
| `Controllers` | שכבת HTTP דקה, ללא לוגיקה |
| `Services` | הלוגיקה העסקית מאחורי ממשקים: `ISupportRequestService`, `ISavedQueryService`, `INaturalSearchService` ו-`ILookupService`. כולל את `CachedSupportRequestService`, decorator של מטמון תוצאות החיפוש |
| `Services/NaturalLanguage` | `INaturalLanguageQueryParser`, `KeywordQueryParser`, `LlmQueryParser` ו-`CachingQueryParser`, וכן `IClaudeJsonClient` עם `AnthropicClaudeJsonClient` (המחלקה היחידה שמשתמשת ב-SDK) ורישום הספקים |
| `Keywords` | הקובץ `keywords.he.json`: מילון המילים בעברית, קובץ נתונים הניתן לעריכה |
| `Data` | `AppDbContext`, הגדרות ה-entities ו-`DbSeeder` (סקריפט ה-Seed) |
| `Domain` | ה-entities וה-enums |
| `Contracts` | DTOs של בקשה ותשובה (records) והקרנות מ-entity ל-DTO |
| `Infrastructure` | exception handler גלובלי, תוויות enum בעברית, enum binder קפדני ועזרי ולידציה |
| `SupportRequests.Tests` | בדיקות xUnit |
| `client/src/app/core` | models (מראות TypeScript של ה-DTOs), API services, error interceptor, pipes ו-utils |
| `client/src/app/features/search` | הרכיב `search-page` (container), ותחתיו `filter-form`, `free-text-query`, `results-table` ו-`saved-queries` (רכיבי תצוגה) |

- **שכבות בשרת:** `Controllers → Services → Data`, כאשר שכבת הנתונים היא `DbContext` של EF Core (אין שכבת repository נוספת). ה-Controllers רק קושרים קלט ומחזירים תוצאה. ה-Services מחזיקים את הלוגיקה ומוזרקים דרך ממשקים. השאילתות משתמשות ב-`AsNoTracking` ומקרינות ישירות ל-DTOs.
- **שגיאות:** `IExceptionHandler` גלובלי אחד ממפה את `NotFoundException` ל-404, את `ConflictException` (כולל הפרת unique index) ל-409, וכל דבר בלתי צפוי ל-500. כל תשובה היא ProblemDetails לפי RFC 7807. ולידציית מודל מחזירה 400 `ValidationProblemDetails`. ה-enums עוברים כשמות באנגלית, וערכים לא מוכרים נדחים עם 400.
- **לקוח:** `search-page` הוא הרכיב היחיד עם מצב (container). הוא מחזיק את המצב ב-signals וקורא ל-API services. רכיבי הבן מקבלים inputs ופולטים outputs בלבד. HTTP interceptor פונקציונלי מציג כל שגיאת API ב-snackbar בעברית. התוויות בעברית לערכי ה-enum תמיד מגיעות מ-`GET /api/lookups`, ולא ממחרוזות שנכתבו בקוד.

## סקירת ה-API

תיעוד אינטראקטיבי של כל ה-endpoints, כולל מבנה ה-DTOs והשגיאות, זמין ב-Swagger UI בכתובת http://localhost:5080/swagger כשה-API רץ. ה-DTOs עצמם נמצאים בתיקייה `server/SupportRequests.Api/Contracts`.

| נקודת קצה | מטרה |
|---|---|
| `GET /api/lookups` | אפשרויות ה-enum עם תוויות בעברית, ושנים נתמכות |
| `GET /api/support-requests` | חיפוש מסונן עם עימוד, החדש ראשון. פרמטרים: `applicantType`, `field`, `status`, `year`, `page` ו-`pageSize` (בין 1 ל-100, ברירת מחדל 20) |
| `POST /api/search/natural` | טקסט חופשי ← פילטרים והעמוד הראשון של התוצאות. גוף הבקשה: `text` ו-`pageSize` (אופציונלי) |
| `GET /api/saved-queries` | רשימת השאילתות השמורות, החדשה ראשונה |
| `POST /api/saved-queries` | שמירת הפילטרים הנוכחיים. גוף הבקשה: `name`, `filters` ו-`freeText` (אופציונלי). השם חייב להיות ייחודי, וכפילות מחזירה 409 |
| `DELETE /api/saved-queries/{id}` | מחיקה. מוחזר 204, או 404 אם השאילתה לא קיימת |

להרצת שאילתה שמורה אין endpoint ייעודי. הלקוח טוען את הפילטרים השמורים לטופס וקורא ל-`GET /api/support-requests` כדי לחפש.

## שאילתה בשפה חופשית

שני ספקים נמצאים מאחורי `INaturalLanguageQueryParser`, והבחירה נעשית ב-`NaturalLanguage:Provider`:

| ספק | מה הוא עושה | דורש |
|---|---|---|
| `Keyword` | מנתח מבוסס מילון, לא מקוון ומשלנו, דטרמיניסטי | כלום |
| `Llm`, ברירת המחדל | Claude מחלץ את הפילטרים כ-JSON מובנה, השרת מאמת, וכל כשל נופל חזרה לספק `Keyword` | משתנה הסביבה `ANTHROPIC_API_KEY` |

ברירת המחדל ב-`appsettings.json` היא `Llm`, אבל **בלי מפתח API האפליקציה כותבת warning אחד בעליית השרת ומשתמשת ב-keyword parser**, כך שהכול רץ ללא חיבור וללא הגדרות. שדה התשובה `provider` (הערכים `keyword` או `llm`) מציין מי ענה, וה-UI מציג אותו כתג ליד ה-chips שזוהו: "נותח באמצעות AI" או "זוהה לפי מילות מפתח". אחרי כשל של ה-LLM מוצג התג של מילות המפתח, כי ה-keyword parser הוא שהפיק את התשובה.

### אופציונלי: הפעלת ה-AI parser

לא נדרש להרצה או לבדיקה של הפרויקט. הגדירו את המפתח בטרמינל שמפעיל את ה-API, והפעילו מחדש.

<div dir="ltr">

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

</div>

- **כפיית מצב keyword** גם כשיש מפתח: הגדירו את משתנה הסביבה `NaturalLanguage__Provider=Keyword` (ב-PowerShell: `$env:NaturalLanguage__Provider='Keyword'`) או שנו את `NaturalLanguage:Provider` ב-`appsettings.json`.
- **מודל:** `NaturalLanguage:Llm:Model`, ברירת מחדל `claude-opus-5-5`. מודל זול יותר כמו `claude-haiku-5-5` מספיק למשימת החילוץ הזו.
- **פרטיות / עלות:** כשספק ה-AI פעיל, נשלח ל-API של Anthropic טקסט השאלה של המשתמש (ושום דבר אחר). שאלה אחת היא כמה מאות tokens, ושאלות חוזרות מוגשות מהמטמון (`CacheMinutes`). טקסט השאלה ופלט המודל הגולמי אינם נרשמים בלוג.

### מגבלות ידועות

| | Keyword parser | LLM parser |
|---|---|---|
| שלילה ("שלא אושרו") | לא מובנת: המילה "אושרו" עדיין מזוהה כסטטוס "אושרה" | מחזיר null לאותו פילטר |
| כמה ערכים של פילטר אחד ("ספורט ותרבות") | הערך הראשון גובר | מחזיר null לאותו פילטר |
| מילים מחוץ למילון | מתעלם מהן | מובנות לפי משמעות (נרדפות, ניסוח אחר) |

### איך ה-parser של הטקסט החופשי עובד

- **זו מחלקה שלנו, לא ספרייה.** `KeywordQueryParser.cs` (בתיקייה `server/SupportRequests.Api/Services/NaturalLanguage`) הוא האלגוריתם בלבד. המילון עצמו הוא קובץ נתונים, `server/SupportRequests.Api/Keywords/keywords.he.json`, שממפה מילים בעברית לערכי enum. הוא נטען ומאומת בעליית ה-API, ומשמש מקור אמת יחיד גם ל-keyword parser וגם לרשימות הנרדפות ב-prompt של ה-LLM.
- **סדר ההתאמה:** קודם ביטויים של כמה מילים ("מוסדות תרבות"), אחר כך מילים בודדות. תחיליות של אות אחת בעברית (ה ו ב ל מ ש כ, עד 3) מוסרות כשהשארית היא מילת מפתח מוכרת. שנים נלקחות מ-regex או מהמילים היחסיות המפורטות בהמשך.
- **נתיב ה-LLM:** המודל מקבל system prompt עם הערכים המותרים ותאריך היום, ואת השאלה כנתונים. התשובה חייבת להתאים ל-JSON schema (ארבעה שדות nullable). אחר כך השרת בודק שוב ולא סומך על דבר: ערכי enum חייבים להיות שמות מוגדרים, השנה חייבת להיות 2023-2025, וערך לא תקין אחד פוסל את כל התשובה. סירובים, timeouts (`TimeoutSeconds`, ברירת מחדל 10), שגיאות HTTP ו-JSON פגום נופלים כולם חזרה ל-keyword parser. רק תשובות LLM מוצלחות נשמרות במטמון (`CacheMinutes`, ברירת מחדל 60), ולכן כשל ינוסה שוב בפעם הבאה.
- **הוספת מילים (ללא שינוי קוד):** הוסיפו מחרוזת למערך המתאים ב-`keywords.he.json` (למשל המילה שגרירות תחת `applicantType.LocalAuthority`), או ביטוי של כמה מילים תחת `phrases`, והפעילו מחדש את ה-API (`dotnet run` מעתיק את הקובץ לתיקיית הפלט). מותר להוסיף הערות `//` ופסיק אחרון. שם enum שגוי (למשל `NonProfitt`), מילה ריקה, ערך enum בלי אף מילה, או מילה עם שתי משמעויות שונות (עמימות) עוצרים את העלייה עם הודעה ברורה שכוללת את נתיב הקובץ ואת מיקום הבעיה. אפשר להפנות לקובץ אחר עם `NaturalLanguage:KeywordsFile`. מומלץ להוסיף גם מקרה בדיקה ב-`KeywordQueryParserTests.cs`.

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

הפונקציה `NaturalLanguageServiceCollectionExtensions.AddNaturalLanguageParser` קוראת את `NaturalLanguage:Provider` (ללא רגישות לאותיות) ורושם את המימוש המתאים. ערך לא מוכר או חסר עוצר את ה-API בעלייה עם שגיאה ברורה.

## קונפיגורציה

מוגדרת ב-`server/SupportRequests.Api/appsettings.json`; אפשר לדרוס כל מפתח באמצעות משתנה סביבה (התו `:` מוחלף ב-`__`).

| מפתח | ברירת מחדל | משמעות |
|---|---|---|
| `ConnectionStrings:Default` | `Data Source=supportrequests.db` | קובץ SQLite |
| `NaturalLanguage:Provider` | `Llm` | `Keyword` או `Llm`. בלי מפתח, `Llm` משתמש במילות מפתח |
| `NaturalLanguage:KeywordsFile` | הקובץ שליד היישום: `Keywords/keywords.he.json` | אופציונלי: נתיב לקובץ מילון חלופי (מוחלט, או יחסי לתיקיית העבודה הנוכחית). קובץ חסר או לא תקין עוצר את העלייה |
| `NaturalLanguage:Llm:Model` | `claude-opus-5-5` | מזהה מודל Claude |
| `NaturalLanguage:Llm:TimeoutSeconds` | `10` | תקציב זמן לניתוח AI אחד, ואז נפילה חזרה |
| `NaturalLanguage:Llm:CacheMinutes` | `60` | כמה זמן ניתוח AI מוצלח נשמר במטמון |
| `Caching:SearchTtlSeconds` | `60` | משך החיים (TTL) של מטמון תוצאות החיפוש; הערך `0` מכבה אותו |
| `ANTHROPIC_API_KEY`, משתנה סביבה בלבד | לא מוגדר | מפעיל את ה-AI parser, ולעולם לא נשמר בקובץ שנכנס ל-git |

## תשובות לשאלות ההבנה

**1. כיצד היית מונע הרצה חוזרת מיותרת של אותן שאילתות מול מסד הנתונים?**
ממומש: `CachedSupportRequestService` הוא decorator עם מטמון בזיכרון, שמפתחו הוא הפילטרים + `page` + `pageSize`, עם TTL קצר (`Caching:SearchTtlSeconds`, ברירת מחדל 60; `0` מכבה אותו). אין צורך בביטול תוקף (invalidation) כי ה-API לעולם לא כותב בקשות תמיכה; גם תוצאות ניתוח ה-LLM נשמרות במטמון, והלקוח טוען את ה-lookups פעם אחת (`shareReplay`). עם כמה מופעים הייתי עובר למטמון מבוזר (Redis), מוסיף כותרות `ETag`/`Cache-Control` ומבטל תוקף בעת כתיבות, כשיהיו.

**2. כיצד היית מאפשר החלפה קלה בין ספקי AI שונים בעתיד (למשל מעבר מ-Mock או ספק אחד לאחר)?**
כבר בנוי: `NaturalSearchService` תלוי רק ב-`INaturalLanguageQueryParser`, ו-`AddNaturalLanguageParser` בוחר מימוש לפי `NaturalLanguage:Provider` (`Keyword` או `Llm`). כל כשל של ה-LLM או פלט לא תקין נופל חזרה ל-parser של מילות המפתח. הוספת ספק (`MockQueryParser` או ספק אחר) היא מחלקה אחת ו-`case` אחד, ורק הקוד הייחודי ל-Anthropic (`AnthropicClaudeJsonClient`) יוחלף. מפתח ה-API מגיע ממשתנה סביבה (או מ-user-secrets, לאחר `dotnet user-secrets init`) ואינו נרשם בלוג או מוחזר.

**3. אילו התאמות נדרשות כדי להתמודד עם כמות גדולה של רשומות תמיכה בטבלה (ביצועים ו-UX)?**
כבר קיים: עימוד בצד השרת, אינדקס על כל עמודת סינון ואינדקס משולב על `Year` ו-`Status`, `AsNoTracking` והקרנה ל-DTO. עם נפח גדול בהרבה הייתי מוסיף אינדקס מורכב התואם לסדר המיון (`SubmittedAt DESC, Id`), עימוד keyset (cursor) לעמודים עמוקים, מטמון או הערכה של `COUNT(*)`, ומעבר מ-SQLite ל-SQL Server או PostgreSQL. בלקוח: מיון בצד השרת, debounce לשינויי סינון, גלילה וירטואלית או "טען עוד" במקום עמודים גדולים מאוד, וייצוא CSV לצרכים מרוכזים.

## הנחות ומה שמחוץ לתחום

- אין אימות והרשאות, ויש משרד אחד (ללא multi-tenant), כפי שהמטלה מאפשרת.
- אין מנוע metadata דינמי: ה-enums והשנים הנתמכות (2023-2025) קבועים בקוד ונחשפים דרך `GET /api/lookups`.
- ספק ה-AI אופציונלי וכבוי אלא אם `ANTHROPIC_API_KEY` מוגדר. רק Anthropic Claude ממומש; ספקים אחרים הם מחלקה נוספת (ראו תשובה 2).
- מטמון תוצאות החיפוש הוא בזיכרון ולכל מופע בנפרד (ללא Redis). הוא בטוח רק מפני שה-API לעולם לא כותב בקשות תמיכה.
- אין migrations, Docker או CI. CORS מופעל עבור `http://localhost:4200` בסביבת Development בלבד, כי הלקוח עובר בדרך כלל דרך ה-proxy של שרת הפיתוח.
- שאילתות שמורות מאחסנות את ארבעת הפילטרים ואת השאלה המקורית (להצגה בלבד, לא מנותחת שוב). שמות שאילתות שמורות חייבים להיות ייחודיים.

</div>
