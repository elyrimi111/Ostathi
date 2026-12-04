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
    private readonly AppDbContext _dbContext = new();
    private readonly SystemSettingService _systemSettingService;

    private string _lecturerName = string.Empty;
    public string LecturerName
    {
        get => _lecturerName;
        set { _lecturerName = value; OnPropertyChanged(); }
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
        _systemSettingService = new SystemSettingService(_dbContext);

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
        LecturerName = Preferences.Get("LecturerName", string.Empty);
        SelectedAcademicYear = Preferences.Get("AcademicYear", string.Empty);
        SelectedSemester = Preferences.Get("Semester", string.Empty);
        SelectedMajor = Preferences.Get("Major", string.Empty);
    }

    public async Task LoadSettingsAsync()
    {
        try
        {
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

            var lecturer = await _systemSettingService.GetValueAsync(
                "LecturerName",
                Preferences.Get("LecturerName", string.Empty)) ?? string.Empty;

            var year = await _systemSettingService.GetValueAsync(
                "AcademicYear",
                Preferences.Get("AcademicYear", string.Empty)) ?? string.Empty;

            var semester = await _systemSettingService.GetValueAsync(
                "Semester",
                Preferences.Get("Semester", string.Empty)) ?? string.Empty;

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

            // Save to database via SystemSettingService
            await _systemSettingService.SetValueAsync("LecturerName", cleanLecturerName);
            await _systemSettingService.SetValueAsync("AcademicYear", cleanYear);
            await _systemSettingService.SetValueAsync("Semester", cleanSemester);
            await _systemSettingService.SetValueAsync("Major", cleanMajor);

            // Mirror locally in Preferences
            Preferences.Set("LecturerName", cleanLecturerName);
            Preferences.Set("AcademicYear", cleanYear);
            Preferences.Set("Semester", cleanSemester);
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
