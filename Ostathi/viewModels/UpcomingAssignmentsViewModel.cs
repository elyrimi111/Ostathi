using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Ostathi.Services;

namespace Ostathi;

public class UpcomingAssignmentCardItem
{
    public int AssignmentId { get; set; }
    public int GroupSubjectId { get; set; }
    public int GroupId { get; set; }
    public int SubjectId { get; set; }
    public int? TeacherId { get; set; }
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
    private readonly CurrentSession _session = CurrentSession.Instance;
    private readonly AppDbContext _dbContext;

    private int _currentTeacherId;
    private int _defaultGroupSubjectId;
    private int _defaultGroupId;
    private int _defaultSubjectId;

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
        _dbContext = _session.DbContext;

        RefreshCommand = new Command(async () => await LoadUpcomingAssignmentsAsync());
        CreateAssignmentCommand = new Command(async () => await OnCreateAssignmentAsync());
        OpenAssignmentCommand = new Command<UpcomingAssignmentCardItem>(async (item) => await OnOpenAssignmentAsync(item));

        MessengerService.LectureAdded += OnAssignmentsUpdated;
        _ = LoadUpcomingAssignmentsAsync();
    }

    private void OnAssignmentsUpdated()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _ = LoadUpcomingAssignmentsAsync();
        });
    }

    private async Task<(int TeacherId, string DoctorName)> ResolveCurrentTeacherAsync()
    {
        await _session.LoadSessionAsync();

        var teacher = await _dbContext.Teachers
            .AsNoTracking()
            .OrderBy(t => t.Id)
            .FirstOrDefaultAsync();

        if (_session.TeacherId > 0)
        {
            var sessionTeacher = await _dbContext.Teachers
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == _session.TeacherId);

            var sessionName = string.IsNullOrWhiteSpace(sessionTeacher?.Name)
                ? "د. محمد اليريمي"
                : sessionTeacher!.Name;

            return (_session.TeacherId, sessionName);
        }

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

            var today = DateTime.Today;
            var arCulture = new CultureInfo("ar");

            var (teacherId, doctorName) = await ResolveCurrentTeacherAsync();
            _currentTeacherId = teacherId;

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

            var linkedGroupSubjectIds = await _dbContext.GroupSubjectLucters
                .AsNoTracking()
                .Where(x => x.TeacherId == teacherId && x.GroupSubjectId > 0)
                .Select(x => x.GroupSubjectId)
                .Distinct()
                .ToListAsync();

            var teacherGroupSubjectSet = linkedGroupSubjectIds.ToHashSet();

            var groupSubjects = await _dbContext.GroupSubjects
                .AsNoTracking()
                .Include(gs => gs.Group)
                .Include(gs => gs.Subject)
                .Where(gs => gs.Status != "Archived" &&
                            (gs.TeacherId == teacherId || teacherGroupSubjectSet.Contains(gs.Id)))
                .OrderBy(gs => gs.Id)
                .ToListAsync();

            foreach (var gs in groupSubjects)
            {
                teacherGroupSubjectSet.Add(gs.Id);
            }

            var firstGs = groupSubjects.FirstOrDefault();
            _defaultGroupSubjectId = firstGs?.Id ?? 0;
            _defaultGroupId = firstGs?.GroupId ?? 0;
            _defaultSubjectId = firstGs?.SubjectId ?? 0;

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

        var assignments = await _dbContext.GroupSubjectAssignments
            .AsNoTracking()
            .Where(a => teacherGroupSubjectSet.Contains(a.GroupSubjectId) || a.TeacherId == teacherId)
            .ToListAsync();

        foreach (var assignment in assignments)
        {
            string status = assignment.Status ?? string.Empty;
            if (string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(status, "Archived", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            DateTime dueDate = assignment.DueDate != default ? assignment.DueDate.Date : default;
            if (dueDate != default && dueDate < today)
            {
                continue;
            }

            gsById.TryGetValue(assignment.GroupSubjectId, out var gs);
            string subjectName = gs?.Subject?.Name ?? $"مادة #{gs?.SubjectId ?? 0}";
            string groupName = gs?.Group?.Name ?? $"مجموعة #{gs?.GroupId ?? 0}";

            string title = !string.IsNullOrWhiteSpace(assignment.Notes)
                ? assignment.Notes!.Trim()
                : $"تكليف {subjectName}";

            bool isDueToday = dueDate != default && dueDate == today;
            string dueText = dueDate != default
                ? $"📅 التسليم: {dueDate.ToString("d MMMM yyyy", arCulture)}"
                : "📅 موعد التسليم غير محدد";

            result.Add(new UpcomingAssignmentCardItem
            {
                AssignmentId = assignment.Id,
                GroupSubjectId = assignment.GroupSubjectId,
                GroupId = gs?.GroupId ?? 0,
                SubjectId = gs?.SubjectId ?? 0,
                TeacherId = assignment.TeacherId ?? gs?.TeacherId ?? teacherId,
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

    private async Task OnCreateAssignmentAsync()
    {
        if (Shell.Current == null) return;

        var query = new Dictionary<string, object?>
        {
            ["FlowMode"] = "Assignment",
            ["TargetRoute"] = nameof(AddUpdateGroupSubjectAssignmentPage),
            ["TeacherId"] = _currentTeacherId > 0 ? _currentTeacherId : null
        };

        await Shell.Current.GoToAsync(nameof(GroupSubjectPickerPage), query);
    }

    private async Task OnOpenAssignmentAsync(UpcomingAssignmentCardItem? item)
    {
        if (item == null || Shell.Current == null) return;

        var query = new Dictionary<string, object?>
        {
            ["AssignmentId"] = item.AssignmentId,
            ["GroupSubjectId"] = item.GroupSubjectId > 0 ? item.GroupSubjectId : _defaultGroupSubjectId,
            ["GroupId"] = item.GroupId > 0 ? item.GroupId : _defaultGroupId,
            ["SubjectId"] = item.SubjectId > 0 ? item.SubjectId : _defaultSubjectId,
            ["TeacherId"] = item.TeacherId ?? (_currentTeacherId > 0 ? _currentTeacherId : null)
        };

        await Shell.Current.GoToAsync(nameof(AddUpdateGroupSubjectAssignmentPage), query);
    }
}
