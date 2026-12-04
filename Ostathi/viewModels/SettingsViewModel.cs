using System;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using Ostathi.Services;

namespace Ostathi;

public partial class SettingsViewModel : BaseViewModel
{
    private readonly AppDbContext _dbContext = new();
    private readonly SystemSettingService _systemSettingService;
    private bool _isNavigating;

    private string _academicYear = $"{DateTime.Now.Year} - {DateTime.Now.Year + 1}";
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

    private bool _isSpecialEducationEnabled = true;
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

    // Command for navigating to the Academic Settings page
    public ICommand OpenAcademicSettingsCommand { get; }

    // Command for navigating to the Schedule Management page
    public ICommand OpenScheduleManagementCommand { get; }

    // Command for navigating to the Majors Management page
    public ICommand OpenMajorsPageCommand { get; }

    // Command for navigating to the Groups Management page
    public ICommand OpenGroupsPageCommand { get; }

    // Command for navigating to the Subjects Management page
    public ICommand OpenSubjectsPageCommand { get; }

    // Command for navigating to the About page
    public ICommand OpenAboutPageCommand { get; }

    // Command for saving system settings
    public ICommand SaveSystemSettingsCommand { get; }

    // Command for handling user logout
    public ICommand LogoutCommand { get; }

    public SettingsViewModel()
    {
        _systemSettingService = new SystemSettingService(_dbContext);

        // Initialize navigation & action commands
        OpenAcademicSettingsCommand = new Command(async () => await NavigateToAsync(nameof(AcademicSettingsPage)));
        OpenScheduleManagementCommand = new Command(async () => await NavigateToAsync(nameof(ScheduleManagementPage)));
        OpenMajorsPageCommand = new Command(async () => await NavigateToAsync(nameof(MajorsPage)));
        OpenGroupsPageCommand = new Command(async () => await NavigateToAsync(nameof(GroupsPage)));
        OpenSubjectsPageCommand = new Command(async () => await NavigateToAsync(nameof(SubjectsPage)));
        OpenAboutPageCommand = new Command(async () => await NavigateToAsync(nameof(AboutPage)));
        SaveSystemSettingsCommand = new Command(async () => await SaveSystemSettingsAsync());
        LogoutCommand = new Command(async () => await OnLogoutExecuted());

        _ = LoadSettingsAsync();
    }

    public async Task LoadSettingsAsync()
    {
        try
        {
            var defaultYear = $"{DateTime.Now.Year} - {DateTime.Now.Year + 1}";
            var savedYear = await _systemSettingService.GetValueAsync("AcademicYear", defaultYear);
            var specialEducation = await _systemSettingService.GetBoolAsync("SpecialEducationEnabled", true);

            AcademicYear = string.IsNullOrWhiteSpace(savedYear) ? defaultYear : savedYear;
            IsSpecialEducationEnabled = specialEducation;
        }
        catch
        {
            // Keep current values if database isn't ready yet
        }
    }

    public async Task SaveSystemSettingsAsync()
    {
        if (IsBusy || Shell.Current == null) return;

        try
        {
            IsBusy = true;

            var yearToSave = string.IsNullOrWhiteSpace(AcademicYear)
                ? $"{DateTime.Now.Year} - {DateTime.Now.Year + 1}"
                : AcademicYear.Trim();

            await _systemSettingService.SetValueAsync("AcademicYear", yearToSave);
            await _systemSettingService.SetValueAsync(
                "SpecialEducationEnabled",
                IsSpecialEducationEnabled ? "true" : "false");

            AcademicYear = yearToSave;
            await Shell.Current.DisplayAlert("تم الحفظ", "تم حفظ إعدادات النظام بنجاح", "حسناً");
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Safely navigate to a registered Shell route while preventing duplicate taps
    private async Task NavigateToAsync(string route)
    {
        if (_isNavigating || IsBusy || Shell.Current == null) return;

        try
        {
            _isNavigating = true;
            IsBusy = true;
            await Shell.Current.GoToAsync(route);
        }
        finally
        {
            IsBusy = false;
            _isNavigating = false;
        }
    }

    // Handles Logout action
    private async Task OnLogoutExecuted()
    {
        if (_isNavigating || IsBusy || Shell.Current == null) return;

        try
        {
            _isNavigating = true;
            IsBusy = true;
            bool confirm = await Shell.Current.DisplayAlert(
                "تسجيل الخروج",
                "هل أنت متأكد من رغبتك في تسجيل الخروج من النظام؟",
                "نعم",
                "إلغاء"
            );

            if (confirm)
            {
                await Shell.Current.DisplayAlert("تنبيه", "تم تسجيل الخروج بنجاح", "حسناً");
            }
        }
        finally
        {
            IsBusy = false;
            _isNavigating = false;
        }
    }
}
