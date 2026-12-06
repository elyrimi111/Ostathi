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
using Ostathi.ViewModels;

namespace Ostathi
{
    public class TodayLectureCardItem
    {
        public int GroupSubjectLectureId { get; set; }
        public int LectureId { get; set; }
        public int GroupId { get; set; }
        public int SubjectId { get; set; }
        public string SubjectName { get; set; } = string.Empty;
        public string GroupName { get; set; } = string.Empty;
        public string LectureTime { get; set; } = "--:--";
        public string Location { get; set; } = "غير محدد";
        public string StatusText { get; set; } = "قادمة";
        public Color StatusColor { get; set; } = Colors.Gold;
    }

    public class AcademicAlertCardItem
    {
        public string Id { get; set; } = string.Empty;
        public string Icon { get; set; } = "⚠️";
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Route { get; set; } = string.Empty;
    }

    public partial class GroupLectureSummaryItem
    {
        public int GroupSubjectId { get; set; }
        public int GroupId { get; set; }
        public int SubjectId { get; set; }
        public string GroupName { get; set; } = string.Empty;
        public string SubjectName { get; set; } = string.Empty;
        public string Status { get; set; } = "Active";
        public string? Notes { get; set; }
        public int TotalLectures { get; set; }
        public int TakenLectures { get; set; }
        public int RemainingLectures { get; set; }
        public int StudentsCount { get; set; }
        public string NextLectureSummary { get; set; } = "لا توجد محاضرات متبقية";

        public string ProgressText => $"{TakenLectures} / {TotalLectures} مأخوذة";
        public string RemainingText => $"المتبقي: {RemainingLectures} محاضرات";
        public bool HasNotes => !string.IsNullOrWhiteSpace(Notes);
    }

    public class HomeViewModel : BaseViewModel
    {
        private readonly CurrentSession _session = CurrentSession.Instance;
        private readonly AppDbContext _dbContext;
        private readonly GroupSubjectLuctersService _groupSubjectLuctersService;

        #region Header & Summary Properties

        private string _doctorNameText = string.Empty;
        public string DoctorNameText
        {
            get => _doctorNameText;
            set { _doctorNameText = value; OnPropertyChanged(); }
        }

        private string _academicYearText = string.Empty;
        public string AcademicYearText
        {
            get => _academicYearText;
            set { _academicYearText = value; OnPropertyChanged(); }
        }

        private string _semesterText = string.Empty;
        public string SemesterText
        {
            get => _semesterText;
            set { _semesterText = value; OnPropertyChanged(); }
        }

        private string _termStartDateText = "--/--/----";
        public string TermStartDateText
        {
            get => _termStartDateText;
            set { _termStartDateText = value; OnPropertyChanged(); }
        }

        private string _termEndDateText = "--/--/----";
        public string TermEndDateText
        {
            get => _termEndDateText;
            set { _termEndDateText = value; OnPropertyChanged(); }
        }

        private string _semesterRangeText = "الفترة: --/--/---- - --/--/----";
        public string SemesterRangeText
        {
            get => _semesterRangeText;
            set { _semesterRangeText = value; OnPropertyChanged(); }
        }

        private string _specialEducationText = string.Empty;
        public string SpecialEducationText
        {
            get => _specialEducationText;
            set { _specialEducationText = value; OnPropertyChanged(); }
        }

        private string _semesterElapsedText = "مضى: 0 أسبوع";
        public string SemesterElapsedText
        {
            get => _semesterElapsedText;
            set { _semesterElapsedText = value; OnPropertyChanged(); }
        }

        private string _semesterRemainingText = "المتبقي: 0 أسبوع";
        public string SemesterRemainingText
        {
            get => _semesterRemainingText;
            set { _semesterRemainingText = value; OnPropertyChanged(); }
        }

        private double _semesterProgress;
        public double SemesterProgress
        {
            get => _semesterProgress;
            set { _semesterProgress = value; OnPropertyChanged(); }
        }

        private string _todayDateText = DateTime.Now.ToString("dddd، d MMMM yyyy", new CultureInfo("ar"));
        public string TodayDateText
        {
            get => _todayDateText;
            set { _todayDateText = value; OnPropertyChanged(); }
        }

        private string _currentTimeText = DateTime.Now.ToString("hh:mm tt", new CultureInfo("ar"));
        public string CurrentTimeText
        {
            get => _currentTimeText;
            set { _currentTimeText = value; OnPropertyChanged(); }
        }

        private bool _hasUnreadNotifications;
        public bool HasUnreadNotifications
        {
            get => _hasUnreadNotifications;
            set { _hasUnreadNotifications = value; OnPropertyChanged(); }
        }

        private int _todayLecturesCount;
        public int TodayLecturesCount
        {
            get => _todayLecturesCount;
            set { _todayLecturesCount = value; OnPropertyChanged(); }
        }

        private int _todayTakenCount;
        public int TodayTakenCount
        {
            get => _todayTakenCount;
            set { _todayTakenCount = value; OnPropertyChanged(); }
        }

        private int _completedTodayLectures;
        public int CompletedTodayLectures
        {
            get => _completedTodayLectures;
            set { _completedTodayLectures = value; OnPropertyChanged(); }
        }

        private int _remainingTodayLectures;
        public int RemainingTodayLectures
        {
            get => _remainingTodayLectures;
            set { _remainingTodayLectures = value; OnPropertyChanged(); }
        }

        private string _todayProgressSummaryText = "مأخوذ: 0 من 0 • متبقي: 0";
        public string TodayProgressSummaryText
        {
            get => _todayProgressSummaryText;
            set { _todayProgressSummaryText = value; OnPropertyChanged(); }
        }

        private string _upcomingLecturesStartText = "القادمة: لا توجد محاضرات قادمة";
        public string UpcomingLecturesStartText
        {
            get => _upcomingLecturesStartText;
            set { _upcomingLecturesStartText = value; OnPropertyChanged(); }
        }

        private string _lastLectureEndText = "نهاية آخر محاضرة: --:--";
        public string LastLectureEndText
        {
            get => _lastLectureEndText;
            set { _lastLectureEndText = value; OnPropertyChanged(); }
        }

        private int _pendingGradingCount;
        public int PendingGradingCount
        {
            get => _pendingGradingCount;
            set { _pendingGradingCount = value; OnPropertyChanged(); }
        }

        private int _makeupLecturesCount;
        public int MakeupLecturesCount
        {
            get => _makeupLecturesCount;
            set { _makeupLecturesCount = value; OnPropertyChanged(); }
        }

        private int _auditLogsCount;
        public int AuditLogsCount
        {
            get => _auditLogsCount;
            set { _auditLogsCount = value; OnPropertyChanged(); }
        }

        public ObservableCollection<TodayLectureCardItem> TodayLectures { get; } = new();
        public ObservableCollection<AcademicAlertCardItem> AcademicAlerts { get; } = new();

        private bool _hasAcademicAlerts;
        public bool HasAcademicAlerts
        {
            get => _hasAcademicAlerts;
            set { _hasAcademicAlerts = value; OnPropertyChanged(); }
        }

        public ObservableCollection<GroupLectureSummaryItem> LectureGroups { get; } = new();

        #endregion

        #region Commands

        public ICommand OpenNotificationsCommand { get; }
        public ICommand OpenTodayLecturesCommand { get; }
        public ICommand OpenWeeklyScheduleCommand { get; }
        public ICommand OpenLectureDetailsCommand { get; }
        public ICommand OpenAcademicAlertsCommand { get; }
        public ICommand OpenAlertCommand { get; }
        public ICommand OpenGroupsOverviewCommand { get; }
        public ICommand OpenGroupLecturesCommand { get; }
        public ICommand CreateAssignmentCommand { get; }
        public ICommand OpenMakeupLecturesCommand { get; }
        public ICommand OpenAuditLogsCommand { get; }
        public ICommand RefreshHomeCommand { get; }

        #endregion

        public HomeViewModel()
        {
            _dbContext = _session.DbContext;
            _groupSubjectLuctersService = new GroupSubjectLuctersService(_dbContext);

            SyncFromSession();

            OpenNotificationsCommand = new Command(async () => await OnOpenNotificationsAsync());
            OpenTodayLecturesCommand = new Command(async () => await OnOpenTodayLecturesAsync());
            OpenWeeklyScheduleCommand = new Command(async () => await OnOpenWeeklyScheduleAsync());
            OpenLectureDetailsCommand = new Command<object?>(async (param) => await OnOpenLectureDetailsAsync(param));
            OpenAcademicAlertsCommand = new Command(async () => await OnOpenAcademicAlertsAsync());
            OpenAlertCommand = new Command<AcademicAlertCardItem>(async (alert) => await OnOpenAlertAsync(alert));
            OpenGroupsOverviewCommand = new Command(async () => await OnOpenGroupsOverviewAsync());
            OpenGroupLecturesCommand = new Command<GroupLectureSummaryItem>(async (item) => await OnOpenGroupLecturesAsync(item));
            CreateAssignmentCommand = new Command(async () => await OnCreateAssignmentAsync());
            OpenMakeupLecturesCommand = new Command(async () => await OnOpenMakeupLecturesAsync());
            OpenAuditLogsCommand = new Command(async () => await OnOpenAuditLogsAsync());
            RefreshHomeCommand = new Command(async () => await LoadHomeDataAsync());

            MessengerService.LectureAdded += OnLectureAdded;

            _ = LoadHomeDataAsync();
        }

        private void SyncFromSession()
        {
            DoctorNameText = _session.LecturerName;
            AcademicYearText = _session.AcademicYear;
            SemesterText = _session.Semester;
            SpecialEducationText = _session.IsSpecialEducationEnabled ? "مفعّل" : "غير مفعّل";
        }

        public void SetMakeupLecturesCount(int count)
        {
            MakeupLecturesCount = Math.Max(0, count);
        }

        public void SetAuditLogsCount(int count)
        {
            AuditLogsCount = Math.Max(0, count);
        }

        private void OnLectureAdded()
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                _ = LoadHomeDataAsync();
            });
        }

        private async Task ApplyAcademicTermAsync(DateTime today)
        {
            var period = await AcademicTermHelper.GetCurrentPeriodAsync(_dbContext, today);

            if (!string.IsNullOrWhiteSpace(period.AcademicYear))
                AcademicYearText = period.AcademicYear;

            if (!string.IsNullOrWhiteSpace(period.SemesterName))
                SemesterText = period.SemesterName;

            TermStartDateText = period.StartDateText;
            TermEndDateText = period.EndDateText;
            SemesterRangeText = $"{period.SemesterName} ({period.RangeText})";
            SemesterElapsedText = period.ElapsedText;
            SemesterRemainingText = period.RemainingText;
            SemesterProgress = period.Progress;
        }

        private async Task<(int TeacherId, string DoctorName)> ResolveCurrentTeacherAsync()
        {
            await _session.LoadSessionAsync();

            if (_session.TeacherId > 0)
            {
                return (_session.TeacherId, _session.LecturerName);
            }

            var teacher = await _dbContext.Teachers
                .AsNoTracking()
                .OrderBy(t => t.Id)
                .FirstOrDefaultAsync();

            if (teacher != null)
            {
                _session.CurrentTeacher = teacher;
                var name = !string.IsNullOrWhiteSpace(_session.LecturerName)
                    ? _session.LecturerName
                    : (teacher.Name ?? string.Empty);
                return (teacher.Id, name);
            }

            int fallbackTeacherId = await _dbContext.GroupSubjectLucters
                .AsNoTracking()
                .Where(x => x.TeacherId > 0)
                .OrderBy(x => x.Id)
                .Select(x => x.TeacherId)
                .FirstOrDefaultAsync();

            return (fallbackTeacherId, _session.LecturerName);
        }

        private async Task<(int PendingCount, int TotalDoctorAssignmentsCount)> CountDoctorAssignmentsAsync(
            DateTime today,
            int teacherId,
            HashSet<int> teacherGroupSubjectIds)
        {
            var dbSetProp = _dbContext.GetType().GetProperty("Assignments");
            if (dbSetProp?.GetValue(_dbContext) is not IQueryable queryable)
            {
                return (0, 0);
            }

            var listMethod = typeof(EntityFrameworkQueryableExtensions)
                .GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(m => m.Name == nameof(EntityFrameworkQueryableExtensions.ToListAsync) && m.GetParameters().Length == 2);

            if (listMethod == null)
            {
                return (0, 0);
            }

            var genericToList = listMethod.MakeGenericMethod(queryable.ElementType);
            if (genericToList.Invoke(null, new object[] { queryable, CancellationToken.None }) is not Task taskObj)
            {
                return (0, 0);
            }

            await taskObj.ConfigureAwait(false);

            var resultProp = taskObj.GetType().GetProperty("Result");
            if (resultProp?.GetValue(taskObj) is not IEnumerable rawItems)
            {
                return (0, 0);
            }

            int pendingCount = 0;
            int totalDoctorCount = 0;

            foreach (var entity in rawItems)
            {
                if (entity == null) continue;
                var type = entity.GetType();

                int gsId = ReadInt(type, entity, "GroupSubjectId");
                int entityTeacherId = ReadInt(type, entity, "TeacherId");

                bool belongsToDoctor =
                    (gsId > 0 && teacherGroupSubjectIds.Contains(gsId)) ||
                    (entityTeacherId > 0 && entityTeacherId == teacherId);

                if (!belongsToDoctor)
                    continue;

                totalDoctorCount++;

                string status = ReadString(type, entity, "Status") ?? string.Empty;
                if (string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(status, "Archived", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                DateTime dueDate = ReadDateTime(type, entity, "DueDate", "Deadline", "EndDate");
                if (dueDate != default && dueDate.Date < today)
                {
                    continue;
                }

                pendingCount++;
            }

            return (pendingCount, totalDoctorCount);
        }

        private async Task<int> CountDbAuditLogsAsync(int teacherId)
        {
            var dbSetProp = _dbContext.GetType().GetProperty("AuditLogs");
            if (dbSetProp?.GetValue(_dbContext) is not IQueryable queryable)
            {
                return 0;
            }

            var listMethod = typeof(EntityFrameworkQueryableExtensions)
                .GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(m => m.Name == nameof(EntityFrameworkQueryableExtensions.ToListAsync) && m.GetParameters().Length == 2);

            if (listMethod == null)
            {
                return 0;
            }

            var genericToList = listMethod.MakeGenericMethod(queryable.ElementType);
            if (genericToList.Invoke(null, new object[] { queryable, CancellationToken.None }) is not Task taskObj)
            {
                return 0;
            }

            await taskObj.ConfigureAwait(false);

            var resultProp = taskObj.GetType().GetProperty("Result");
            if (resultProp?.GetValue(taskObj) is not IEnumerable rawItems)
            {
                return 0;
            }

            int count = 0;
            foreach (var item in rawItems)
            {
                if (item == null) continue;
                var type = item.GetType();

                int logTeacherId = ReadInt(type, item, "TeacherId", "UserId");
                if (teacherId > 0 && logTeacherId > 0 && logTeacherId != teacherId)
                    continue;

                count++;
            }

            return count;
        }

        private static bool IsCancelledLecture(object lecture)
        {
            var type = lecture.GetType();
            var isCancelledProp = type.GetProperty("IsCancelled", BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (isCancelledProp?.GetValue(lecture) is bool flag && flag)
                return true;

            var status = ReadString(type, lecture, "Status", "LectureStatus", "State");
            if (string.IsNullOrWhiteSpace(status))
                return false;

            string s = status.Trim();
            return s.Equals("Cancel", StringComparison.OrdinalIgnoreCase)
                || s.Equals("Cancelled", StringComparison.OrdinalIgnoreCase)
                || s.Equals("Canceled", StringComparison.OrdinalIgnoreCase)
                || s.Contains("ملغ", StringComparison.OrdinalIgnoreCase);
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

        public async Task LoadHomeDataAsync()
        {
            try
            {
                var now = DateTime.Now;
                var today = now.Date;
                var currentTimeOfDay = now.TimeOfDay;
                var todayWeekDay = ScheduleManagementViewModel.GetCurrentWeekDay(now.DayOfWeek);
                var arCulture = new CultureInfo("ar");

                string formattedDate = now.ToString("dddd، d MMMM yyyy", arCulture);
                string formattedTime = now.ToString("hh:mm tt", arCulture);

                var (teacherId, doctorName) = await ResolveCurrentTeacherAsync();
                if (teacherId <= 0)
                {
                    await ApplyAcademicTermAsync(today);

                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        SyncFromSession();
                        if (!string.IsNullOrWhiteSpace(doctorName))
                            DoctorNameText = doctorName;
                        TodayDateText = formattedDate;
                        CurrentTimeText = formattedTime;
                        TodayLecturesCount = 0;
                        TodayTakenCount = 0;
                        CompletedTodayLectures = 0;
                        RemainingTodayLectures = 0;
                        TodayProgressSummaryText = "مأخوذ: 0 من 0 • متبقي: 0";
                        UpcomingLecturesStartText = "القادمة: لا توجد محاضرات قادمة";
                        LastLectureEndText = "نهاية آخر محاضرة: --:--";
                        PendingGradingCount = 0;
                        MakeupLecturesCount = 0;
                        AuditLogsCount = 0;
                        HasUnreadNotifications = false;
                        TodayLectures.Clear();
                        AcademicAlerts.Clear();
                        HasAcademicAlerts = false;
                        LectureGroups.Clear();
                    });
                    return;
                }

                await ApplyAcademicTermAsync(today);

                var allLinks = await _groupSubjectLuctersService.GetAllAsync();
                var teacherLinks = allLinks
                    .Where(x => x.TeacherId == teacherId)
                    .ToList();

                var lectureIds = teacherLinks
                    .Select(x => x.LectureId)
                    .Where(id => id > 0)
                    .Distinct()
                    .ToList();

                var lectures = await _dbContext.Lectures
                    .AsNoTracking()
                    .Where(l => lectureIds.Contains(l.Id))
                    .ToListAsync();

                int cancelledMakeupCount = lectures.Count(IsCancelledLecture);

                var lecturesById = lectures.ToDictionary(l => l.Id, l => l);

                var allGroupSubjects = await _dbContext.GroupSubjects
                    .AsNoTracking()
                    .Include(gs => gs.Group)
                    .Include(gs => gs.Subject)
                    .Where(gs => gs.Status != "Archived")
                    .ToListAsync();

                var teacherGroupSubjectIds = teacherLinks
                    .Select(x => x.GroupSubjectId)
                    .Where(id => id > 0)
                    .Distinct()
                    .ToHashSet();

                var (pendingAssignmentsCount, totalDoctorAssignmentsCount) = await CountDoctorAssignmentsAsync(
                    today,
                    teacherId,
                    teacherGroupSubjectIds);

                int dbAuditCount = await CountDbAuditLogsAsync(teacherId);
                int totalAuditCount = dbAuditCount + Math.Min(teacherLinks.Count, 25) + totalDoctorAssignmentsCount;

                var groupSubjects = allGroupSubjects
                    .Where(gs => teacherGroupSubjectIds.Contains(gs.Id))
                    .OrderBy(gs => gs.Id)
                    .ToList();

                var todayUniqueGroupSubjects = groupSubjects
                    .Where(gs => gs.DayOfWeek == todayWeekDay)
                    .GroupBy(gs => gs.Id)
                    .Select(g => g.First())
                    .ToList();

                var todayEntries = todayUniqueGroupSubjects
                    .Select(gs =>
                    {
                        var gsLinks = teacherLinks.Where(x => x.GroupSubjectId == gs.Id).ToList();
                        var matchedLink = gsLinks
                            .FirstOrDefault(x => lecturesById.TryGetValue(x.LectureId, out var l) && l.LectureDate != default && l.LectureDate.Date == today)
                            ?? gsLinks.OrderBy(x => x.IsTaken).ThenBy(x => x.LectureNumber).FirstOrDefault();

                        lecturesById.TryGetValue(matchedLink?.LectureId ?? 0, out var lec);

                        TimeSpan startTime = gs.StartTime != default
                            ? gs.StartTime
                            : (lec != null && lec.StartTime != default ? lec.StartTime.ToTimeSpan() : TimeSpan.Zero);

                        TimeSpan endTime = gs.EndTime != default
                            ? gs.EndTime
                            : (lec != null && lec.EndTime != default ? lec.EndTime.ToTimeSpan() : TimeSpan.Zero);

                        bool isTaken = matchedLink?.IsTaken ?? false;
                        string timeRange = (startTime != TimeSpan.Zero || endTime != TimeSpan.Zero)
                            ? $"{startTime:hh\\:mm} - {endTime:hh\\:mm}"
                            : "--:--";

                        string hall = string.IsNullOrWhiteSpace(lec?.HallName)
                            ? "غير محدد"
                            : lec!.HallName;

                        string statusText = isTaken ? "منجزة" : "قادمة";
                        Color statusColor = isTaken
                            ? Color.FromArgb("#A3E635")
                            : Color.FromArgb("#FACC15");

                        return new
                        {
                            StartTime = startTime,
                            EndTime = endTime,
                            IsTaken = isTaken,
                            Card = new TodayLectureCardItem
                            {
                                GroupSubjectLectureId = matchedLink?.Id ?? 0,
                                LectureId = lec?.Id ?? 0,
                                GroupId = gs.GroupId,
                                SubjectId = gs.SubjectId,
                                SubjectName = gs.Subject?.Name ?? $"مادة #{gs.SubjectId}",
                                GroupName = gs.Group?.Name ?? $"مجموعة #{gs.GroupId}",
                                LectureTime = timeRange,
                                Location = hall,
                                StatusText = statusText,
                                StatusColor = statusColor
                            }
                        };
                    })
                    .OrderBy(x => x.StartTime)
                    .ToList();

                int totalToday = todayEntries.Count;
                int takenToday = todayEntries.Count(x => x.IsTaken);
                int remainingToday = Math.Max(0, totalToday - takenToday);

                string progressSummary = $"مأخوذ: {takenToday} من {totalToday} • متبقي: {remainingToday}";

                var nextUpcoming = todayEntries
                    .Where(x => !x.IsTaken && x.StartTime != TimeSpan.Zero && (x.StartTime >= currentTimeOfDay || x.EndTime > currentTimeOfDay))
                    .OrderBy(x => x.StartTime)
                    .FirstOrDefault()
                    ?? todayEntries
                        .Where(x => !x.IsTaken && x.StartTime != TimeSpan.Zero)
                        .OrderBy(x => x.StartTime)
                        .FirstOrDefault();

                string upcomingStartText = nextUpcoming != null
                    ? $"القادمة من: {nextUpcoming.StartTime:hh\\:mm}"
                    : remainingToday > 0
                        ? "القادمة: وقت غير محدد"
                        : "القادمة: لا توجد محاضرات قادمة";

                var lastScheduled = todayEntries
                    .Where(x => x.EndTime != TimeSpan.Zero || x.StartTime != TimeSpan.Zero)
                    .OrderByDescending(x => x.EndTime != TimeSpan.Zero ? x.EndTime : x.StartTime)
                    .FirstOrDefault();

                string lastEndText = lastScheduled != null
                    ? $"نهاية آخر محاضرة: {(lastScheduled.EndTime != TimeSpan.Zero ? lastScheduled.EndTime : lastScheduled.StartTime):hh\\:mm}"
                    : "نهاية آخر محاضرة: --:--";

                var groupIds = groupSubjects.Select(gs => gs.GroupId).Where(id => id > 0).Distinct().ToList();
                var studentCountsByGroup = await _dbContext.Students
                    .AsNoTracking()
                    .Where(s => groupIds.Contains(s.GroupId))
                    .GroupBy(s => s.GroupId)
                    .Select(g => new { GroupId = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(x => x.GroupId, x => x.Count);

                var groupItems = groupSubjects.Select(gs =>
                {
                    var gsLinks = teacherLinks.Where(x => x.GroupSubjectId == gs.Id).ToList();
                    int total = gsLinks.Count;
                    int taken = gsLinks.Count(x => x.IsTaken);
                    int rem = gsLinks.Count(x => !x.IsTaken);
                    studentCountsByGroup.TryGetValue(gs.GroupId, out int studentsCount);

                    var nextLink = gsLinks
                        .Where(x => !x.IsTaken)
                        .OrderBy(x => x.LectureNumber)
                        .ThenBy(x => x.Id)
                        .FirstOrDefault();

                    string nextSummary = "تم إنهاء جميع المحاضرات";
                    if (nextLink != null && lecturesById.TryGetValue(nextLink.LectureId, out var nextLec))
                    {
                        int num = nextLink.LectureNumber > 0 ? nextLink.LectureNumber : nextLec.LectureNumber;
                        string hall = string.IsNullOrWhiteSpace(nextLec.HallName) ? "قاعة غير محددة" : nextLec.HallName;
                        nextSummary = num > 0 ? $"القادمة: محاضرة {num} • {hall}" : $"القادمة: محاضرة مجدولة • {hall}";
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
                        StudentsCount = studentsCount,
                        NextLectureSummary = nextSummary
                    };
                }).ToList();

                var alerts = groupItems
                    .Where(g => g.HasNotes || g.RemainingLectures > 0)
                    .Take(3)
                    .Select(g => new AcademicAlertCardItem
                    {
                        Id = g.GroupSubjectId.ToString(),
                        Icon = g.HasNotes ? "📌" : "📚",
                        Title = $"{g.SubjectName} - {g.GroupName}",
                        Description = g.HasNotes
                            ? g.Notes!
                            : $"متبقي {g.RemainingLectures} محاضرات • {g.NextLectureSummary}",
                        Route = nameof(GroupsSubjectsOverviewPage)
                    })
                    .ToList();

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (!string.IsNullOrWhiteSpace(doctorName))
                        DoctorNameText = doctorName;
                    TodayDateText = formattedDate;
                    CurrentTimeText = formattedTime;
                    TodayLecturesCount = totalToday;
                    TodayTakenCount = takenToday;
                    CompletedTodayLectures = takenToday;
                    RemainingTodayLectures = remainingToday;
                    TodayProgressSummaryText = progressSummary;
                    UpcomingLecturesStartText = upcomingStartText;
                    LastLectureEndText = lastEndText;
                    PendingGradingCount = pendingAssignmentsCount;
                    MakeupLecturesCount = cancelledMakeupCount;
                    AuditLogsCount = totalAuditCount;

                    TodayLectures.Clear();
                    foreach (var entry in todayEntries)
                        TodayLectures.Add(entry.Card);

                    AcademicAlerts.Clear();
                    foreach (var alert in alerts)
                        AcademicAlerts.Add(alert);
                    HasAcademicAlerts = AcademicAlerts.Count > 0;
                    HasUnreadNotifications = AcademicAlerts.Count > 0;

                    LectureGroups.Clear();
                    foreach (var grp in groupItems)
                        LectureGroups.Add(grp);
                });
            }
            catch
            {
                var now = DateTime.Now;
                await ApplyAcademicTermAsync(now.Date);

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    SyncFromSession();
                    var ar = new CultureInfo("ar");
                    TodayDateText = now.ToString("dddd، d MMMM yyyy", ar);
                    CurrentTimeText = now.ToString("hh:mm tt", ar);
                });
            }
        }

        #region Navigation Handlers

        private async Task OnCreateAssignmentAsync()
        {
            if (Shell.Current == null) return;
            await Shell.Current.GoToAsync(nameof(UpcomingAssignmentsPage));
        }

        private async Task OnOpenMakeupLecturesAsync()
        {
            if (Shell.Current == null) return;
            await Shell.Current.GoToAsync(nameof(MakeupLecturePage));
        }

        private async Task OnOpenAuditLogsAsync()
        {
            if (Shell.Current == null) return;
            await Shell.Current.GoToAsync(nameof(AuditLogPage));
        }

        private async Task OnOpenNotificationsAsync()
        {
            if (Shell.Current == null) return;
            await Shell.Current.GoToAsync(nameof(GroupsSubjectsOverviewPage));
        }

        private async Task OnOpenTodayLecturesAsync()
        {
            if (Shell.Current == null) return;
            await Shell.Current.GoToAsync(nameof(TodayLecturesPage));
        }

        private async Task OnOpenWeeklyScheduleAsync()
        {
            if (Shell.Current == null) return;
            await Shell.Current.GoToAsync(nameof(ScheduleManagementPage));
        }

        private async Task OnOpenLectureDetailsAsync(object? parameter)
        {
            if (Shell.Current == null) return;

            if (parameter is TodayLectureCardItem item && item.LectureId > 0)
            {
                await Shell.Current.GoToAsync(
                    $"{nameof(LectureDetailsPage)}?LectureId={item.LectureId}&GroupSubjectLectureId={item.GroupSubjectLectureId}");
                return;
            }

            await Shell.Current.GoToAsync(nameof(TodayLecturesPage));
        }

        private async Task OnOpenAcademicAlertsAsync()
        {
            if (Shell.Current == null) return;
            await Shell.Current.GoToAsync(nameof(GroupsSubjectsOverviewPage));
        }

        private async Task OnOpenAlertAsync(AcademicAlertCardItem? alert)
        {
            if (Shell.Current == null) return;
            var targetRoute = string.IsNullOrWhiteSpace(alert?.Route)
                ? nameof(GroupsSubjectsOverviewPage)
                : alert.Route;
            await Shell.Current.GoToAsync(targetRoute);
        }

        private async Task OnOpenGroupsOverviewAsync()
        {
            if (Shell.Current == null) return;
            await Shell.Current.GoToAsync(nameof(GroupsSubjectsOverviewPage));
        }

        private async Task OnOpenGroupLecturesAsync(GroupLectureSummaryItem? item)
        {
            if (item == null || Shell.Current == null) return;
            await Shell.Current.GoToAsync(
                $"{nameof(SubjectGroupLecturesPage)}?GroupId={item.GroupId}&SubjectId={item.SubjectId}");
        }

        #endregion
    }
}
