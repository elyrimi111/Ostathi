using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Ostathi.Services;

namespace Ostathi;

public class ScheduleManagementViewModel : BindableObject
{
    private readonly CurrentSession _session = CurrentSession.Instance;
    private readonly AppDbContext _dbContext;
    private readonly GroupSubjectLuctersService _groupSubjectLuctersService;
    private bool _isLoading;

    private WeekDay _selectedWeekDay = WeekDay.Saturday;
    public WeekDay SelectedWeekDay
    {
        get => _selectedWeekDay;
        set
        {
            if (_selectedWeekDay != value)
            {
                _selectedWeekDay = value;
                OnPropertyChanged(nameof(SelectedWeekDay));
                OnPropertyChanged(nameof(SelectedDay));
                _ = LoadScheduleAsync();
            }
        }
    }

    public string SelectedDay
    {
        get => ToArabicDayName(_selectedWeekDay);
        set
        {
            var parsedDay = ParseArabicDayName(value);
            if (parsedDay.HasValue)
            {
                SelectedWeekDay = parsedDay.Value;
            }
        }
    }

    private GroupSubject? _nextGroupSubject;
    public GroupSubject? NextGroupSubject
    {
        get => _nextGroupSubject;
        private set
        {
            if (_nextGroupSubject != value)
            {
                _nextGroupSubject = value;
                OnPropertyChanged(nameof(NextGroupSubject));
                OnPropertyChanged(nameof(HasNextGroupSubject));
            }
        }
    }

    public bool HasNextGroupSubject => NextGroupSubject is not null;

    public ObservableCollection<GroupSubject> GroupSubjectsList { get; }

    public ICommand AddLectureCommand { get; }
    public ICommand EditGroupSubjectCommand { get; }
    public ICommand DeleteGroupSubjectCommand { get; }
    public ICommand LoadScheduleCommand { get; }
    public ICommand SelectDayCommand { get; }

    public ScheduleManagementViewModel()
    {
        _dbContext = _session.DbContext;
        _groupSubjectLuctersService = new GroupSubjectLuctersService(_dbContext);
        GroupSubjectsList = new ObservableCollection<GroupSubject>();

        AddLectureCommand = new Command(async () => await OnAddLectureExecuted());
        EditGroupSubjectCommand = new Command<GroupSubject>(async (gs) => await OnEditGroupSubjectExecuted(gs));
        DeleteGroupSubjectCommand = new Command<GroupSubject>(async (gs) => await OnDeleteGroupSubjectExecuted(gs));
        LoadScheduleCommand = new Command(async () => await LoadScheduleAsync());
        SelectDayCommand = new Command<string>((dayStr) =>
        {
            if (!string.IsNullOrWhiteSpace(dayStr))
            {
                SelectedDay = dayStr;
            }
        });

        MessengerService.LectureAdded += OnScheduleChanged;

        _ = LoadScheduleAsync();
    }

    private void OnScheduleChanged()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _ = LoadScheduleAsync();
        });
    }

    private async Task<int> ResolveTeacherIdAsync()
    {
        await _session.LoadSessionAsync();

        if (_session.TeacherId > 0)
            return _session.TeacherId;

        var teacherId = await _dbContext.Teachers
            .AsNoTracking()
            .OrderBy(t => t.Id)
            .Select(t => t.Id)
            .FirstOrDefaultAsync();

        if (teacherId > 0)
            return teacherId;

        return await _dbContext.GroupSubjectLucters
            .AsNoTracking()
            .Where(x => x.TeacherId > 0)
            .OrderBy(x => x.Id)
            .Select(x => x.TeacherId)
            .FirstOrDefaultAsync();
    }

    public async Task LoadScheduleAsync()
    {
        if (_isLoading) return;
        _isLoading = true;

        try
        {
            int teacherId = await ResolveTeacherIdAsync();

            HashSet<int> teacherGroupSubjectIds = new();
            if (teacherId > 0)
            {
                var links = await _groupSubjectLuctersService.GetAllAsync();
                teacherGroupSubjectIds = links
                    .Where(x => x.TeacherId == teacherId && x.GroupSubjectId > 0)
                    .Select(x => x.GroupSubjectId)
                    .ToHashSet();
            }

            var teacherGroupSubjects = teacherGroupSubjectIds.Count > 0
                ? await _dbContext.GroupSubjects
                    .AsNoTracking()
                    .Include(gs => gs.Group)
                    .Include(gs => gs.Subject)
                    .Where(gs => gs.Status != "Archived" && teacherGroupSubjectIds.Contains(gs.Id))
                    .GroupBy(gs => gs.Id)
                    .Select(g => g.First())
                    .ToListAsync()
                : new List<GroupSubject>();

            var now = DateTime.Now;
            var nowTime = now.TimeOfDay;
            var currentWeekDay = GetCurrentWeekDay(now.DayOfWeek);

            // تحديد الموعد القادم للمدرس بناءً على DayOfWeek و StartTime/EndTime
            NextGroupSubject = teacherGroupSubjects
                .Where(gs => gs.DayOfWeek == currentWeekDay && gs.EndTime >= nowTime)
                .OrderBy(gs => gs.StartTime)
                .FirstOrDefault()
                ?? teacherGroupSubjects
                    .OrderBy(gs => gs.DayOfWeek < currentWeekDay ? (int)gs.DayOfWeek + 7 : (int)gs.DayOfWeek)
                    .ThenBy(gs => gs.StartTime)
                    .FirstOrDefault();

            // فلترة مواد مجموعات المدرس حسب اليوم المختار بدون تكرار
            var filteredByDay = teacherGroupSubjects
                .Where(gs => gs.DayOfWeek == SelectedWeekDay)
                .OrderBy(gs => gs.StartTime)
                .ToList();

            MainThread.BeginInvokeOnMainThread(() =>
            {
                GroupSubjectsList.Clear();
                foreach (var item in filteredByDay)
                {
                    GroupSubjectsList.Add(item);
                }
            });
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task OnAddLectureExecuted()
    {
        if (Shell.Current == null) return;
        await Shell.Current.GoToAsync(nameof(AddUpdateLecturePage));
    }

    private async Task OnEditGroupSubjectExecuted(GroupSubject? groupSubject)
    {
        if (groupSubject is null || Shell.Current == null) return;
        await Shell.Current.GoToAsync(
            $"{nameof(SubjectGroupLecturesPage)}?GroupId={groupSubject.GroupId}&SubjectId={groupSubject.SubjectId}");
    }

    private async Task OnDeleteGroupSubjectExecuted(GroupSubject? groupSubject)
    {
        if (groupSubject is null || Shell.Current == null) return;

        string subjectName = groupSubject.Subject?.Name ?? $"مادة #{groupSubject.SubjectId}";
        string groupName = groupSubject.Group?.Name ?? $"مجموعة #{groupSubject.GroupId}";

        bool isConfirmed = await Shell.Current.DisplayAlert(
            "تأكيد الحذف",
            $"هل أنت متأكد من حذف ارتباط المادة \"{subjectName}\" مع المجموعة \"{groupName}\"؟",
            "نعم، احذف",
            "إلغاء");

        if (!isConfirmed) return;

        try
        {
            var entity = await _dbContext.GroupSubjects.FirstOrDefaultAsync(x => x.Id == groupSubject.Id);
            if (entity != null)
            {
                _dbContext.GroupSubjects.Remove(entity);
                await _dbContext.SaveChangesAsync();
                await LoadScheduleAsync();
                await Shell.Current.DisplayAlert("نجاح", "تم الحذف بنجاح.", "موافق");
            }
        }
        catch (Exception ex)
        {
            var errorMsg = ex.InnerException?.Message ?? ex.Message;
            await Shell.Current.DisplayAlert("خطأ", $"فشل الحذف: {errorMsg}", "موافق");
        }
    }

    public static WeekDay GetCurrentWeekDay(DayOfWeek dayOfWeek) => dayOfWeek switch
    {
        DayOfWeek.Saturday => WeekDay.Saturday,
        DayOfWeek.Sunday => WeekDay.Sunday,
        DayOfWeek.Monday => WeekDay.Monday,
        DayOfWeek.Tuesday => WeekDay.Tuesday,
        DayOfWeek.Wednesday => WeekDay.Wednesday,
        DayOfWeek.Thursday => WeekDay.Thursday,
        DayOfWeek.Friday => WeekDay.Friday,
        _ => WeekDay.Saturday
    };

    public static string ToArabicDayName(WeekDay day) => day switch
    {
        WeekDay.Saturday => "السبت",
        WeekDay.Sunday => "الأحد",
        WeekDay.Monday => "الإثنين",
        WeekDay.Tuesday => "الثلاثاء",
        WeekDay.Wednesday => "الأربعاء",
        WeekDay.Thursday => "الخميس",
        WeekDay.Friday => "الجمعة",
        _ => "السبت"
    };

    public static WeekDay? ParseArabicDayName(string dayName) => dayName.Trim() switch
    {
        "السبت" => WeekDay.Saturday,
        "الأحد" or "الاحد" => WeekDay.Sunday,
        "الإثنين" or "الاثنين" => WeekDay.Monday,
        "الثلاثاء" => WeekDay.Tuesday,
        "الأربعاء" or "الاربعاء" => WeekDay.Wednesday,
        "الخميس" => WeekDay.Thursday,
        "الجمعة" => WeekDay.Friday,
        _ => null
    };

    public void Cleanup()
    {
        MessengerService.LectureAdded -= OnScheduleChanged;
    }
}
