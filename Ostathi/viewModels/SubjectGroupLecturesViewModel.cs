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

namespace Ostathi.ViewModels
{
    public class SubjectGroupLectureDisplayItem : BaseViewModel
    {
        public Lecture Lecture { get; set; } = null!;
        public int GroupSubjectLectureId { get; set; }
        public int Id => Lecture.Id;
        public int LectureNumber => Lecture.LectureNumber;
        public string HallName => Lecture.HallName;
        public DateTime LectureDate => Lecture.LectureDate;
        public TimeOnly StartTime => Lecture.StartTime;
        public TimeOnly EndTime => Lecture.EndTime;
        public string ArabicDayName { get; set; } = string.Empty;

        private bool _isTaken;
        public bool IsTaken
        {
            get => _isTaken;
            set
            {
                if (SetProperty(ref _isTaken, value))
                {
                    OnPropertyChanged(nameof(TakenStatusText));
                }
            }
        }

        private bool _isLectureClickable;
        public bool IsLectureClickable
        {
            get => _isLectureClickable;
            set => SetProperty(ref _isLectureClickable, value);
        }

        public string TakenStatusText => IsTaken ? "تم أخذها" : "لم تُؤخذ";
    }

    [QueryProperty(nameof(GroupId), nameof(GroupId))]
    [QueryProperty(nameof(SubjectId), nameof(SubjectId))]
    public class SubjectGroupLecturesViewModel : BaseViewModel
    {
        private readonly AppDbContext _dbContext;
        private readonly LucterService _lecturesService;

        private int _currentGroupSubjectId;
        private bool _isLoadingData;

        private int _groupId;
        public int GroupId
        {
            get => _groupId;
            set
            {
                if (_groupId != value)
                {
                    _groupId = value;
                    OnPropertyChanged();
                    if (_groupId > 0 && SubjectId > 0)
                    {
                        _ = LoadDataAsync();
                    }
                }
            }
        }

        private int _subjectId;
        public int SubjectId
        {
            get => _subjectId;
            set
            {
                if (_subjectId != value)
                {
                    _subjectId = value;
                    OnPropertyChanged();
                    if (GroupId > 0 && _subjectId > 0)
                    {
                        _ = LoadDataAsync();
                    }
                }
            }
        }

        private string _groupName = "Loading...";
        public string GroupName
        {
            get => _groupName;
            set => SetProperty(ref _groupName, value);
        }

        private string _subjectName = "Loading...";
        public string SubjectName
        {
            get => _subjectName;
            set => SetProperty(ref _subjectName, value);
        }

        private int _untakenLecturesCount;
        public int UntakenLecturesCount
        {
            get => _untakenLecturesCount;
            set => SetProperty(ref _untakenLecturesCount, value);
        }

        public ObservableCollection<SubjectGroupLectureDisplayItem> LecturesList { get; } = new();

        private SubjectGroupLectureDisplayItem? _selectedLecture;
        public SubjectGroupLectureDisplayItem? SelectedLecture
        {
            get => _selectedLecture;
            set
            {
                if (value == null)
                {
                    SetProperty(ref _selectedLecture, null);
                    return;
                }

                if (!value.IsLectureClickable)
                {
                    SetProperty(ref _selectedLecture, null);
                    return;
                }

                SetProperty(ref _selectedLecture, value);
                _ = NavigateToEditLectureAsync(value);
                SelectedLecture = null;
            }
        }

        public ICommand EditLectureCommand { get; }
        public ICommand DeleteLectureCommand { get; }
        public ICommand ToggleTakenCommand { get; }
        public ICommand RefreshCommand { get; }

        public SubjectGroupLecturesViewModel(AppDbContext dbContext, LucterService lecturesService)
        {
            _dbContext = dbContext;
            _lecturesService = lecturesService;

            EditLectureCommand = new Command<SubjectGroupLectureDisplayItem>(async (item) => await NavigateToEditLectureAsync(item));
            DeleteLectureCommand = new Command<SubjectGroupLectureDisplayItem>(async (item) => await DeleteLectureAsync(item));
            ToggleTakenCommand = new Command<SubjectGroupLectureDisplayItem>(async (item) => await ToggleTakenAsync(item));
            RefreshCommand = new Command(async () => await LoadDataAsync());
        }

        private static string GetDetailedErrorMessage(Exception ex)
        {
            var messages = new List<string>();
            Exception? current = ex;
            while (current != null)
            {
                if (!string.IsNullOrWhiteSpace(current.Message))
                {
                    messages.Add(current.Message);
                }
                current = current.InnerException;
            }
            return string.Join(" -> ", messages.Distinct());
        }

        // يحسب عدد المحاضرات غير المأخوذة ويجعل فقط أول محاضرة غير مأخوذة متاحة للضغط (إضافةً للمأخوذة مسبقاً).
        private void RecalculateLecturesClickableState()
        {
            int untakenCount = 0;
            SubjectGroupLectureDisplayItem? firstUntaken = null;

            foreach (var lectureItem in LecturesList)
            {
                if (!lectureItem.IsTaken)
                {
                    untakenCount++;
                    firstUntaken ??= lectureItem;
                }
            }

            UntakenLecturesCount = untakenCount;

            foreach (var lectureItem in LecturesList)
            {
                lectureItem.IsLectureClickable = lectureItem.IsTaken || lectureItem == firstUntaken;
            }
        }

        private async Task<int> ResolveTeacherIdAsync(int groupSubjectId)
        {
            var existingLinkTeacherId = await _dbContext.GroupSubjectLucters
                .AsNoTracking()
                .Where(x => x.GroupSubjectId == groupSubjectId && x.TeacherId > 0)
                .Select(x => (int?)x.TeacherId)
                .FirstOrDefaultAsync();

            if (existingLinkTeacherId.HasValue && existingLinkTeacherId.Value > 0)
            {
                return existingLinkTeacherId.Value;
            }

            var groupSubject = await _dbContext.GroupSubjects
                .AsNoTracking()
                .FirstOrDefaultAsync(gs => gs.Id == groupSubjectId);

            var teacherIdProp = groupSubject?.GetType().GetProperty("TeacherId");
            if (teacherIdProp?.GetValue(groupSubject) is int gsTeacherId && gsTeacherId > 0)
            {
                return gsTeacherId;
            }

            return await _dbContext.Teachers
                .AsNoTracking()
                .OrderBy(t => t.Id)
                .Select(t => t.Id)
                .FirstOrDefaultAsync();
        }

        // Load group/subject info, ensure default lectures exist, and populate the display list.
        public async Task LoadDataAsync()
        {
            if (GroupId <= 0 || SubjectId <= 0 || _isLoadingData) return;

            try
            {
                _isLoadingData = true;
                IsBusy = true;

                var group = await _dbContext.Groups
                    .AsNoTracking()
                    .FirstOrDefaultAsync(g => g.Id == GroupId);
                if (group != null)
                {
                    GroupName = group.Name;
                }

                var subject = await _dbContext.Subjects
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Id == SubjectId);
                SubjectName = subject?.Name ?? string.Empty;

                var groupSubject = await _dbContext.GroupSubjects
                    .AsNoTracking()
                    .FirstOrDefaultAsync(gs => gs.GroupId == GroupId && gs.SubjectId == SubjectId);

                if (groupSubject == null)
                {
                    _currentGroupSubjectId = 0;
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        LecturesList.Clear();
                        UntakenLecturesCount = 0;
                    });
                    return;
                }

                _currentGroupSubjectId = groupSubject.Id;

                await _lecturesService.GenerateDefaultLecturesAsync(groupSubject.Id);

                var filteredLectures = await _lecturesService.GetLecturesByGroupSubjectIdAsync(groupSubject.Id);

                var links = await _dbContext.GroupSubjectLucters
                    .AsNoTracking()
                    .Where(x => x.GroupSubjectId == groupSubject.Id)
                    .ToListAsync();

                var linksByLectureId = links.ToDictionary(x => x.LectureId, x => x);

                var displayItems = filteredLectures
                    .Where(l => !l.IsCancelled)
                    .OrderBy(l => l.LectureNumber)
                    .ThenBy(l => l.LectureDate)
                    .Select(lecture =>
                    {
                        linksByLectureId.TryGetValue(lecture.Id, out var link);
                        return new SubjectGroupLectureDisplayItem
                        {
                            Lecture = lecture,
                            GroupSubjectLectureId = link?.Id ?? 0,
                            ArabicDayName = ScheduleManagementViewModel.ToArabicDayName(lecture.DayOfWeek),
                            IsTaken = link?.IsTaken ?? false
                        };
                    })
                    .ToList();

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    LecturesList.Clear();
                    foreach (var item in displayItems)
                    {
                        LecturesList.Add(item);
                    }
                    RecalculateLecturesClickableState();
                });
            }
            catch (Exception ex)
            {
                if (Shell.Current != null)
                {
                    await Shell.Current.DisplayAlert("Error", $"Failed to load lectures: {GetDetailedErrorMessage(ex)}", "OK");
                }
            }
            finally
            {
                IsBusy = false;
                _isLoadingData = false;
            }
        }

        // Toggle whether a lecture has been taken and persist it in GroupSubjectLucters.
        private async Task ToggleTakenAsync(SubjectGroupLectureDisplayItem? item)
        {
            if (item == null || _currentGroupSubjectId <= 0) return;

            try
            {
                bool nextState = !item.IsTaken;

                var link = await _dbContext.GroupSubjectLucters
                    .FirstOrDefaultAsync(x => x.GroupSubjectId == _currentGroupSubjectId && x.LectureId == item.Id);

                if (link != null)
                {
                    link.IsTaken = nextState;
                    link.LectureNumber = item.LectureNumber;
                }
                else
                {
                    int teacherId = await ResolveTeacherIdAsync(_currentGroupSubjectId);
                    if (teacherId <= 0)
                    {
                        if (Shell.Current != null)
                        {
                            await Shell.Current.DisplayAlert("تنبيه", "يجب إضافة مدرس أولاً لربط المحاضرة به.", "موافق");
                        }
                        return;
                    }

                    link = new GroupSubjectLucters
                    {
                        GroupSubjectId = _currentGroupSubjectId,
                        LectureId = item.Id,
                        TeacherId = teacherId,
                        LectureNumber = item.LectureNumber,
                        IsTaken = nextState
                    };
                    _dbContext.GroupSubjectLucters.Add(link);
                }

                await _dbContext.SaveChangesAsync();
                MessengerService.NotifyLectureAdded();

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    item.GroupSubjectLectureId = link.Id;
                    item.IsTaken = nextState;
                    RecalculateLecturesClickableState();
                });
            }
            catch (Exception ex)
            {
                if (Shell.Current != null)
                {
                    await Shell.Current.DisplayAlert("خطأ", $"تعذر تحديث حالة المحاضرة: {GetDetailedErrorMessage(ex)}", "موافق");
                }
            }
        }

        private async Task NavigateToEditLectureAsync(SubjectGroupLectureDisplayItem? item)
        {
            if (item == null || Shell.Current == null) return;
            await Shell.Current.GoToAsync(
                $"{nameof(LectureDetailsPage)}?LectureId={item.Id}&GroupSubjectLectureId={item.GroupSubjectLectureId}");
        }

        private async Task DeleteLectureAsync(SubjectGroupLectureDisplayItem? item)
        {
            if (item == null || Shell.Current == null) return;

            bool confirm = await Shell.Current.DisplayAlert(
                "Confirm Delete",
                "Are you sure you want to delete this lecture?",
                "Yes",
                "Cancel");

            if (confirm)
            {
                try
                {
                    var relatedLinks = await _dbContext.GroupSubjectLucters
                        .Where(x => x.LectureId == item.Id)
                        .ToListAsync();

                    if (relatedLinks.Count > 0)
                    {
                        _dbContext.GroupSubjectLucters.RemoveRange(relatedLinks);
                        await _dbContext.SaveChangesAsync();
                    }

                    await _lecturesService.DeleteLectureAsync(item.Lecture);
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        LecturesList.Remove(item);
                        RecalculateLecturesClickableState();
                    });
                }
                catch (Exception ex)
                {
                    await Shell.Current.DisplayAlert("Error", $"Failed to delete: {GetDetailedErrorMessage(ex)}", "OK");
                }
            }
        }
    }
}
