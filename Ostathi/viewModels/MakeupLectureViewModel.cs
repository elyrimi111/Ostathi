using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.Controls;

namespace Ostathi;

public class CancelledLectureItem
{
    public int GroupSubjectLectureId { get; set; }
    public int LectureId { get; set; }
    public int GroupId { get; set; }
    public int SubjectId { get; set; }
    public int LectureNumber { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public string DateText { get; set; } = "--";
    public string TimeText { get; set; } = "--:--";
    public string HallName { get; set; } = "غير محدد";
    public string NotesText { get; set; } = "محاضرة ملغاة";
}

public partial class MakeupLectureViewModel : ObservableObject
{
    private readonly AppDbContext _context;

    public ObservableCollection<CancelledLectureItem> CancelledLectures { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool _isBusy;

    public bool IsNotBusy => !IsBusy;
    public bool IsEmpty => !IsBusy && CancelledLectures.Count == 0;

    public ICommand CloseCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand ScheduleMakeupCommand { get; }

    public MakeupLectureViewModel()
        : this(CurrentSession.Instance.DbContext ?? new AppDbContext())
    {
    }

    public MakeupLectureViewModel(AppDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));

        CloseCommand = new AsyncRelayCommand(CloseAsync);
        RefreshCommand = new AsyncRelayCommand(LoadCancelledLecturesAsync);
        ScheduleMakeupCommand = new AsyncRelayCommand<CancelledLectureItem>(OnScheduleMakeupAsync);
    }

    public async Task LoadCancelledLecturesAsync()
    {
        if (IsBusy)
            return;

        try
        {
            IsBusy = true;

            var lectures = await _context.Lectures
                .AsNoTracking()
                .ToListAsync();

            var cancelledLectures = lectures
                .Where(l => IsCancelledStatus(ReadStatus(l)))
                .ToList();

            var cancelledIds = cancelledLectures.Select(l => l.Id).ToHashSet();

            var groupSubjects = await _context.GroupSubjects
                .AsNoTracking()
                .Include(gs => gs.Group)
                .Include(gs => gs.Subject)
                .ToListAsync();

            var groupSubjectsById = groupSubjects.ToDictionary(gs => gs.Id, gs => gs);

            var links = await _context.GroupSubjectLucters
                .AsNoTracking()
                .ToListAsync();

            var linksByLectureId = links
                .GroupBy(x => x.LectureId)
                .ToDictionary(g => g.Key, g => g.First());

            var items = new List<CancelledLectureItem>();

            foreach (var lec in cancelledLectures.OrderByDescending(l => l.LectureDate).ThenByDescending(l => l.Id))
            {
                linksByLectureId.TryGetValue(lec.Id, out var link);
                GroupSubject? gs = null;
                if (link != null && groupSubjectsById.TryGetValue(link.GroupSubjectId, out var foundGs))
                {
                    gs = foundGs;
                }
                else
                {
                    int gsId = ReadInt(lec, "GroupSubjectId");
                    if (gsId > 0 && groupSubjectsById.TryGetValue(gsId, out var directGs))
                        gs = directGs;
                }

                int groupId = gs?.GroupId ?? ReadInt(lec, "GroupId");
                int subjectId = gs?.SubjectId ?? ReadInt(lec, "SubjectId");

                if (groupId <= 0 && gs == null)
                    continue;

                string subjectName = gs?.Subject?.Name ?? $"مادة #{subjectId}";
                string groupName = gs?.Group?.Name ?? $"مجموعة #{groupId}";

                string dateText = lec.LectureDate != default
                    ? lec.LectureDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    : "غير محدد";

                TimeSpan startTs = gs != null && gs.StartTime != default
                    ? gs.StartTime
                    : (lec.StartTime != default ? lec.StartTime.ToTimeSpan() : TimeSpan.Zero);

                TimeSpan endTs = gs != null && gs.EndTime != default
                    ? gs.EndTime
                    : (lec.EndTime != default ? lec.EndTime.ToTimeSpan() : TimeSpan.Zero);

                string timeText = (startTs != TimeSpan.Zero || endTs != TimeSpan.Zero)
                    ? $"{startTs:hh\\:mm} - {endTs:hh\\:mm}"
                    : "--:--";

                string hall = string.IsNullOrWhiteSpace(lec.HallName) ? "غير محدد" : lec.HallName;
                int lecNum = link?.LectureNumber > 0 ? link.LectureNumber : lec.LectureNumber;
                string notes = ReadString(lec, "Notes", "Reason", "CancelReason")
                    ?? (lecNum > 0 ? $"محاضرة رقم {lecNum} ملغاة" : "محاضرة ملغاة");

                items.Add(new CancelledLectureItem
                {
                    GroupSubjectLectureId = link?.Id ?? 0,
                    LectureId = lec.Id,
                    GroupId = groupId,
                    SubjectId = subjectId,
                    LectureNumber = lecNum,
                    SubjectName = subjectName,
                    GroupName = groupName,
                    DateText = dateText,
                    TimeText = timeText,
                    HallName = hall,
                    NotesText = notes
                });
            }

            CancelledLectures.Clear();
            foreach (var item in items)
            {
                CancelledLectures.Add(item);
            }
        }
        catch (Exception ex)
        {
            if (Shell.Current != null)
            {
                await Shell.Current.DisplayAlert("خطأ", $"تعذر تحميل المحاضرات الملغاة: {ex.Message}", "موافق");
            }
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(IsEmpty));
        }
    }

    private static bool IsCancelledStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
            return false;

        string s = status.Trim();
        return s.Equals("Cancel", StringComparison.OrdinalIgnoreCase)
            || s.Equals("Cancelled", StringComparison.OrdinalIgnoreCase)
            || s.Equals("Canceled", StringComparison.OrdinalIgnoreCase)
            || s.Contains("ملغ", StringComparison.OrdinalIgnoreCase);
    }

    private static string? ReadStatus(object obj)
    {
        return ReadString(obj, "Status", "LectureStatus", "State");
    }

    private static string? ReadString(object obj, params string[] propNames)
    {
        var type = obj.GetType();
        foreach (var name in propNames)
        {
            var prop = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (prop?.GetValue(obj) is string val && !string.IsNullOrWhiteSpace(val))
                return val;
        }
        return null;
    }

    private static int ReadInt(object obj, params string[] propNames)
    {
        var type = obj.GetType();
        foreach (var name in propNames)
        {
            var prop = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (prop?.GetValue(obj) is int val)
                return val;
        }
        return 0;
    }

    private async Task OnScheduleMakeupAsync(CancelledLectureItem? item)
    {
        if (item == null || Shell.Current == null)
            return;

        await Shell.Current.GoToAsync(
            $"{nameof(AddUpdateLecturePage)}?GroupId={item.GroupId}&SubjectId={item.SubjectId}&LectureId={item.LectureId}&IsMakeup=true");
    }

    private async Task CloseAsync()
    {
        if (Shell.Current != null)
        {
            await Shell.Current.GoToAsync("..");
        }
    }
}
