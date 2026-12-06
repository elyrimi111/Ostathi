using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;
using Ostathi.Services;

namespace Ostathi;

public class CurrentSession : BaseViewModel
{
    private static readonly Lazy<CurrentSession> _instance = new(() => new CurrentSession());
    public static CurrentSession Instance => _instance.Value;

    private readonly AppDbContext _dbContext = new();
    private readonly SystemSettingService _systemSettingService;

    public AppDbContext DbContext => _dbContext;
    public SystemSettingService SystemSettings => _systemSettingService;

    private Teacher? _currentTeacher;
    public Teacher? CurrentTeacher
    {
        get => _currentTeacher;
        set
        {
            if (_currentTeacher != value)
            {
                _currentTeacher = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(TeacherId));
                OnPropertyChanged(nameof(LecturerName));
            }
        }
    }

    public int TeacherId => _currentTeacher?.Id ?? 0;

    private string _lecturerName = string.Empty;
    public string LecturerName
    {
        get => !string.IsNullOrWhiteSpace(_lecturerName)
            ? _lecturerName
            : (_currentTeacher?.Name ?? string.Empty);
        set
        {
            if (_lecturerName != value)
            {
                _lecturerName = value;
                OnPropertyChanged();
            }
        }
    }

    private string _academicYear = string.Empty;
    public string AcademicYear
    {
        get => _academicYear;
        set
        {
            if (_academicYear != value)
            {
                _academicYear = value;
                OnPropertyChanged();
            }
        }
    }

    private string _semester = string.Empty;
    public string Semester
    {
        get => _semester;
        set
        {
            if (_semester != value)
            {
                _semester = value;
                OnPropertyChanged();
            }
        }
    }

    private bool _isSpecialEducationEnabled;
    public bool IsSpecialEducationEnabled
    {
        get => _isSpecialEducationEnabled;
        set
        {
            if (_isSpecialEducationEnabled != value)
            {
                _isSpecialEducationEnabled = value;
                OnPropertyChanged();
            }
        }
    }

    private DateTime _sessionStartedAt = DateTime.Now;
    public DateTime SessionStartedAt
    {
        get => _sessionStartedAt;
        private set
        {
            if (_sessionStartedAt != value)
            {
                _sessionStartedAt = value;
                OnPropertyChanged();
            }
        }
    }

    private CurrentSession()
    {
        _systemSettingService = new SystemSettingService(_dbContext);
    }

    public async Task LoadSessionAsync()
    {
        try
        {
            var teacher = await _dbContext.Teachers
                .AsNoTracking()
                .FirstOrDefaultAsync();

            var lecturerFromDb = await _systemSettingService.GetValueAsync(
                "LecturerName",
                teacher?.Name ?? Preferences.Get("LecturerName", string.Empty)) ?? string.Empty;

            var academicYearFromDb = await _systemSettingService.GetValueAsync(
                "AcademicYear",
                Preferences.Get("AcademicYear", string.Empty)) ?? string.Empty;

            var semesterFromDb = await _systemSettingService.GetValueAsync(
                "Semester",
                Preferences.Get("Semester", string.Empty)) ?? string.Empty;

            var specialEducationFromDb = await _systemSettingService.GetBoolAsync(
                "SpecialEducationEnabled",
                false);

            MainThread.BeginInvokeOnMainThread(() =>
            {
                CurrentTeacher = teacher;
                LecturerName = lecturerFromDb;
                AcademicYear = academicYearFromDb;
                Semester = semesterFromDb;
                IsSpecialEducationEnabled = specialEducationFromDb;
            });
        }
        catch
        {
            // Keep current values if database isn't ready yet
        }
    }

    public async Task UpdateAcademicSessionAsync(
        string? lecturerName,
        string? academicYear,
        string? semester)
    {
        var cleanLecturer = (lecturerName ?? string.Empty).Trim();
        var cleanYear = (academicYear ?? string.Empty).Trim();
        var cleanSemester = (semester ?? string.Empty).Trim();

        await _systemSettingService.SetValueAsync("LecturerName", cleanLecturer);
        await _systemSettingService.SetValueAsync("AcademicYear", cleanYear);
        await _systemSettingService.SetValueAsync("Semester", cleanSemester);

        Preferences.Set("LecturerName", cleanLecturer);
        Preferences.Set("AcademicYear", cleanYear);
        Preferences.Set("Semester", cleanSemester);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            LecturerName = cleanLecturer;
            AcademicYear = cleanYear;
            Semester = cleanSemester;
        });
    }

    public void ResetSession()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            CurrentTeacher = null;
            LecturerName = string.Empty;
            AcademicYear = string.Empty;
            Semester = string.Empty;
            IsSpecialEducationEnabled = false;
            SessionStartedAt = DateTime.Now;
        });
    }
}
