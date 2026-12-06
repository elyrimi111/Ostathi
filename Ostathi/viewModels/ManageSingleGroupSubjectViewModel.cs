using System;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Ostathi;

namespace Ostathi.ViewModels;

/// <summary>
/// ViewModel for managing a single subject within a student group.
/// </summary>
[QueryProperty(nameof(CurrentGroupSubject), "GroupSubject")]
public partial class ManageSingleGroupSubjectViewModel : ObservableObject
{
    // Database context used to resolve group and subject display names
    private readonly AppDbContext _dbContext = new();

    // Currently selected GroupSubject passed via Shell navigation
    [ObservableProperty]
    private GroupSubject? _currentGroupSubject;

    // Display name of the associated group
    [ObservableProperty]
    private string _groupName = "غير محدد";

    // Display name of the associated subject
    [ObservableProperty]
    private string _subjectName = "غير محدد";

    #region Commands for Interactive Cards and Buttons

    public ICommand ExportCommand { get; }
    public ICommand OpenAttendanceCommand { get; }
    public ICommand OpenAssignmentsCommand { get; }
    public ICommand OpenStudentsGroupAssignmentsCommand { get; }
    public ICommand OpenStudentCommunicationCommand { get; }
    public ICommand OpenLecturesCommand { get; }
    public ICommand OpenGradesCommand { get; }
    public ICommand OpenGroupStudentsCommand { get; }

    #endregion

    // Initializes commands for navigating to sub-features of the selected group subject
    public ManageSingleGroupSubjectViewModel()
    {
        ExportCommand = new AsyncRelayCommand(async () => await GoToAsync(nameof(ExportMasterPage)));
        OpenAttendanceCommand = new AsyncRelayCommand(OpenSubjectGroupAttendanceAsync);
        OpenAssignmentsCommand = new AsyncRelayCommand(OpenGroupSubjectAssignmentsAsync);
        OpenStudentsGroupAssignmentsCommand = new AsyncRelayCommand(OpenGroupSubjectAssignmentsAsync);
        OpenLecturesCommand = new AsyncRelayCommand(OpenSubjectGroupLecturesAsync);
        OpenStudentCommunicationCommand = new AsyncRelayCommand(OpenStudentCommunicationAsync);
        OpenGradesCommand = new AsyncRelayCommand(async () => await GoToAsync(nameof(SubjectGroupGradesOverviewPage)));
        OpenGroupStudentsCommand = new AsyncRelayCommand(OpenGroupStudentsAsync);
    }

    // Reloads group and subject names whenever CurrentGroupSubject changes
    partial void OnCurrentGroupSubjectChanged(GroupSubject? value)
    {
        if (value == null)
        {
            GroupName = "غير محدد";
            SubjectName = "غير محدد";
            return;
        }

        _ = LoadGroupAndSubjectNamesAsync(value.GroupId, value.SubjectId);
    }

    // Fetches group and subject names from SQLite without tracking
    private async Task LoadGroupAndSubjectNamesAsync(int groupId, int subjectId)
    {
        try
        {
            var group = await _dbContext.Groups
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.Id == groupId);

            var subject = await _dbContext.Subjects
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == subjectId);

            MainThread.BeginInvokeOnMainThread(() =>
            {
                GroupName = group?.Name ?? $"مجموعة #{groupId}";
                SubjectName = subject?.Name ?? $"مادة #{subjectId}";
            });
        }
        catch
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                GroupName = $"مجموعة #{groupId}";
                SubjectName = $"مادة #{subjectId}";
            });
        }
    }

    // Navigates to the group subject attendance view
    private async Task OpenSubjectGroupAttendanceAsync()
    {
        if (!await EnsureGroupSubjectSelectedAsync())
        {
            return;
        }

        if (Shell.Current != null && CurrentGroupSubject != null)
        {
            await Shell.Current.GoToAsync(
                $"{nameof(SubjectGroupStudentsAttendanceView)}?GroupId={CurrentGroupSubject.GroupId}&SubjectId={CurrentGroupSubject.SubjectId}");
        }
    }

    // Navigates to GroupSubjectAssignmentsPage for the current group subject
    private async Task OpenGroupSubjectAssignmentsAsync()
    {
        if (!await EnsureGroupSubjectSelectedAsync())
        {
            return;
        }

        if (Shell.Current != null && CurrentGroupSubject != null)
        {
            await Shell.Current.GoToAsync(
                $"{nameof(GroupSubjectAssignmentsPage)}?GroupSubjectId={CurrentGroupSubject.Id}&GroupId={CurrentGroupSubject.GroupId}&SubjectId={CurrentGroupSubject.SubjectId}");
        }
    }

    // Navigates to the group subject lectures page
    private async Task OpenSubjectGroupLecturesAsync()
    {
        if (!await EnsureGroupSubjectSelectedAsync())
        {
            return;
        }

        if (Shell.Current != null && CurrentGroupSubject != null)
        {
            await Shell.Current.GoToAsync(
                $"{nameof(SubjectGroupLecturesPage)}?GroupId={CurrentGroupSubject.GroupId}&SubjectId={CurrentGroupSubject.SubjectId}");
        }
    }

    // Navigates to student communication page for the current group
    private async Task OpenStudentCommunicationAsync()
    {
        if (!await EnsureGroupSubjectSelectedAsync())
        {
            return;
        }

        if (Shell.Current != null && CurrentGroupSubject != null)
        {
            await Shell.Current.GoToAsync($"{nameof(StudentCommunicationPage)}?GroupId={CurrentGroupSubject.GroupId}");
        }
    }

    // Navigates to the students roster for the current group subject
    private async Task OpenGroupStudentsAsync()
    {
        if (!await EnsureGroupSubjectSelectedAsync())
        {
            return;
        }

        if (Shell.Current != null && CurrentGroupSubject != null)
        {
            await Shell.Current.GoToAsync(
                $"{nameof(GroupSubjectStudentsPage)}?GroupId={CurrentGroupSubject.GroupId}&SubjectId={CurrentGroupSubject.SubjectId}&GroupSubjectId={CurrentGroupSubject.Id}");
        }
    }

    // Common navigation helper passing GroupSubjectId and GroupId
    protected virtual async Task GoToAsync(string pageName)
    {
        if (!await EnsureGroupSubjectSelectedAsync())
        {
            return;
        }

        if (Shell.Current != null && CurrentGroupSubject != null)
        {
            await Shell.Current.GoToAsync($"{pageName}?GroupSubjectId={CurrentGroupSubject.Id}&GroupId={CurrentGroupSubject.GroupId}");
        }
    }

    // Validates that a GroupSubject is selected before navigating
    private async Task<bool> EnsureGroupSubjectSelectedAsync()
    {
        if (CurrentGroupSubject != null)
        {
            return true;
        }

        if (Shell.Current != null)
        {
            await Shell.Current.DisplayAlert("تنبيه", "الرجاء اختيار مادة المجموعة أولاً", "موافق");
        }

        return false;
    }
}
