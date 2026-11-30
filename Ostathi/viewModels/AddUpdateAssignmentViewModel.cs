using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.Controls;
using Ostathi.Models;
using Ostathi.Services;

namespace Ostathi;

[QueryProperty(nameof(GroupId), nameof(GroupId))]
[QueryProperty(nameof(SubjectId), nameof(SubjectId))]
[QueryProperty(nameof(GroupSubjectId), nameof(GroupSubjectId))]
[QueryProperty(nameof(GroupSubjectLuctersId), nameof(GroupSubjectLuctersId))]
[QueryProperty(nameof(AssignmentId), nameof(AssignmentId))]
public class AddUpdateAssignmentViewModel : BaseViewModel, IQueryAttributable
{
    private readonly AppDbContext _dbContext = new AppDbContext();
    private readonly AssignmentService _assignmentService;

    private int _groupId;
    public int GroupId
    {
        get => _groupId;
        set => SetProperty(ref _groupId, value);
    }

    private int _subjectId;
    public int SubjectId
    {
        get => _subjectId;
        set => SetProperty(ref _subjectId, value);
    }

    private int _groupSubjectId;
    public int GroupSubjectId
    {
        get => _groupSubjectId;
        set => SetProperty(ref _groupSubjectId, value);
    }

    private int? _groupSubjectLuctersId;
    public int? GroupSubjectLuctersId
    {
        get => _groupSubjectLuctersId;
        set => SetProperty(ref _groupSubjectLuctersId, value);
    }

    private int _assignmentId;
    public int AssignmentId
    {
        get => _assignmentId;
        set
        {
            SetProperty(ref _assignmentId, value);
            if (_assignmentId > 0)
            {
                _ = LoadAssignmentAsync(_assignmentId);
            }
        }
    }

    private string _title = string.Empty;
    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    private string _description = string.Empty;
    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    private DateTime _dueDate = DateTime.Today.AddDays(7);
    public DateTime DueDate
    {
        get => _dueDate;
        set => SetProperty(ref _dueDate, value);
    }

    private Assignment? _currentAssignment;

    public ICommand SaveCommand { get; }

    public AddUpdateAssignmentViewModel()
    {
        _assignmentService = new AssignmentService(_dbContext);
        SaveCommand = new Command(async () => await SaveAssignmentAsync());
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("GroupId", out var groupObj) && int.TryParse(groupObj?.ToString(), out var groupId))
        {
            GroupId = groupId;
        }

        if (query.TryGetValue("SubjectId", out var subjectObj) && int.TryParse(subjectObj?.ToString(), out var subjectId))
        {
            SubjectId = subjectId;
        }

        if (query.TryGetValue("GroupSubjectId", out var groupSubjectObj) && int.TryParse(groupSubjectObj?.ToString(), out var groupSubjectId))
        {
            GroupSubjectId = groupSubjectId;
        }

        if (query.TryGetValue("GroupSubjectLuctersId", out var lectureLinkObj) &&
            int.TryParse(lectureLinkObj?.ToString(), out var lectureLinkId) &&
            lectureLinkId > 0)
        {
            GroupSubjectLuctersId = lectureLinkId;
        }

        if (query.TryGetValue("AssignmentId", out var assignmentObj) && int.TryParse(assignmentObj?.ToString(), out var assignmentId))
        {
            AssignmentId = assignmentId;
        }
    }

    private async Task ResolveGroupSubjectIdIfNeededAsync()
    {
        if (GroupSubjectId > 0 || GroupId <= 0 || SubjectId <= 0) return;

        var groupSubject = await _dbContext.GroupSubjects
            .AsNoTracking()
            .FirstOrDefaultAsync(gs => gs.GroupId == GroupId && gs.SubjectId == SubjectId);

        if (groupSubject != null)
        {
            GroupSubjectId = groupSubject.Id;
        }
    }

    private async Task LoadAssignmentAsync(int id)
    {
        try
        {
            IsBusy = true;
            _currentAssignment = await _assignmentService.GetAssignmentAsync(id);
            if (_currentAssignment != null)
            {
                Title = _currentAssignment.Title;
                Description = _currentAssignment.Description ?? string.Empty;
                DueDate = _currentAssignment.DueDate;
                GroupSubjectId = _currentAssignment.GroupSubjectId;
                GroupSubjectLuctersId = _currentAssignment.GroupSubjectLuctersId;
            }
        }
        catch (Exception ex)
        {
            if (Shell.Current != null)
            {
                await Shell.Current.DisplayAlert("خطأ", $"فشل في تحميل بيانات التكليف: {ex.Message}", "موافق");
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task SaveAssignmentAsync()
    {
        if (string.IsNullOrWhiteSpace(Title))
        {
            if (Shell.Current != null)
            {
                await Shell.Current.DisplayAlert("تنبيه", "الرجاء إدخال عنوان التكليف على الأقل", "موافق");
            }
            return;
        }

        try
        {
            IsBusy = true;

            await ResolveGroupSubjectIdIfNeededAsync();

            if (GroupSubjectId <= 0)
            {
                if (Shell.Current != null)
                {
                    await Shell.Current.DisplayAlert("تنبيه", "تعذر تحديد ربط المجموعة بالمادة (GroupSubject).", "موافق");
                }
                return;
            }

            var assignment = _currentAssignment ?? new Assignment();
            assignment.GroupSubjectId = GroupSubjectId;
            assignment.GroupSubjectLuctersId = GroupSubjectLuctersId > 0 ? GroupSubjectLuctersId : null;
            assignment.Title = Title.Trim();
            assignment.Description = Description.Trim();
            assignment.DueDate = DueDate;

            await _assignmentService.SaveAssignmentAsync(assignment);

            if (Shell.Current != null)
            {
                await Shell.Current.DisplayAlert("نجاح", "تم حفظ التكليف بنجاح", "موافق");
                await Shell.Current.GoToAsync("..");
            }
        }
        catch (Exception ex)
        {
            if (Shell.Current != null)
            {
                await Shell.Current.DisplayAlert("خطأ", $"فشل في حفظ التكليف: {ex.Message}", "موافق");
            }
        }
        finally
        {
            IsBusy = false;
        }
    }
}
