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

namespace Ostathi;

public class UpcomingAssignmentCardItem
{
    public int AssignmentId { get; set; }
    public int GroupSubjectId { get; set; }
    public int GroupId { get; set; }
    public int SubjectId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string GroupSubjectLabel { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public string DueDateText { get; set; } = string.Empty;
    public bool IsDueToday { get; set; }
    public string StatusBadgeText { get; set; } = "قادم";
    public Color StatusColor { get; set; } = Color.FromArgb("#FACC15");
}

public class UpcomingAssignmentsViewModel : BindableObject
{
    private readonly AppDbContext _dbContext = new();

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

    private string _doctorSubtitleText = "د. محمد اليريمي";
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

    private string _countText = "0 تكاليف";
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

    private string _dueTodayCountText = "تسليم اليوم: 0";
    public string DueTodayCountText
    {
        get => _dueTodayCountText;
        set
        {
            if (_dueTodayCountText != value)
            {
                _dueTodayCountText = value;
                OnPropertyChanged();
            }
        }
    }

    private string _upcomingCountText = "القادمة: 0";
    public string UpcomingCountText
    {
        get => _upcomingCountText;
        set
        {
            if (_upcomingCountText != value)
            {
                _upcomingCountText = value;
                OnPropertyChanged();
            }
        }
    }

    public ObservableCollection<UpcomingAssignmentCardItem> UpcomingAssignments { get; } = new();

    public ICommand RefreshCommand { get; }
    public ICommand CreateAssignmentCommand { get; }
    public ICommand OpenAssignmentCommand { get; }

    public UpcomingAssignmentsViewModel()
    {
        RefreshCommand = new Command(async () => await LoadUpcomingAssignmentsAsync());
        CreateAssignmentCommand = new Command(async () => await OnCreateAssignmentAsync());
        OpenAssignmentCommand = new Command<UpcomingAssignmentCardItem>(async (item) => await OnOpenAssignmentAsync(item));

        _ = LoadUpcomingAssignmentsAsync();
    }

    private async Task<(int TeacherId, string DoctorName)> ResolveCurrentTeacherAsync()
    {
        var teacher = await _dbContext.Teachers
            .AsNoTracking()
            .OrderBy(t => t.Id)
            .FirstOrDefaultAsync();

        if (teacher != null)
        {
            var name = string.IsNullOrWhiteSpace(teacher.Name) ? "د. محمد اليريمي" : teacher.Name;
            return (teacher.Id, name);
        }

        int fallbackTeacherId = await _dbContext.GroupSubjectLucters
            .AsNoTracking()
            .Where(x => x.TeacherId > 0)
            .OrderBy(x => x.Id)
            .Select(x => x.TeacherId)
            .FirstOrDefaultAsync();

        return (fallbackTeacherId, "د. محمد اليريمي");
    }

    public async Task LoadUpcomingAssignmentsAsync()
    {
        if (IsBusy) return;

        try
        {
            IsBusy = true;

            var today = DateTime.Now.Date;
            var arCulture = new CultureInfo("ar");

            var (teacherId, doctorName) = await ResolveCurrentTeacherAsync();
            if (teacherId <= 0)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    DoctorSubtitleText = doctorName;
                    UpcomingAssignments.Clear();
                    CountText = "0 تكاليف";
                    DueTodayCountText = "تسليم اليوم: 0";
                    UpcomingCountText = "القادمة: 0";
                    IsEmpty = true;
                });
                return;
            }

            var teacherGroupSubjectIds = await _dbContext.GroupSubjectLucters
                .AsNoTracking()
                .Where(x => x.TeacherId == teacherId && x.GroupSubjectId > 0)
                .Select(x => x.GroupSubjectId)
                .Distinct()
                .ToListAsync();

            var teacherGroupSubjectSet = teacherGroupSubjectIds.ToHashSet();

            var groupSubjects = await _dbContext.GroupSubjects
                .AsNoTracking()
                .Include(gs => gs.Group)
                .Include(gs => gs.Subject)
                .Where(gs => teacherGroupSubjectSet.Contains(gs.Id) && gs.Status != "Archived")
                .ToListAsync();

            var gsById = groupSubjects.ToDictionary(gs => gs.Id, gs => gs);

            var cards = await LoadDoctorAssignmentsAsync(
                today,
                arCulture,
                teacherId,
                teacherGroupSubjectSet,
                gsById);

            int dueToday = cards.Count(x => x.IsDueToday);
            int upcomingOnly = Math.Max(0, cards.Count - dueToday);

            MainThread.BeginInvokeOnMainThread(() =>
            {
                DoctorSubtitleText = $"{doctorName} • {groupSubjects.Count} مواد/مجموعات";

                UpcomingAssignments.Clear();
                foreach (var item in cards)
                {
                    UpcomingAssignments.Add(item);
                }

                CountText = $"{UpcomingAssignments.Count} تكاليف";
                DueTodayCountText = $"تسليم اليوم: {dueToday}";
                UpcomingCountText = $"القادمة: {upcomingOnly}";
                IsEmpty = UpcomingAssignments.Count == 0;
            });
        }
        finally
        {
            MainThread.BeginInvokeOnMainThread(() => IsBusy = false);
        }
    }

    private async Task<List<UpcomingAssignmentCardItem>> LoadDoctorAssignmentsAsync(
        DateTime today,
        CultureInfo arCulture,
        int teacherId,
        HashSet<int> teacherGroupSubjectSet,
        Dictionary<int, GroupSubject> gsById)
    {
        var result = new List<UpcomingAssignmentCardItem>();

        var dbSetProp = _dbContext.GetType().GetProperty("Assignments");
        if (dbSetProp?.GetValue(_dbContext) is not IQueryable queryable)
        {
            return result;
        }

        var listMethod = typeof(EntityFrameworkQueryableExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .FirstOrDefault(m => m.Name == nameof(EntityFrameworkQueryableExtensions.ToListAsync) && m.GetParameters().Length == 2);

        if (listMethod == null)
        {
            return result;
        }

        var genericToList = listMethod.MakeGenericMethod(queryable.ElementType);
        var taskObj = genericToList.Invoke(null, new object[] { queryable, CancellationToken.None }) as Task;

        if (taskObj == null)
        {
            return result;
        }

        await taskObj.ConfigureAwait(false);

        var taskResultProp = taskObj.GetType().GetProperty("Result");
        if (taskResultProp?.GetValue(taskObj) is not IEnumerable rawItems)
        {
            return result;
        }

        foreach (var entity in rawItems)
        {
            if (entity == null) continue;
            var type = entity.GetType();

            int id = ReadInt(type, entity, "Id");
            int gsId = ReadInt(type, entity, "GroupSubjectId");
            int entityTeacherId = ReadInt(type, entity, "TeacherId");

            bool belongsToDoctor =
                (gsId > 0 && teacherGroupSubjectSet.Contains(gsId)) ||
                (entityTeacherId > 0 && entityTeacherId == teacherId);

            if (!belongsToDoctor)
            {
                continue;
            }

            string title = ReadString(type, entity, "Title", "Name") ?? "تكليف";
            string status = ReadString(type, entity, "Status") ?? string.Empty;
            DateTime dueDate = ReadDateTime(type, entity, "DueDate", "Deadline", "EndDate");

            if (string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(status, "Archived", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (dueDate != default && dueDate.Date < today)
            {
                continue;
            }

            gsById.TryGetValue(gsId, out var gs);
            string subjectName = gs?.Subject?.Name ?? $"مادة #{gs?.SubjectId ?? 0}";
            string groupName = gs?.Group?.Name ?? $"مجموعة #{gs?.GroupId ?? 0}";

            bool isDueToday = dueDate != default && dueDate.Date == today;
            string dueText = dueDate != default
                ? $"📅 التسليم: {dueDate.ToString("d MMMM yyyy", arCulture)}"
                : "📅 موعد التسليم غير محدد";

            result.Add(new UpcomingAssignmentCardItem
            {
                AssignmentId = id,
                GroupSubjectId = gsId,
                GroupId = gs?.GroupId ?? 0,
                SubjectId = gs?.SubjectId ?? 0,
                Title = title,
                GroupSubjectLabel = $"{subjectName} • {groupName}",
                DueDate = dueDate == default ? DateTime.MaxValue : dueDate,
                DueDateText = dueText,
                IsDueToday = isDueToday,
                StatusBadgeText = isDueToday ? "تسليم اليوم" : "قادم",
                StatusColor = isDueToday ? Color.FromArgb("#A3E635") : Color.FromArgb("#FACC15")
            });
        }

        return result
            .OrderBy(x => x.DueDate)
            .ThenBy(x => x.AssignmentId)
            .ToList();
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

    private async Task OnCreateAssignmentAsync()
    {
        if (Shell.Current == null) return;
        await Shell.Current.GoToAsync(nameof(AssignmentDetailManagementPage));
    }

    private async Task OnOpenAssignmentAsync(UpcomingAssignmentCardItem? item)
    {
        if (item == null || Shell.Current == null) return;

        if (item.AssignmentId > 0)
        {
            await Shell.Current.GoToAsync($"{nameof(AssignmentDetailManagementPage)}?AssignmentId={item.AssignmentId}");
            return;
        }

        await Shell.Current.GoToAsync(nameof(AssignmentDetailManagementPage));
    }
}
