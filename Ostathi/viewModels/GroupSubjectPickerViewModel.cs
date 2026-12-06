using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Ostathi.Services;

namespace Ostathi;

public class GroupSubjectSelectionCardItem
{
    public int GroupSubjectId { get; set; }
    public int GroupId { get; set; }
    public int SubjectId { get; set; }
    public int? TeacherId { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public string ScheduleText { get; set; } = string.Empty;
    public string DisplayTitle { get; set; } = string.Empty;
}

/// <summary>
/// Reusable ViewModel for picking a GroupSubject (Subject + Group + Teacher)
/// across different flows such as assignments, lectures, grades, or attendance.
/// </summary>
[QueryProperty(nameof(FlowMode), "FlowMode")]
[QueryProperty(nameof(TargetRoute), "TargetRoute")]
[QueryProperty(nameof(GroupId), "GroupId")]
[QueryProperty(nameof(SubjectId), "SubjectId")]
[QueryProperty(nameof(TeacherId), "TeacherId")]
public class GroupSubjectPickerViewModel : INotifyPropertyChanged
{
    private readonly AppDbContext _dbContext;
    private readonly CurrentSession _session = CurrentSession.Instance;

    private string _flowMode = "Assignment";
    private string _targetRoute = nameof(AddUpdateGroupSubjectAssignmentPage);
    private int _groupId;
    private int _subjectId;
    private int? _teacherId;
    private string _searchText = string.Empty;
    private string _headerSubtitle = "اختر مجموعة المادة المراد العمل عليها";
    private string _countText = "0 مواد/مجموعات";
    private bool _isBusy;
    private bool _isEmpty;

    private List<GroupSubjectSelectionCardItem> _allItems = new();

    public GroupSubjectPickerViewModel()
    {
        _dbContext = _session.DbContext;

        RefreshCommand = new RelayCommand(async () => await LoadGroupSubjectsAsync(), () => !IsBusy);
        SelectGroupSubjectCommand = new RelayCommand<GroupSubjectSelectionCardItem>(async (item) => await OnSelectAsync(item), (_) => !IsBusy);
        CloseCommand = new RelayCommand(async () => await OnCloseAsync(), () => !IsBusy);

        _ = LoadGroupSubjectsAsync();
    }

    public ObservableCollection<GroupSubjectSelectionCardItem> GroupSubjects { get; } = new();

    public string FlowMode
    {
        get => _flowMode;
        set
        {
            if (SetProperty(ref _flowMode, string.IsNullOrWhiteSpace(value) ? "Assignment" : value.Trim()))
            {
                UpdateHeaderSubtitle();
            }
        }
    }

    public string TargetRoute
    {
        get => _targetRoute;
        set => SetProperty(ref _targetRoute, string.IsNullOrWhiteSpace(value) ? nameof(AddUpdateGroupSubjectAssignmentPage) : value.Trim());
    }

    public int GroupId
    {
        get => _groupId;
        set
        {
            if (SetProperty(ref _groupId, value))
            {
                _ = LoadGroupSubjectsAsync();
            }
        }
    }

    public int SubjectId
    {
        get => _subjectId;
        set
        {
            if (SetProperty(ref _subjectId, value))
            {
                _ = LoadGroupSubjectsAsync();
            }
        }
    }

    public int? TeacherId
    {
        get => _teacherId;
        set
        {
            if (SetProperty(ref _teacherId, value))
            {
                _ = LoadGroupSubjectsAsync();
            }
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                ApplyFilter();
            }
        }
    }

    public string HeaderSubtitle
    {
        get => _headerSubtitle;
        set => SetProperty(ref _headerSubtitle, value);
    }

    public string CountText
    {
        get => _countText;
        set => SetProperty(ref _countText, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(IsNotBusy));
                RaiseCanExecute();
            }
        }
    }

    public bool IsNotBusy => !IsBusy;

    public bool IsEmpty
    {
        get => _isEmpty;
        set => SetProperty(ref _isEmpty, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand SelectGroupSubjectCommand { get; }
    public ICommand CloseCommand { get; }

    private void UpdateHeaderSubtitle()
    {
        HeaderSubtitle = FlowMode switch
        {
            "Assignment" => "اختر مجموعة المادة لإضافة تكليف جديد إليها",
            "Lecture" => "اختر مجموعة المادة لإضافة محاضرة جديدة",
            "Grades" => "اختر مجموعة المادة لإدارة الدرجات",
            _ => "اختر مجموعة المادة المطلوبة للمتابعة"
        };
    }

    public async Task LoadGroupSubjectsAsync()
    {
        if (IsBusy) return;

        try
        {
            IsBusy = true;
            UpdateHeaderSubtitle();

            var query = _dbContext.GroupSubjects
                .AsNoTracking()
                .Include(gs => gs.Group)
                .Include(gs => gs.Subject)
                .Include(gs => gs.Teacher)
                .Where(gs => gs.Status != "Archived");

            if (_groupId > 0)
            {
                query = query.Where(gs => gs.GroupId == _groupId);
            }

            if (_subjectId > 0)
            {
                query = query.Where(gs => gs.SubjectId == _subjectId);
            }

            if (_teacherId.HasValue && _teacherId.Value > 0)
            {
                query = query.Where(gs => gs.TeacherId == _teacherId.Value || gs.TeacherId == null);
            }

            var rawList = await query
                .OrderBy(gs => gs.Id)
                .ToListAsync();

            var cards = rawList.Select(gs =>
            {
                string subjectName = gs.Subject?.Name ?? $"مادة #{gs.SubjectId}";
                string groupName = gs.Group?.Name ?? $"مجموعة #{gs.GroupId}";
                string teacherName = gs.Teacher?.Name ?? string.Empty;

                string timePart = $"{gs.StartTime:hh\\:mm} - {gs.EndTime:hh\\:mm}";
                string scheduleText = string.IsNullOrWhiteSpace(teacherName)
                    ? $"{gs.DayOfWeek} • {timePart}"
                    : $"{teacherName} • {gs.DayOfWeek} • {timePart}";

                return new GroupSubjectSelectionCardItem
                {
                    GroupSubjectId = gs.Id,
                    GroupId = gs.GroupId,
                    SubjectId = gs.SubjectId,
                    TeacherId = gs.TeacherId ?? _teacherId,
                    SubjectName = subjectName,
                    GroupName = groupName,
                    TeacherName = teacherName,
                    ScheduleText = scheduleText,
                    DisplayTitle = $"{subjectName} — {groupName}"
                };
            }).ToList();

            _allItems = cards;

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                ApplyFilter();
            });
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyFilter()
    {
        var filtered = string.IsNullOrWhiteSpace(SearchText)
            ? _allItems
            : _allItems.Where(x =>
                x.SubjectName.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                x.GroupName.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                x.TeacherName.Contains(SearchText, StringComparison.OrdinalIgnoreCase))
                .ToList();

        GroupSubjects.Clear();
        foreach (var item in filtered)
        {
            GroupSubjects.Add(item);
        }

        CountText = $"{GroupSubjects.Count} عنصر";
        IsEmpty = GroupSubjects.Count == 0;
    }

    private async Task OnSelectAsync(GroupSubjectSelectionCardItem? selected)
    {
        if (selected == null || Shell.Current == null || IsBusy)
            return;

        try
        {
            IsBusy = true;

            int resolvedTeacherId = selected.TeacherId
                ?? (_teacherId.HasValue && _teacherId.Value > 0 ? _teacherId.Value : _session.TeacherId);

            if (resolvedTeacherId <= 0)
            {
                resolvedTeacherId = await _dbContext.Teachers
                    .AsNoTracking()
                    .OrderBy(t => t.Id)
                    .Select(t => t.Id)
                    .FirstOrDefaultAsync();
            }

            var navigationParams = new Dictionary<string, object?>
            {
                ["GroupSubjectId"] = selected.GroupSubjectId,
                ["GroupId"] = selected.GroupId,
                ["SubjectId"] = selected.SubjectId,
                ["TeacherId"] = resolvedTeacherId > 0 ? resolvedTeacherId : null,
                ["FlowMode"] = FlowMode
            };

            string route = string.IsNullOrWhiteSpace(TargetRoute)
                ? nameof(AddUpdateGroupSubjectAssignmentPage)
                : TargetRoute;

            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await Shell.Current.GoToAsync(route, navigationParams);
            });
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OnCloseAsync()
    {
        if (Shell.Current != null)
        {
            await Shell.Current.GoToAsync("..");
        }
    }

    private void RaiseCanExecute()
    {
        (RefreshCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (SelectGroupSubjectCommand as RelayCommand<GroupSubjectSelectionCardItem>)?.RaiseCanExecuteChanged();
        (CloseCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private sealed class RelayCommand : ICommand
    {
        private readonly Func<Task> _execute;
        private readonly Func<bool>? _canExecute;

        public RelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged;
        public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

        public async void Execute(object? parameter)
        {
            if (CanExecute(parameter))
                await _execute();
        }

        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    private sealed class RelayCommand<T> : ICommand
    {
        private readonly Func<T?, Task> _execute;
        private readonly Func<T?, bool>? _canExecute;

        public RelayCommand(Func<T?, Task> execute, Func<T?, bool>? canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged;
        public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter is T typed ? typed : default) ?? true;

        public async void Execute(object? parameter)
        {
            if (CanExecute(parameter))
                await _execute(parameter is T typed ? typed : default);
        }

        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
