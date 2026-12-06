using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Ostathi;

public class AcademicTermPeriod
{
    public const int TermWeeksCount = 12;
    public const int TermDaysCount = TermWeeksCount * 7; // 84 days

    public string AcademicYear { get; set; } = string.Empty;
    public string SemesterName { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int TotalWeeks { get; set; } = TermWeeksCount;
    public int ElapsedWeeks { get; set; }
    public int ElapsedDays { get; set; }
    public int RemainingWeeks { get; set; }
    public int RemainingDays { get; set; }
    public double Progress { get; set; }

    public string StartDateText => StartDate.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
    public string EndDateText => EndDate.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
    public string RangeText => $"من {StartDateText} إلى {EndDateText} ({TotalWeeks} أسابيع)";
    public string ElapsedText => $"مضى: {ElapsedWeeks} من {TotalWeeks} أسبوع ({ElapsedDays} يوم)";
    public string RemainingText => $"المتبقي: {RemainingWeeks} أسبوع ({RemainingDays} يوم)";
}

public class AcademicTermHelper
{
    public static async Task<AcademicTermPeriod> GetCurrentPeriodAsync(AppDbContext? dbContext, DateTime? referenceDate = null)
    {
        var today = (referenceDate ?? DateTime.Today).Date;
        var session = CurrentSession.Instance;

        string academicYear = session.AcademicYear;
        string semester = session.Semester;
        string? customStartStr = null;
        string? customEndStr = null;

        if (dbContext != null)
        {
            try
            {
                var settings = await dbContext.SystemSettings
                    .AsNoTracking()
                    .Where(s => s.Key == "AcademicYear"
                             || s.Key == "Semester"
                             || s.Key == "SemesterStartDate"
                             || s.Key == "SemesterEndDate")
                    .ToDictionaryAsync(s => s.Key, s => s.Value);

                if (settings.TryGetValue("AcademicYear", out var yr) && !string.IsNullOrWhiteSpace(yr))
                    academicYear = yr.Trim();

                if (settings.TryGetValue("Semester", out var sem) && !string.IsNullOrWhiteSpace(sem))
                    semester = sem.Trim();

                settings.TryGetValue("SemesterStartDate", out customStartStr);
                settings.TryGetValue("SemesterEndDate", out customEndStr);
            }
            catch
            {
                // Fall back to session / default values
            }
        }

        if (string.IsNullOrWhiteSpace(academicYear))
            academicYear = InferAcademicYear(today);

        if (string.IsNullOrWhiteSpace(semester))
            semester = today.Month >= 9 || today.Month <= 1 ? "الترم الأول" : "الترم الثاني";

        var (startDate, endDate) = ResolveTermDates(academicYear, semester, today, customStartStr, customEndStr);

        int totalDays = AcademicTermPeriod.TermDaysCount; // 12 weeks = 84 days
        int elapsedDays = Math.Clamp((today - startDate.Date).Days, 0, totalDays);
        int remainingDays = Math.Max(0, totalDays - elapsedDays);

        int elapsedWeeks = Math.Clamp(elapsedDays / 7, 0, AcademicTermPeriod.TermWeeksCount);
        int remainingWeeks = Math.Clamp(AcademicTermPeriod.TermWeeksCount - elapsedWeeks, 0, AcademicTermPeriod.TermWeeksCount);

        return new AcademicTermPeriod
        {
            AcademicYear = academicYear,
            SemesterName = semester,
            StartDate = startDate.Date,
            EndDate = endDate.Date,
            TotalWeeks = AcademicTermPeriod.TermWeeksCount,
            ElapsedDays = elapsedDays,
            ElapsedWeeks = elapsedWeeks,
            RemainingDays = remainingDays,
            RemainingWeeks = remainingWeeks,
            Progress = Math.Clamp((double)elapsedDays / totalDays, 0.0, 1.0)
        };
    }

    private static string InferAcademicYear(DateTime today)
    {
        int startYear = today.Month >= 9 ? today.Year : today.Year - 1;
        return $"{startYear} - {startYear + 1}";
    }

    private static (DateTime Start, DateTime End) ResolveTermDates(
        string academicYear,
        string semester,
        DateTime today,
        string? customStartStr,
        string? customEndStr)
    {
        if (DateTime.TryParse(customStartStr, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedStart))
        {
            DateTime start = parsedStart.Date;
            DateTime end = DateTime.TryParse(customEndStr, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedEnd) &&
                           parsedEnd.Date > start
                ? parsedEnd.Date
                : start.AddDays(AcademicTermPeriod.TermDaysCount);

            return (start, end);
        }

        int startYear = ExtractStartYear(academicYear, today);
        bool isSecondTerm = semester.Contains("الثاني", StringComparison.OrdinalIgnoreCase)
                         || semester.Contains("2", StringComparison.OrdinalIgnoreCase);

        DateTime defaultStart = !isSecondTerm
            ? new DateTime(startYear, 9, 1)
            : new DateTime(startYear + 1, 2, 1);

        DateTime defaultEnd = defaultStart.AddDays(AcademicTermPeriod.TermDaysCount);
        return (defaultStart, defaultEnd);
    }

    private static int ExtractStartYear(string academicYear, DateTime fallbackDate)
    {
        var digits = new string(academicYear.Where(char.IsDigit).Take(4).ToArray());

        if (digits.Length == 4 && int.TryParse(digits, out int year) && year >= 2000 && year <= 2100)
            return year;

        return fallbackDate.Month >= 9 ? fallbackDate.Year : fallbackDate.Year - 1;
    }
}
