using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Ostathi.Services;

namespace Ostathi;

public class TodayLecturesViewModel : BindableObject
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

    private bool _isEmpty;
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

    private string _todayDateText = DateTime.Now.ToString("dddd، d MMMM yyyy", new CultureInfo("ar"));
    public string TodayDateText
    {
        get => _todayDateText;
        set
        {
            if (_todayDateText != value)
            {
                _todayDateText = value;
                OnPropertyChanged();
            }
        }
    }

    private string _todayCountText = "0 محاضرات";
    public string TodayCountText
    {
        get => _todayCountText;
        set
        {
            if (_todayCountText != value)
            {
                _todayCountText = value;
                OnPropertyChanged();
            }
        }
    }

    public ObservableCollection<GroupSubject> TodayGroupSubjects { get; } = new();

    public ICommand RefreshCommand { get; }
    public ICommand OpenGroupLecturesCommand { get; }

    public TodayLecturesViewModel()
    {
        RefreshCommand = new Command(async () => await LoadTodayLecturesAsync());
        OpenGroupLecturesCommand = new Command<GroupSubject>(async (gs) => await OnOpenGroupLecturesAsync(gs));

        MessengerService.LectureAdded += OnScheduleUpdated;
        _ = LoadTodayLecturesAsync();
    }

    private void OnScheduleUpdated()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _ = LoadTodayLecturesAsync();
        });
    }

    private async Task<int> ResolveCurrentTeacherIdAsync()
    {
        int teacherId = await _dbContext.Teachers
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

    public async Task LoadTodayLecturesAsync()
    {
        if (IsBusy) return;

        try
        {
            IsBusy = true;

            var now = DateTime.Now;
            var todayWeekDay = ScheduleManagementViewModel.GetCurrentWeekDay(now.DayOfWeek);
            var formattedDate = now.ToString("dddd، d MMMM yyyy", new CultureInfo("ar"));

            int teacherId = await ResolveCurrentTeacherIdAsync();
            if (teacherId <= 0)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    TodayDateText = formattedDate;
                    TodayGroupSubjects.Clear();
                    TodayCountText = "0 محاضرات";
                    IsEmpty = true;
                });
                return;
            }

            // جلب معرفات مجموعات المواد المرتبطة بالدكتور الحالي فقط
            var teacherGroupSubjectIds = await _dbContext.GroupSubjectLucters
                .AsNoTracking()
                .Where(x => x.TeacherId == teacherId && x.GroupSubjectId > 0)
                .Select(x => x.GroupSubjectId)
                .Distinct()
                .ToListAsync();

            var items = await _dbContext.GroupSubjects
                .AsNoTracking()
                .Include(gs => gs.Group)
                .Include(gs => gs.Subject)
                .Where(gs => teacherGroupSubjectIds.Contains(gs.Id)
                             && gs.Status != "Archived"
                             && gs.DayOfWeek == todayWeekDay)
                .ToListAsync();

            // تجميع العناصر الفريدة وترتيبها بـ TimeSpan في الذاكرة بعد الجلب من SQLite
            var uniqueItems = items
                .GroupBy(gs => gs.Id)
                .Select(g => g.First())
                .OrderBy(gs => gs.StartTime)
                .ToList();

            MainThread.BeginInvokeOnMainThread(() =>
            {
                TodayDateText = formattedDate;
                TodayGroupSubjects.Clear();
                foreach (var item in uniqueItems)
                {
                    TodayGroupSubjects.Add(item);
                }

                TodayCountText = $"{TodayGroupSubjects.Count} محاضرات";
                IsEmpty = TodayGroupSubjects.Count == 0;
            });
        }
        finally
        {
            MainThread.BeginInvokeOnMainThread(() => IsBusy = false);
        }
    }

    private async Task OnOpenGroupLecturesAsync(GroupSubject? groupSubject)
    {
        if (groupSubject == null || Shell.Current == null) return;

        await Shell.Current.GoToAsync(
            $"{nameof(SubjectGroupLecturesPage)}?GroupId={groupSubject.GroupId}&SubjectId={groupSubject.SubjectId}");
    }
}
