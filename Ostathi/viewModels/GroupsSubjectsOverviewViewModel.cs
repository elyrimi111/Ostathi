using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Ostathi.Services;
using Ostathi.ViewModels;

namespace Ostathi;

public class GroupsSubjectsOverviewViewModel : BaseViewModel
{
    private readonly CurrentSession _session = CurrentSession.Instance;
    private readonly AppDbContext _dbContext;

    public ObservableCollection<GroupLectureSummaryItem> Items { get; } = new();

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set { _isBusy = value; OnPropertyChanged(); }
    }

    private string _statusMessage = string.Empty;
    public string StatusMessage
    {
        get => _statusMessage;
        set { _statusMessage = value; OnPropertyChanged(); }
    }

    public ICommand RefreshCommand { get; }
    public ICommand OpenGroupLecturesCommand { get; }

    public GroupsSubjectsOverviewViewModel()
    {
        _dbContext = _session.DbContext;

        RefreshCommand = new Command(async () => await LoadAsync());
        OpenGroupLecturesCommand = new Command<GroupLectureSummaryItem>(async (item) => await NavigateToLecturesAsync(item));

        MessengerService.LectureAdded += OnScheduleChanged;
    }

    private void OnScheduleChanged()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _ = LoadAsync();
        });
    }

    private async Task<int> ResolveCurrentTeacherIdAsync()
    {
        await _session.LoadSessionAsync();

        if (_session.TeacherId > 0)
            return _session.TeacherId;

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

    public async Task LoadAsync()
    {
        if (IsBusy) return;

        try
        {
            IsBusy = true;
            StatusMessage = string.Empty;

            int teacherId = await ResolveCurrentTeacherIdAsync();
            if (teacherId <= 0)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    Items.Clear();
                    StatusMessage = "لا يوجد مدرس مرتبط أو بيانات مجموعات حالياً.";
                });
                return;
            }

            var links = await _dbContext.GroupSubjectLucters
                .AsNoTracking()
                .Where(x => x.TeacherId == teacherId)
                .ToListAsync();

            var gsIds = links
                .Select(x => x.GroupSubjectId)
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            var groupSubjects = await _dbContext.GroupSubjects
                .AsNoTracking()
                .Include(gs => gs.Group)
                .Include(gs => gs.Subject)
                .Where(gs => gsIds.Contains(gs.Id))
                .OrderBy(gs => gs.Id)
                .ToListAsync();

            var lectureIds = links
                .Select(x => x.LectureId)
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            var lectures = await _dbContext.Lectures
                .AsNoTracking()
                .Where(l => lectureIds.Contains(l.Id))
                .ToListAsync();

            var lecturesById = lectures.ToDictionary(l => l.Id, l => l);

            var list = groupSubjects.Select(gs =>
            {
                var gsLinks = links
                    .Where(x => x.GroupSubjectId == gs.Id)
                    .ToList();

                int linkedTaken = gsLinks.Count(x => x.IsTaken);
                int taken = gs.TakenLecturesCount > 0 ? gs.TakenLecturesCount : linkedTaken;
                int total = Math.Max(gsLinks.Count, taken);
                int rem = Math.Max(0, total - taken);

                var nextLink = gsLinks
                    .Where(x => !x.IsTaken)
                    .OrderBy(x => x.LectureNumber)
                    .ThenBy(x => x.Id)
                    .FirstOrDefault();

                string nextSummary = "تم إنهاء جميع المحاضرات";
                if (nextLink != null)
                {
                    lecturesById.TryGetValue(nextLink.LectureId, out var nextLec);
                    int num = nextLink.LectureNumber > 0
                        ? nextLink.LectureNumber
                        : (nextLec?.LectureNumber ?? 0);

                    string hall = !string.IsNullOrWhiteSpace(nextLec?.HallName)
                        ? nextLec.HallName
                        : "قاعة غير محددة";

                    nextSummary = num > 0
                        ? $"القادمة: محاضرة {num} • {hall}"
                        : $"القادمة: محاضرة مجدولة • {hall}";
                }

                return new GroupLectureSummaryItem
                {
                    GroupSubjectId = gs.Id,
                    GroupId = gs.GroupId,
                    SubjectId = gs.SubjectId,
                    GroupName = gs.Group?.Name ?? $"مجموعة #{gs.GroupId}",
                    SubjectName = gs.Subject?.Name ?? $"مادة #{gs.SubjectId}",
                    Status = gs.Status,
                    Notes = gs.Notes,
                    TotalLectures = total,
                    TakenLectures = taken,
                    RemainingLectures = rem,
                    NextLectureSummary = nextSummary
                };
            }).ToList();

            MainThread.BeginInvokeOnMainThread(() =>
            {
                Items.Clear();
                foreach (var item in list)
                    Items.Add(item);

                if (Items.Count == 0)
                    StatusMessage = "لا توجد مجموعات أو مواد مسجلة لهذا المدرس.";
            });
        }
        catch (Exception ex)
        {
            var err = ex.InnerException?.Message ?? ex.Message;
            MainThread.BeginInvokeOnMainThread(() =>
            {
                StatusMessage = $"تعذر التحميل: {err}";
            });
        }
        finally
        {
            MainThread.BeginInvokeOnMainThread(() => IsBusy = false);
        }
    }

    private async Task NavigateToLecturesAsync(GroupLectureSummaryItem? item)
    {
        if (item == null || Shell.Current == null) return;

        await Shell.Current.GoToAsync(
            $"{nameof(SubjectGroupLecturesPage)}?GroupId={item.GroupId}&SubjectId={item.SubjectId}");
    }

    public void Cleanup()
    {
        MessengerService.LectureAdded -= OnScheduleChanged;
    }
}
