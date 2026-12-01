using Microsoft.EntityFrameworkCore;
using SupportRequests.Api.Domain;
using SupportRequests.Api.Infrastructure;

namespace SupportRequests.Api.Data;

/// <summary>
/// The project's single seed script. Runs at startup after the schema is created.
/// Idempotent (each table is seeded only when empty) and deterministic (fixed Random seed),
/// so deleting supportrequests.db and restarting always reproduces the same data.
/// </summary>
public static class DbSeeder
{
    public const int TargetSupportRequestCount = 180;
    public static readonly int[] Years = [.. SupportedYears.All];

    private const int RandomSeed = 2025;

    public static async Task SeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        if (!await db.SupportRequests.AnyAsync(ct))
        {
            db.SupportRequests.AddRange(BuildSupportRequests());
        }

        if (!await db.SavedQueries.AnyAsync(ct))
        {
            db.SavedQueries.AddRange(BuildSavedQueries());
        }

        await db.SaveChangesAsync(ct);
    }

    private static List<SupportRequest> BuildSupportRequests()
    {
        var rng = new Random(RandomSeed);
        var drafts = new List<SupportRequest>(TargetSupportRequestCount);

        // 1. Guarantee every ApplicantType x SupportField x RequestStatus combination (64 rows).
        foreach (var type in Enum.GetValues<ApplicantType>())
        foreach (var field in Enum.GetValues<SupportField>())
        foreach (var status in Enum.GetValues<RequestStatus>())
        {
            drafts.Add(CreateDraft(rng, type, field, status, Years[rng.Next(Years.Length)]));
        }

        // 2. Fill up with random rows; status distribution depends on the year
        //    (older years are mostly decided, the current year is mostly still open).
        var types = Enum.GetValues<ApplicantType>();
        var fields = Enum.GetValues<SupportField>();
        while (drafts.Count < TargetSupportRequestCount)
        {
            var year = Years[rng.Next(Years.Length)];
            drafts.Add(CreateDraft(
                rng,
                types[rng.Next(types.Length)],
                fields[rng.Next(fields.Length)],
                PickStatus(rng, year),
                year));
        }

        // 3. Insert chronologically and number per year: TR-{year}-{seq:0000}.
        var ordered = drafts
            .OrderBy(r => r.SubmittedAt)
            .ThenBy(r => r.OrganizationName, StringComparer.Ordinal)
            .ToList();
        foreach (var group in ordered.GroupBy(r => r.Year))
        {
            var seq = 1;
            foreach (var request in group)
            {
                request.RequestNumber = $"TR-{request.Year}-{seq++:0000}";
            }
        }

        return ordered;
    }

    private static SupportRequest CreateDraft(
        Random rng, ApplicantType type, SupportField field, RequestStatus status, int year)
    {
        var names = OrganizationNames[(type, field)];
        var descriptions = Descriptions[field];

        var requested = rng.Next(20, 501) * 1000m;
        decimal? approved = null;
        if (status == RequestStatus.Approved)
        {
            var ratio = 0.5 + rng.NextDouble() * 0.5; // 50%-100% of the requested amount
            approved = Math.Max(1000m, Math.Round(requested * (decimal)ratio / 1000m) * 1000m);
        }

        var daysInYear = DateTime.IsLeapYear(year) ? 366 : 365;

        return new SupportRequest
        {
            OrganizationName = names[rng.Next(names.Length)],
            ApplicantType = type,
            Field = field,
            Status = status,
            Year = year,
            RequestedAmount = requested,
            ApprovedAmount = approved,
            SubmittedAt = new DateOnly(year, 1, 1).AddDays(rng.Next(daysInYear)),
            Description = descriptions[rng.Next(descriptions.Length)],
        };
    }

    private static RequestStatus PickStatus(Random rng, int year)
    {
        // Weights in order: Submitted, InReview, Approved, Rejected.
        int[] weights = year switch
        {
            2023 => [2, 8, 55, 35],
            2024 => [5, 20, 45, 30],
            _ => [35, 35, 20, 10],
        };

        var roll = rng.Next(weights.Sum());
        for (var i = 0; i < weights.Length; i++)
        {
            if (roll < weights[i])
            {
                return (RequestStatus)i;
            }

            roll -= weights[i];
        }

        return RequestStatus.Submitted;
    }

    private static List<SavedQuery> BuildSavedQueries() =>
    [
        new SavedQuery
        {
            Name = "ספריות בבדיקה",
            Field = SupportField.Libraries,
            Status = RequestStatus.InReview,
            FreeText = null,
            CreatedAt = new DateTime(2026, 11, 1, 9, 0, 0, DateTimeKind.Utc),
        },
        new SavedQuery
        {
            Name = "מוזיאונים 2024 שנדחו",
            Field = SupportField.Museums,
            Status = RequestStatus.Rejected,
            Year = 2024,
            FreeText = "מוזיאונים שנדחו ב-2024",
            CreatedAt = new DateTime(2026, 11, 15, 12, 30, 0, DateTimeKind.Utc),
        },
        new SavedQuery
        {
            Name = "עמותות ספורט שאושרו 2025",
            ApplicantType = ApplicantType.NonProfit,
            Field = SupportField.Sport,
            Status = RequestStatus.Approved,
            Year = 2025,
            FreeText = "הצג בקשות שאושרו לעמותות בספורט ב-2025",
            CreatedAt = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc),
        },
    ];

    private static readonly Dictionary<(ApplicantType, SupportField), string[]> OrganizationNames = new()
    {
        [(ApplicantType.NonProfit, SupportField.Culture)] =
            ["עמותת תיאטרון הקהילה נתניה", "עמותת צלילים - מוזיקה לכל", "עמותת במה פתוחה לאמנים צעירים", "עמותת פסטיבל הסיפור העממי"],
        [(ApplicantType.NonProfit, SupportField.Sport)] =
            ["עמותת ספורט לכל", "עמותת ספורט ללא גבולות", "עמותת רצים למען הקהילה", "עמותת שחייה לנוער בסיכון"],
        [(ApplicantType.NonProfit, SupportField.Museums)] =
            ["עמותת ידידי מוזיאון ארץ ישראל", "עמותת מורשת העמק - מוזיאון ההתיישבות", "עמותת שימור המורשת הגלילית"],
        [(ApplicantType.NonProfit, SupportField.Libraries)] =
            ["עמותת ספרים לכל ילד", "עמותת קוראים בפריפריה", "עמותת ספרייה ניידת בנגב"],

        [(ApplicantType.LocalAuthority, SupportField.Culture)] =
            ["עיריית חדרה", "עיריית אשקלון", "מועצה מקומית זכרון יעקב", "עיריית כרמיאל"],
        [(ApplicantType.LocalAuthority, SupportField.Sport)] =
            ["עיריית באר שבע", "עיריית נתניה", "מועצה אזורית עמק יזרעאל", "עיריית אילת"],
        [(ApplicantType.LocalAuthority, SupportField.Museums)] =
            ["עיריית עכו", "עיריית רחובות", "מועצה אזורית מטה יהודה"],
        [(ApplicantType.LocalAuthority, SupportField.Libraries)] =
            ["מועצה אזורית גליל עליון", "עיריית קריית שמונה", "מועצה אזורית שער הנגב", "עיריית דימונה"],

        [(ApplicantType.Association, SupportField.Culture)] =
            ["אגודת הזמר העברי", "אגודת הסופרים העבריים", "אגודת אמני הקרמיקה"],
        [(ApplicantType.Association, SupportField.Sport)] =
            ["אגודת הכדורסל הפועל ירושלים", "אגודת הכדורסל בני יהודה", "אגודת הכדורגל מכבי חיפה לנוער", "אגודת השחייה הפועל עמק חפר"],
        [(ApplicantType.Association, SupportField.Museums)] =
            ["אגודת ידידי המוזיאון הימי", "אגודת חובבי הארכיאולוגיה", "אגודת אספני האמנות הישראלית"],
        [(ApplicantType.Association, SupportField.Libraries)] =
            ["אגודת הספרנים בישראל", "אגודת חובבי הספר העברי", "אגודת מועדוני הקריאה"],

        [(ApplicantType.CulturalInstitution, SupportField.Culture)] =
            ["תיאטרון הבימה", "התזמורת הסימפונית ראשון לציון", "מרכז סוזן דלל למחול", "תיאטרון גשר"],
        [(ApplicantType.CulturalInstitution, SupportField.Sport)] =
            ["מרכז מורשת הספורט הישראלי", "היכל התהילה של הספורט הישראלי", "המרכז הקהילתי לתרבות וספורט בית ישראל"],
        [(ApplicantType.CulturalInstitution, SupportField.Museums)] =
            ["מוזיאון הנגב לאמנות", "מוזיאון חיפה לאמנות", "מוזיאון ארץ ישראל", "מוזיאון הגליל"],
        [(ApplicantType.CulturalInstitution, SupportField.Libraries)] =
            ["ספריית בית אריאלה", "ספריית שער ציון", "הספרייה העירונית בית יד לבנים", "ספריית גנזים"],
    };

    private static readonly Dictionary<SupportField, string[]> Descriptions = new()
    {
        [SupportField.Culture] =
            ["הפקת פסטיבל קהילתי", "סדרת הופעות לבני נוער", "סדנאות אמנות בפריפריה", "הפקת מחזה מקורי"],
        [SupportField.Sport] =
            ["פעילות ספורט לנוער בשכונות", "השתתפות בליגה ארצית", "רכישת ציוד ספורט", "מחנה אימונים בקיץ"],
        [SupportField.Museums] =
            ["הקמת תערוכה מתחלפת", "שימור פריטי אוסף", "תוכנית חינוכית לבתי ספר", "דיגיטציה של ארכיון המוזיאון"],
        [SupportField.Libraries] =
            ["רכישת ספרים חדשים", "מפגשי סופרים לקהל הרחב", "שעת סיפור לגיל הרך", "חידוש אגף הקריאה לילדים"],
    };
}
