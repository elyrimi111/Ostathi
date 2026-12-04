using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Ostathi.Services;

namespace Ostathi;

public class AuditLogCardItem
{
    public int Id { get; set; }
    public string Icon { get; set; } = "📋";
    public string Category { get; set; } = "General";
    public string CategoryBadge { get; set; } = "سجل";
    public Color BadgeColor { get; set; } = Color.FromArgb("#FACC15");
    public string ActionTitle { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string TimestampText { get; set; } = string.Empty;
}

public class AuditLogViewModel : BindableObject
{
    private readonly AppDbContext _dbContext = new();
    private readonly GroupSubjectLuctersService _groupSubjectLuctersService;
    private readonly List<AuditLogCardItem> _allLogsCache = new();
    private string _activeFilter = "All";

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (_isBusy != value)
            {
                _isBusy = value;
                OnPropertyChanged();
            }
        }
    }

    private bool _isEmpty = true;
    public bool IsEmpty
    {
        get => _isEmpty;
        set
        {
            if (_isEmpty != value)
            {
                _isEmpty = value;
                OnPropertyChanged();
            }
        }
    }

    private string _doctorSubtitleText = "أ. محمد اليريمي";
    public string DoctorSubtitleText
    {
        get => _doctorSubtitleText;
        set
        {
            if (_doctorSubtitleText != value)
            {
                _doctorSubtitleText = value;
                OnPropertyChanged();
            }
        }
    }

    private string _countText = "0 سجل";
    public string CountText
    {
        get => _countText;
        set
        {
            if (_countText != value)
            {
                _countText = value;
                OnPropertyChanged();
            }
        }
    }

    public ObservableCollection<AuditLogCardItem> Logs { get; } = new();

    public ICommand RefreshCommand { get; }
    public ICommand FilterAllCommand { get; }
    public ICommand FilterLecturesCommand { get; }
    public ICommand FilterAssignmentsCommand { get; }

    public AuditLogViewModel()
    {
        _groupSubjectLuctersService = new GroupSubjectLuctersService(_dbContext);

        RefreshCommand = new Command(async () => await LoadAuditLogsAsync());
        FilterAllCommand = new Command(() => ApplyFilter("All"));
        FilterLecturesCommand = new Command(() => ApplyFilter("Lectures"));
        FilterAssignmentsCommand = new Command(() => ApplyFilter("Assignments"));

        _ = LoadAuditLogsAsync();
    }

    private async Task<(int TeacherId, string DoctorName)> ResolveCurrentTeacherAsync()
    {
        var teacher = await _dbContext.Teachers
            .AsNoTracking()
            .OrderBy(t => t.Id)
            .FirstOrDefaultAsync();

        if (teacher != null)
        {
            var name = string.IsNullOrWhiteSpace(teacher.Name) ? "أ. محمد اليريمي" : teacher.Name;
            return (teacher.Id, name);
        }

        int fallbackTeacherId = await _dbContext.GroupSubjectLucters
            .AsNoTracking()
            .Where(x => x.TeacherId > 0)
            .OrderBy(x => x.Id)
            .Select(x => x.TeacherId)
            .FirstOrDefaultAsync();

        return (fallbackTeacherId, "أ. محمد اليريمي");
    }

    public async Task LoadAuditLogsAsync()
    {
        if (IsBusy) return;

        try
        {
            IsBusy = true;

            var arCulture = new CultureInfo("ar");
            var (teacherId, doctorName) = await ResolveCurrentTeacherAsync();

            var entries = new List<AuditLogCardItem>();

            // 1. محاولة قراءة جدول AuditLogs إذا كان معرفاً في DbContext
            var dbLogs = await TryReadAuditLogsDbSetAsync(arCulture, teacherId);
            entries.AddRange(dbLogs);

            // 2. إضافة سجلات مستخلصة من محاضرات وتكاليف الدكتور الحالي
            if (teacherId > 0)
            {
                var allLinks = await _groupSubjectLuctersService.GetAllAsync();
                var teacherLinks = allLinks.Where(x => x.TeacherId == teacherId).ToList();
                var gsIds = teacherLinks.Select(x => x.GroupSubjectId).Where(id => id > 0).Distinct().ToHashSet();

                var groupSubjects = await _dbContext.GroupSubjects
                    .AsNoTracking()
                    .Include(gs => gs.Group)
                    .Include(gs => gs.Subject)
                    .Where(gs => gsIds.Contains(gs.Id))
                    .ToListAsync();

                var gsById = groupSubjects.ToDictionary(gs => gs.Id, gs => gs);

                foreach (var link in teacherLinks.OrderByDescending(x => x.Id).Take(25))
                {
                    gsById.TryGetValue(link.GroupSubjectId, out var gs);
                    string subName = gs?.Subject?.Name ?? $"مادة #{gs?.SubjectId ?? 0}";
                    string grpName = gs?.Group?.Name ?? $"مجموعة #{gs?.GroupId ?? 0}";
                    DateTime ts = DateTime.Now.AddHours(-link.Id);

                    entries.Add(new AuditLogCardItem
                    {
                        Id = link.Id,
                        Icon = link.IsTaken ? "✅" : "🗓️",
                        Category = "Lectures",
                        CategoryBadge = link.IsTaken ? "منجزة" : "مجدولة",
                        BadgeColor = link.IsTaken ? Color.FromArgb("#A3E635") : Color.FromArgb("#FACC15"),
                        ActionTitle = link.IsTaken
                            ? $"إتمام محاضرة رقم {link.LectureNumber}"
                            : $"جدولة محاضرة رقم {link.LectureNumber}",
                        Details = $"{subName} • {grpName}",
                        Timestamp = ts,
                        TimestampText = ts.ToString("d MMMM yyyy - hh:mm tt", arCulture)
                    });
                }

                var assignmentLogs = await TryReadAssignmentAuditItemsAsync(arCulture, teacherId, gsIds, gsById);
                entries.AddRange(assignmentLogs);
            }

            var ordered = entries
                .OrderByDescending(x => x.Timestamp)
                .ThenByDescending(x => x.Id)
                .ToList();

            MainThread.BeginInvokeOnMainThread(() =>
            {
                DoctorSubtitleText = doctorName;
                _allLogsCache.Clear();
                _allLogsCache.AddRange(ordered);
                ApplyFilter(_activeFilter);
            });
        }
        finally
        {
            MainThread.BeginInvokeOnMainThread(() => IsBusy = false);
        }
    }

    private void ApplyFilter(string filter)
    {
        _activeFilter = filter;

        var filtered = filter switch
        {
            "Lectures" => _allLogsCache.Where(x => x.Category == "Lectures").ToList(),
            "Assignments" => _allLogsCache.Where(x => x.Category == "Assignments").ToList(),
            _ => _allLogsCache.ToList()
        };

        Logs.Clear();
        foreach (var item in filtered)
        {
            Logs.Add(item);
        }

        CountText = $"{Logs.Count} سجل";
        IsEmpty = Logs.Count == 0;
    }

    private async Task<List<AuditLogCardItem>> TryReadAuditLogsDbSetAsync(CultureInfo arCulture, int teacherId)
    {
        var list = new List<AuditLogCardItem>();
        var prop = _dbContext.GetType().GetProperty("AuditLogs");
        if (prop?.GetValue(_dbContext) is not IQueryable queryable)
            return list;

        var toListMethod = typeof(EntityFrameworkQueryableExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .FirstOrDefault(m => m.Name == nameof(EntityFrameworkQueryableExtensions.ToListAsync) && m.GetParameters().Length == 2);

        if (toListMethod == null)
            return list;

        var generic = toListMethod.MakeGenericMethod(queryable.ElementType);
        if (generic.Invoke(null, new object[] { queryable, CancellationToken.None }) is not Task taskObj)
            return list;

        await taskObj.ConfigureAwait(false);

        if (taskObj.GetType().GetProperty("Result")?.GetValue(taskObj) is not IEnumerable rawItems)
            return list;

        foreach (var item in rawItems)
        {
            if (item == null) continue;
            var type = item.GetType();

            int logTeacherId = ReadInt(type, item, "TeacherId", "UserId");
            if (teacherId > 0 && logTeacherId > 0 && logTeacherId != teacherId)
                continue;

            int id = ReadInt(type, item, "Id");
            string title = ReadString(type, item, "Action", "Title", "EventName") ?? "عملية مسجلة";
            string details = ReadString(type, item, "Details", "Description", "Notes") ?? "تفاصيل السجل";
            DateTime ts = ReadDateTime(type, item, "CreatedAt", "Timestamp", "Date");
            if (ts == default) ts = DateTime.Now;

            bool isLec = title.Contains("محاض") || details.Contains("محاض");

            list.Add(new AuditLogCardItem
            {
                Id = id,
                Icon = "📋",
                Category = isLec ? "Lectures" : "Assignments",
                CategoryBadge = "تدقيق",
                BadgeColor = Color.FromArgb("#FACC15"),
                ActionTitle = title,
                Details = details,
                Timestamp = ts,
                TimestampText = ts.ToString("d MMMM yyyy - hh:mm tt", arCulture)
            });
        }

        return list;
    }

    private async Task<List<AuditLogCardItem>> TryReadAssignmentAuditItemsAsync(
        CultureInfo arCulture,
        int teacherId,
        HashSet<int> gsIds,
        Dictionary<int, GroupSubject> gsById)
    {
        var list = new List<AuditLogCardItem>();
        var prop = _dbContext.GetType().GetProperty("Assignments");
        if (prop?.GetValue(_dbContext) is not IQueryable queryable)
            return list;

        var toListMethod = typeof(EntityFrameworkQueryableExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .FirstOrDefault(m => m.Name == nameof(EntityFrameworkQueryableExtensions.ToListAsync) && m.GetParameters().Length == 2);

        if (toListMethod == null)
            return list;

        var generic = toListMethod.MakeGenericMethod(queryable.ElementType);
        if (generic.Invoke(null, new object[] { queryable, CancellationToken.None }) is not Task taskObj)
            return list;

        await taskObj.ConfigureAwait(false);

        if (taskObj.GetType().GetProperty("Result")?.GetValue(taskObj) is not IEnumerable rawItems)
            return list;

        foreach (var item in rawItems)
        {
            if (item == null) continue;
            var type = item.GetType();

            int gsId = ReadInt(type, item, "GroupSubjectId");
            int itemTeacherId = ReadInt(type, item, "TeacherId");
            if ((gsId <= 0 || !gsIds.Contains(gsId)) && itemTeacherId != teacherId)
                continue;

            int id = ReadInt(type, item, "Id");
            string title = ReadString(type, item, "Title", "Name") ?? "تكليف";
            DateTime dueDate = ReadDateTime(type, item, "DueDate", "CreatedAt");
            if (dueDate == default) dueDate = DateTime.Now;

            gsById.TryGetValue(gsId, out var gs);
            string subName = gs?.Subject?.Name ?? $"مادة #{gs?.SubjectId ?? 0}";
            string grpName = gs?.Group?.Name ?? $"مجموعة #{gs?.GroupId ?? 0}";

            list.Add(new AuditLogCardItem
            {
                Id = id,
                Icon = "📝",
                Category = "Assignments",
                CategoryBadge = "تكليف",
                BadgeColor = Color.FromArgb("#A3E635"),
                ActionTitle = $"تكليف: {title}",
                Details = $"{subName} • {grpName}",
                Timestamp = dueDate,
                TimestampText = dueDate.ToString("d MMMM yyyy - hh:mm tt", arCulture)
            });
        }

        return list;
    }

    private static int ReadInt(Type type, object obj, params string[] names)
    {
        foreach (var name in names)
        {
            var prop = type.GetProperty(name);
            if (prop?.GetValue(obj) is int val)
                return val;
        }
        return 0;
    }

    private static string? ReadString(Type type, object obj, params string[] names)
    {
        foreach (var name in names)
        {
            var prop = type.GetProperty(name);
            if (prop?.GetValue(obj) is string s && !string.IsNullOrWhiteSpace(s))
                return s;
        }
        return null;
    }

    private static DateTime ReadDateTime(Type type, object obj, params string[] names)
    {
        foreach (var name in names)
        {
            var prop = type.GetProperty(name);
            var val = prop?.GetValue(obj);
            if (val is DateTime dt)
                return dt;
            if (val is DateTimeOffset dto)
                return dto.DateTime;
        }
        return default;
    }
}
