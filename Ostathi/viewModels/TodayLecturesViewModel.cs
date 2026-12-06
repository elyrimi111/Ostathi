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

public class TodayLectureRowItem
{
    public int GroupSubjectLectureId { get; set; }
    public int LectureId { get; set; }
    public int GroupSubjectId { get; set; }
    public int GroupId { get; set; }
    public int SubjectId { get; set; }
    public int LectureNumber { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public string HallName { get; set; } = "غير محدد";
    public string TimeRange { get; set; } = "--:--";
    public bool IsTaken { get; set; }

    public string StatusText => IsTaken ? "مكتمل" : "لم تُؤخذ";
    public Color StatusTextColor => IsTaken
        ? Color.FromArgb("#A3E635")
        : Color.FromArgb("#FACC15");
    public Color StatusBadgeBackground => IsTaken
        ? Color.FromArgb("#1A2E1A")
        : Color.FromArgb("#2E2814");
}

public class TodayLecturesViewModel : BindableObject
{
    private readonly CurrentSession _session = CurrentSession.Instance;
    private readonly AppDbContext _dbContext;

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

    public ObservableCollection<TodayLectureRowItem> TodayLectures { get; } = new();

    public ICommand RefreshCommand { get; }
    public ICommand OpenLectureDetailsCommand { get; }

    public TodayLecturesViewModel()
    {
        _dbContext = _session.DbContext;

        RefreshCommand = new Command(async () => await LoadTodayLecturesAsync());
        OpenLectureDetailsCommand = new Command<TodayLectureRowItem>(async (item) => await OnOpenLectureDetailsAsync(item));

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

    public async Task LoadTodayLecturesAsync()
    {
        if (IsBusy) return;

        try
        {
            IsBusy = true;

            var now = DateTime.Now;
            var today = now.Date;
            var tomorrow = today.AddDays(1);
            var todayWeekDay = ScheduleManagementViewModel.GetCurrentWeekDay(now.DayOfWeek);
            var formattedDate = now.ToString("dddd، d MMMM yyyy", new CultureInfo("ar"));

            await _session.LoadSessionAsync();

            // 1. جلب مجموعات المواد النشطة
            var allGroupSubjects = await _dbContext.GroupSubjects
                .AsNoTracking()
                .Include(gs => gs.Group)
                .Include(gs => gs.Subject)
                .Where(gs => gs.Status != "Archived")
                .ToListAsync();

            // 2. فلترة مجموعات المواد الخاصة بيوم التدريس الحالي
            var todayGroupSubjects = allGroupSubjects
                .Where(gs => gs.DayOfWeek == todayWeekDay)
                .OrderBy(gs => gs.StartTime)
                .ToList();

            var todayGroupSubjectIds = todayGroupSubjects
                .Select(gs => gs.Id)
                .Distinct()
                .ToList();

            if (todayGroupSubjectIds.Count == 0)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    TodayDateText = formattedDate;
                    TodayLectures.Clear();
                    TodayCountText = "0 محاضرات";
                    IsEmpty = true;
                });
                return;
            }

            // 3. جلب روابط ومحاضرات مجموعات المواد الخاصة باليوم بمعرف GroupSubjectId
            var groupSubjectLectures = await _dbContext.GroupSubjectLucters
                .AsNoTracking()
                .Include(x => x.Lecture)
                .Where(x => todayGroupSubjectIds.Contains(x.GroupSubjectId))
                .ToListAsync();

            var groupLectures = await _dbContext.Lectures
                .AsNoTracking()
                .Where(l => todayGroupSubjectIds.Contains(l.GroupSubjectId) && !l.IsCancelled)
                .ToListAsync();

            var resultItems = new List<TodayLectureRowItem>();

            foreach (var gs in todayGroupSubjects)
            {
                var gsLinks = groupSubjectLectures
                    .Where(x => x.GroupSubjectId == gs.Id)
                    .ToList();

                var gsLectures = groupLectures
                    .Where(l => l.GroupSubjectId == gs.Id)
                    .ToList();

                // محاولة إيجاد السجل المربوط بتاريخ اليوم أولاً ليبقى ثابتاً حتى بعد تحويله إلى مأخوذ
                var matchingLink = gsLinks
                    .Where(x =>
                        (x.LectureDate != default && x.LectureDate.Date == today) ||
                        (x.Lecture != null && x.Lecture.LectureDate.Date == today))
                    .OrderBy(x => x.IsTaken ? 1 : 0)
                    .ThenBy(x => x.LectureNumber > 0 ? x.LectureNumber : x.Lecture?.LectureNumber ?? int.MaxValue)
                    .ThenBy(x => x.Id)
                    .FirstOrDefault();

                if (matchingLink == null)
                {
                    // إذا لم يكن هناك تاريخ مطابق لليوم، نختار المحاضرة التالية (المأخوذة + 1) أو أول غير مأخوذة
                    int takenCount = gs.TakenLecturesCount > 0
                        ? gs.TakenLecturesCount
                        : gsLinks.Count(x => x.IsTaken);

                    int targetLectureNumber = takenCount + 1;

                    matchingLink = gsLinks
                        .FirstOrDefault(x =>
                            (x.LectureNumber > 0 ? x.LectureNumber : x.Lecture?.LectureNumber ?? 0) == targetLectureNumber)
                        ?? gsLinks
                            .Where(x => !x.IsTaken)
                            .OrderBy(x => x.LectureNumber > 0 ? x.LectureNumber : x.Lecture?.LectureNumber ?? int.MaxValue)
                            .ThenBy(x => x.Id)
                            .FirstOrDefault()
                        ?? gsLinks
                            .OrderBy(x => x.LectureNumber > 0 ? x.LectureNumber : x.Lecture?.LectureNumber ?? int.MaxValue)
                            .ThenBy(x => x.Id)
                            .FirstOrDefault();
                }

                var matchingLecture = matchingLink?.Lecture
                    ?? gsLectures.FirstOrDefault(l =>
                        matchingLink != null &&
                        l.LectureNumber == (matchingLink.LectureNumber > 0 ? matchingLink.LectureNumber : 0))
                    ?? gsLectures.FirstOrDefault(l => l.LectureDate.Date == today)
                    ?? gsLectures.OrderBy(l => l.LectureNumber).ThenBy(l => l.Id).FirstOrDefault();

                if (matchingLink == null && matchingLecture == null)
                    continue;

                TimeSpan startTime = gs.StartTime != default
                    ? gs.StartTime
                    : (matchingLecture != null && matchingLecture.StartTime != default
                        ? matchingLecture.StartTime.ToTimeSpan()
                        : TimeSpan.Zero);

                TimeSpan endTime = gs.EndTime != default
                    ? gs.EndTime
                    : (matchingLecture != null && matchingLecture.EndTime != default
                        ? matchingLecture.EndTime.ToTimeSpan()
                        : TimeSpan.Zero);

                string timeRange = (startTime != TimeSpan.Zero || endTime != TimeSpan.Zero)
                    ? $"{startTime:hh\\:mm} - {endTime:hh\\:mm}"
                    : "--:--";

                int displayLectureNumber = matchingLink?.LectureNumber > 0
                    ? matchingLink.LectureNumber
                    : (matchingLecture?.LectureNumber ?? 1);

                string hall = string.IsNullOrWhiteSpace(matchingLecture?.HallName)
                    ? "غير محدد"
                    : matchingLecture!.HallName;

                resultItems.Add(new TodayLectureRowItem
                {
                    GroupSubjectLectureId = matchingLink?.Id ?? 0,
                    LectureId = matchingLecture?.Id ?? matchingLink?.LectureId ?? 0,
                    GroupSubjectId = gs.Id,
                    GroupId = gs.GroupId,
                    SubjectId = gs.SubjectId,
                    LectureNumber = displayLectureNumber,
                    SubjectName = gs.Subject?.Name ?? $"مادة #{gs.SubjectId}",
                    GroupName = gs.Group?.Name ?? $"مجموعة #{gs.GroupId}",
                    HallName = hall,
                    TimeRange = timeRange,
                    IsTaken = matchingLink?.IsTaken ?? false
                });
            }

            MainThread.BeginInvokeOnMainThread(() =>
            {
                TodayDateText = formattedDate;
                TodayLectures.Clear();
                foreach (var item in resultItems)
                {
                    TodayLectures.Add(item);
                }

                TodayCountText = $"{TodayLectures.Count} محاضرات";
                IsEmpty = TodayLectures.Count == 0;
            });
        }
        finally
        {
            MainThread.BeginInvokeOnMainThread(() => IsBusy = false);
        }
    }

    private async Task OnOpenLectureDetailsAsync(TodayLectureRowItem? item)
    {
        if (item == null || Shell.Current == null) return;

        if (item.LectureId > 0)
        {
            await Shell.Current.GoToAsync(
                $"{nameof(LectureDetailsPage)}?LectureId={item.LectureId}&GroupSubjectLectureId={item.GroupSubjectLectureId}");
            return;
        }

        await Shell.Current.GoToAsync(
            $"{nameof(SubjectGroupLecturesPage)}?GroupId={item.GroupId}&SubjectId={item.SubjectId}");
    }
}
