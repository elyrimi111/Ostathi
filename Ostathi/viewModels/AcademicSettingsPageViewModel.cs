using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using Ostathi.Services;

namespace Ostathi;

public class AcademicSettingsPageViewModel : BaseViewModel
{
    private readonly CurrentSession _session = CurrentSession.Instance;
    private readonly AppDbContext _dbContext;
    private readonly SystemSettingService _systemSettingService;

    private string _lecturerName = string.Empty;
    public string LecturerName
    {
        get => _lecturerName;
        set
        {
            if (_lecturerName != value)
            {
                _lecturerName = value;
                OnPropertyChanged();
                _session.LecturerName = value;
            }
        }
    }

    private string _selectedAcademicYear = string.Empty;
    public string SelectedAcademicYear
    {
        get => _selectedAcademicYear;
        set { _selectedAcademicYear = value; OnPropertyChanged(); }
    }

    private string _selectedSemester = string.Empty;
    public string SelectedSemester
    {
        get => _selectedSemester;
        set { _selectedSemester = value; OnPropertyChanged(); }
    }

    private string _selectedMajor = string.Empty;
    public string SelectedMajor
    {
        get => _selectedMajor;
        set { _selectedMajor = value; OnPropertyChanged(); }
    }

    // Collections for Pickers (populated from DB)
    public ObservableCollection<string> AcademicYears { get; }
    public ObservableCollection<string> Semesters { get; }
    public ObservableCollection<string> Majors { get; }

    public ICommand SaveSettingsCommand { get; }
    public ICommand BackCommand { get; }

    public AcademicSettingsPageViewModel()
    {
        _dbContext = _session.DbContext;
        _systemSettingService = _session.SystemSettings;

        AcademicYears = new ObservableCollection<string>();
        Semesters = new ObservableCollection<string>();
        Majors = new ObservableCollection<string>();

        LoadFromPreferences();
        _ = LoadSettingsAsync();

        SaveSettingsCommand = new Command(async () => await OnSaveSettingsExecuted());
        BackCommand = new Command(async () => await OnBackExecuted());
    }

    private void LoadFromPreferences()
    {
        LecturerName = !string.IsNullOrWhiteSpace(_session.LecturerName)
            ? _session.LecturerName
            : Preferences.Get("LecturerName", string.Empty);

        SelectedAcademicYear = !string.IsNullOrWhiteSpace(_session.AcademicYear)
            ? _session.AcademicYear
            : Preferences.Get("AcademicYear", string.Empty);

        SelectedSemester = !string.IsNullOrWhiteSpace(_session.Semester)
            ? _session.Semester
            : Preferences.Get("Semester", string.Empty);

        SelectedMajor = Preferences.Get("Major", string.Empty);
    }

    public async Task LoadSettingsAsync()
    {
        try
        {
            await _session.LoadSessionAsync();

            // 1. جلب التخصصات من جدول Majors في قاعدة البيانات
            var dbMajors = await _dbContext.Majors
                .AsNoTracking()
                .OrderBy(m => m.Id)
                .Select(m => m.Name)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct()
                .ToListAsync();

            // 2. جلب السنوات والفصول والقيم المحفوظة من جدول SystemSettings
            var yearsRaw = await _systemSettingService.GetValueAsync("AcademicYears", string.Empty);
            var semestersRaw = await _systemSettingService.GetValueAsync("Semesters", string.Empty);

            var lecturer = !string.IsNullOrWhiteSpace(_session.LecturerName)
                ? _session.LecturerName
                : (await _systemSettingService.GetValueAsync(
                    "LecturerName",
                    Preferences.Get("LecturerName", string.Empty)) ?? string.Empty);

            var year = !string.IsNullOrWhiteSpace(_session.AcademicYear)
                ? _session.AcademicYear
                : (await _systemSettingService.GetValueAsync(
                    "AcademicYear",
                    Preferences.Get("AcademicYear", string.Empty)) ?? string.Empty);

            var semester = !string.IsNullOrWhiteSpace(_session.Semester)
                ? _session.Semester
                : (await _systemSettingService.GetValueAsync(
                    "Semester",
                    Preferences.Get("Semester", string.Empty)) ?? string.Empty);

            var major = await _systemSettingService.GetValueAsync(
                "Major",
                Preferences.Get("Major", string.Empty)) ?? string.Empty;

            var parsedYears = SplitSettingList(yearsRaw, year);
            var parsedSemesters = SplitSettingList(semestersRaw, semester);

            if (!string.IsNullOrWhiteSpace(major) && !dbMajors.Contains(major))
            {
                dbMajors.Insert(0, major);
            }

            MainThread.BeginInvokeOnMainThread(() =>
            {
                AcademicYears.Clear();
                foreach (var item in parsedYears)
                    AcademicYears.Add(item);

                Semesters.Clear();
                foreach (var item in parsedSemesters)
                    Semesters.Add(item);

                Majors.Clear();
                foreach (var item in dbMajors)
                    Majors.Add(item);

                LecturerName = lecturer;
                SelectedAcademicYear = year;
                SelectedSemester = semester;
                SelectedMajor = major;
            });
        }
        catch
        {
            // Keep current values if database isn't ready yet
        }
    }

    private static System.Collections.Generic.List<string> SplitSettingList(string? rawList, string? currentValue)
    {
        var list = new System.Collections.Generic.List<string>();

        if (!string.IsNullOrWhiteSpace(rawList))
        {
            var parts = rawList.Split(new[] { ',', ';', '|', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in parts)
            {
                var trimmed = part.Trim();
                if (!string.IsNullOrWhiteSpace(trimmed) && !list.Contains(trimmed))
                {
                    list.Add(trimmed);
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(currentValue) && !list.Contains(currentValue.Trim()))
        {
            list.Insert(0, currentValue.Trim());
        }

        return list;
    }

    private async Task OnSaveSettingsExecuted()
    {
        if (IsBusy || Shell.Current == null) return;

        try
        {
            IsBusy = true;

            var cleanLecturerName = (LecturerName ?? string.Empty).Trim();
            var cleanYear = SelectedAcademicYear ?? string.Empty;
            var cleanSemester = SelectedSemester ?? string.Empty;
            var cleanMajor = SelectedMajor ?? string.Empty;

            // تحديث الجلسة الحالية وقاعدة البيانات و Preferences
            await _session.UpdateAcademicSessionAsync(cleanLecturerName, cleanYear, cleanSemester);

            await _systemSettingService.SetValueAsync("Major", cleanMajor);
            Preferences.Set("Major", cleanMajor);

            LecturerName = cleanLecturerName;

            await Shell.Current.DisplayAlert("نجاح", "تم حفظ البيانات الأكاديمية بنجاح", "حسناً");
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("خطأ", $"فشل الحفظ: {ex.Message}", "حسناً");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OnBackExecuted()
    {
        await Shell.Current.GoToAsync("..");
    }
}
