using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Ostathi.Models;
using Ostathi.Services;

namespace Ostathi.ViewModels;

[QueryProperty(nameof(GroupId), nameof(GroupId))]
[QueryProperty(nameof(SubjectId), nameof(SubjectId))]
public class SubjectGroupAssignmentsViewModel : BaseViewModel
{
    private readonly AppDbContext _dbContext;
    private readonly AssignmentService _assignmentService;

    private int _currentGroupSubjectId;

    private int _groupId;
    public int GroupId
    {
        get => _groupId;
        set
        {
            if (SetProperty(ref _groupId, value))
            {
                TryLoadData();
            }
        }
    }

    private int _subjectId;
    public int SubjectId
    {
        get => _subjectId;
        set
        {
            if (SetProperty(ref _subjectId, value))
            {
                TryLoadData();
            }
        }
    }

    private string _groupName = "تحميل...";
    public string GroupName
    {
        get => _groupName;
        set => SetProperty(ref _groupName, value);
    }

    private string _subjectName = "تحميل...";
    public string SubjectName
    {
        get => _subjectName;
        set => SetProperty(ref _subjectName, value);
    }

    public ObservableCollection<Assignment> AssignmentsList { get; } = new();

    public ICommand AddAssignmentCommand { get; }
    public ICommand DeleteAssignmentCommand { get; }
    public ICommand OpenAssignmentDetailsCommand { get; }

    public SubjectGroupAssignmentsViewModel()
        : this(new AppDbContext())
    {
    }

    public SubjectGroupAssignmentsViewModel(AppDbContext dbContext)
    {
        _dbContext = dbContext;
        _assignmentService = new AssignmentService(_dbContext);

        AddAssignmentCommand = new Command(async () => await NavigateToAddAssignmentAsync());
        DeleteAssignmentCommand = new Command<Assignment>(async (a) => await DeleteAssignmentAsync(a));
        OpenAssignmentDetailsCommand = new Command<Assignment>(async (assignment) => await OpenAssignmentDetailsAsync(assignment));
    }

    private void TryLoadData()
    {
        if (GroupId > 0 && SubjectId > 0)
        {
            _ = LoadDataAsync();
        }
    }

    public async Task LoadDataAsync()
    {
        if (GroupId <= 0 || SubjectId <= 0 || IsBusy) return;

        try
        {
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
                MainThread.BeginInvokeOnMainThread(() => AssignmentsList.Clear());
                return;
            }

            _currentGroupSubjectId = groupSubject.Id;

            var items = await _assignmentService.GetAssignmentsByGroupSubjectAsync(_currentGroupSubjectId);

            MainThread.BeginInvokeOnMainThread(() =>
            {
                AssignmentsList.Clear();
                foreach (var item in items)
                {
                    AssignmentsList.Add(item);
                }
            });
        }
        catch (Exception ex)
        {
            if (Shell.Current != null)
            {
                await Shell.Current.DisplayAlert("خطأ", $"فشل في تحميل التكاليف: {ex.Message}", "موافق");
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task NavigateToAddAssignmentAsync()
    {
        if (Shell.Current == null) return;

        await Shell.Current.GoToAsync(
            $"AddUpdateAssignmentPage?GroupId={GroupId}&SubjectId={SubjectId}&GroupSubjectId={_currentGroupSubjectId}");
    }

    private async Task DeleteAssignmentAsync(Assignment? assignment)
    {
        if (assignment == null || Shell.Current == null) return;

        bool confirm = await Shell.Current.DisplayAlert(
            "تأكيد الحذف",
            "هل أنت متأكد من حذف هذا التكليف؟",
            "نعم",
            "إلغاء");

        if (confirm)
        {
            await _assignmentService.DeleteAssignmentAsync(assignment);
            MainThread.BeginInvokeOnMainThread(() => AssignmentsList.Remove(assignment));
        }
    }

    private async Task OpenAssignmentDetailsAsync(Assignment? assignment)
    {
        if (assignment == null || Shell.Current == null) return;

        await Shell.Current.GoToAsync($"AssignmentDetailManagementPage?AssignmentId={assignment.Id}");
    }
}
