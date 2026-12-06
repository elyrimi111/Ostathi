using System;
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

/// <summary>
/// ViewModel for creating or updating a GroupSubjectAssignment record
/// with automatic GroupSubject and Teacher resolution, read-only creation date,
/// and delivery date strictly after creation date.
/// </summary>
[QueryProperty(nameof(AssignmentId), "AssignmentId")]
[QueryProperty(nameof(GroupSubjectId), "GroupSubjectId")]
[QueryProperty(nameof(GroupId), "GroupId")]
[QueryProperty(nameof(SubjectId), "SubjectId")]
[QueryProperty(nameof(TeacherId), "TeacherId")]
public class AddUpdateGroupSubjectAssignmentViewModel : INotifyPropertyChanged
{
    private readonly GroupSubjectAssignmentService _service;
    private readonly GroupSubjectService _groupSubjectService;
    private readonly AppDbContext _dbContext;

    private int _assignmentId;
    private int _groupSubjectId;
    private int _groupId;
    private int _subjectId;
    private int? _teacherId;
    private DateTime _assignedDate = DateTime.Today;
    private DateTime _dueDate = DateTime.Today.AddDays(1);
    private string _status = "Active";
    private string? _notes;
    private string _selectedGroupSubjectLabel = "جاري تحديد مجموعة المادة تلقائياً...";
    private bool _isBusy;

    public AddUpdateGroupSubjectAssignmentViewModel(GroupSubjectAssignmentService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _dbContext = CurrentSession.Instance.DbContext;
        _groupSubjectService = new GroupSubjectService(_dbContext);

        NormalizeDueDateToBeAfterAssignedDate();

        SaveCommand = new RelayCommand(async () => await SaveAsync(), () => !IsBusy);
        CancelCommand = new RelayCommand(async () => await CancelAsync(), () => !IsBusy);
        ClosePageCommand = new RelayCommand(async () => await CancelAsync(), () => !IsBusy);

        _ = InitializeAsync();
    }

    public int AssignmentId
    {
        get => _assignmentId;
        set
        {
            if (SetProperty(ref _assignmentId, value))
            {
                OnPropertyChanged(nameof(PageTitle));
                OnPropertyChanged(nameof(SaveButtonText));
                if (value > 0)
                {
                    _ = LoadAssignmentAsync();
                }
            }
        }
    }

    public int GroupSubjectId
    {
        get => _groupSubjectId;
        set
        {
            if (SetProperty(ref _groupSubjectId, value) && value > 0)
            {
                _ = EnsureGroupSubjectAutoAssignedAsync();
            }
        }
    }

    public int GroupId
    {
        get => _groupId;
        set => SetProperty(ref _groupId, value);
    }

    public int SubjectId
    {
        get => _subjectId;
        set => SetProperty(ref _subjectId, value);
    }

    public int? TeacherId
    {
        get => _teacherId;
        set => SetProperty(ref _teacherId, value);
    }

    // تاريخ الإنشاء: تلقائي عند الإنشاء الأول وغير قابل للتعديل
    public DateTime AssignedDate
    {
        get => _assignedDate;
        private set
        {
            if (SetProperty(ref _assignedDate, value.Date))
            {
                OnPropertyChanged(nameof(MinDueDate));
                NormalizeDueDateToBeAfterAssignedDate();
            }
        }
    }

    // الحد الأدنى لتاريخ التسليم: بعد تاريخ الإنشاء بيوم واحد على الأقل
    public DateTime MinDueDate => AssignedDate.Date.AddDays(1);

    // تاريخ التسليم: يجب أن يكون بعد تاريخ الإنشاء بيوم على الأقل
    public DateTime DueDate
    {
        get => _dueDate;
        set
        {
            var normalized = value.Date <= AssignedDate.Date
                ? AssignedDate.Date.AddDays(1)
                : value.Date;

            SetProperty(ref _dueDate, normalized);
        }
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public string? Notes
    {
        get => _notes;
        set => SetProperty(ref _notes, value);
    }

    public string SelectedGroupSubjectLabel
    {
        get => _selectedGroupSubjectLabel;
        set => SetProperty(ref _selectedGroupSubjectLabel, value);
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

    public string PageTitle => AssignmentId > 0 ? "تعديل تكليف المجموعة" : "إضافة تكليف للمجموعة";

    public string SaveButtonText => AssignmentId > 0 ? "حفظ التعديلات" : "إضافة التكليف";

    public ICommand SaveCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand ClosePageCommand { get; }

    private void NormalizeDueDateToBeAfterAssignedDate()
    {
        var minAllowed = AssignedDate.Date.AddDays(1);
        if (_dueDate.Date <= AssignedDate.Date)
        {
            _dueDate = minAllowed;
            OnPropertyChanged(nameof(DueDate));
        }
    }

    private async Task<int?> ResolveDefaultTeacherIdAsync(GroupSubject? targetGs)
    {
        if (_teacherId.HasValue && _teacherId.Value > 0)
            return _teacherId.Value;

        if (targetGs?.TeacherId.HasValue == true && targetGs.TeacherId.Value > 0)
            return targetGs.TeacherId.Value;

        if (CurrentSession.Instance.TeacherId > 0)
            return CurrentSession.Instance.TeacherId;

        return await _dbContext.Teachers
            .AsNoTracking()
            .OrderBy(t => t.Id)
            .Select(t => (int?)t.Id)
            .FirstOrDefaultAsync();
    }

    public async Task InitializeAsync()
    {
        if (IsBusy) return;

        try
        {
            IsBusy = true;

            if (AssignmentId > 0)
            {
                var existing = await _service.GetByIdAsync(AssignmentId);
                if (existing != null)
                {
                    _groupSubjectId = existing.GroupSubjectId;
                    OnPropertyChanged(nameof(GroupSubjectId));

                    _teacherId = existing.TeacherId;
                    OnPropertyChanged(nameof(TeacherId));

                    var createdDate = existing.AssignedDate != default ? existing.AssignedDate.Date : DateTime.Today;
                    AssignedDate = createdDate;
                    DueDate = existing.DueDate != default && existing.DueDate.Date > createdDate
                        ? existing.DueDate.Date
                        : createdDate.AddDays(1);

                    Status = existing.Status;
                    Notes = existing.Notes;
                }
            }
            else
            {
                AssignedDate = DateTime.Today;
                DueDate = DateTime.Today.AddDays(1);
            }

            await EnsureGroupSubjectAutoAssignedAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task EnsureGroupSubjectAutoAssignedAsync()
    {
        var groupSubjects = await _dbContext.GroupSubjects
            .AsNoTracking()
            .Include(gs => gs.Group)
            .Include(gs => gs.Subject)
            .Where(gs => gs.Status != "Archived")
            .OrderBy(gs => gs.Id)
            .ToListAsync();

        GroupSubject? targetGs = null;

        if (_groupSubjectId > 0)
        {
            targetGs = groupSubjects.FirstOrDefault(gs => gs.Id == _groupSubjectId);
        }

        if (targetGs == null && _groupId > 0 && _subjectId > 0)
        {
            targetGs = groupSubjects.FirstOrDefault(gs => gs.GroupId == _groupId && gs.SubjectId == _subjectId);
            if (targetGs == null)
            {
                bool assigned = await _groupSubjectService.AssignSubjectToGroupAsync(_groupId, _subjectId);
                if (assigned)
                {
                    groupSubjects = await _dbContext.GroupSubjects
                        .AsNoTracking()
                        .Include(gs => gs.Group)
                        .Include(gs => gs.Subject)
                        .Where(gs => gs.Status != "Archived")
                        .OrderBy(gs => gs.Id)
                        .ToListAsync();

                    targetGs = groupSubjects.FirstOrDefault(gs => gs.GroupId == _groupId && gs.SubjectId == _subjectId);
                }
            }
        }

        if (targetGs == null && _groupId > 0)
        {
            targetGs = groupSubjects.FirstOrDefault(gs => gs.GroupId == _groupId);
        }

        if (targetGs == null && _subjectId > 0)
        {
            targetGs = groupSubjects.FirstOrDefault(gs => gs.SubjectId == _subjectId);
        }

        if (targetGs == null && groupSubjects.Count == 0)
        {
            int defaultGroupId = await _dbContext.Groups
                .AsNoTracking()
                .OrderBy(g => g.Id)
                .Select(g => g.Id)
                .FirstOrDefaultAsync();

            int defaultSubjectId = await _dbContext.Subjects
                .AsNoTracking()
                .OrderBy(s => s.Id)
                .Select(s => s.Id)
                .FirstOrDefaultAsync();

            if (defaultGroupId > 0 && defaultSubjectId > 0)
            {
                bool assigned = await _groupSubjectService.AssignSubjectToGroupAsync(defaultGroupId, defaultSubjectId);
                if (assigned)
                {
                    groupSubjects = await _dbContext.GroupSubjects
                        .AsNoTracking()
                        .Include(gs => gs.Group)
                        .Include(gs => gs.Subject)
                        .Where(gs => gs.Status != "Archived")
                        .OrderBy(gs => gs.Id)
                        .ToListAsync();

                    targetGs = groupSubjects.FirstOrDefault();
                }
            }
        }

        targetGs ??= groupSubjects.FirstOrDefault();
        int? resolvedTeacher = await ResolveDefaultTeacherIdAsync(targetGs);

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            if (resolvedTeacher.HasValue)
            {
                _teacherId = resolvedTeacher.Value;
                OnPropertyChanged(nameof(TeacherId));
            }

            if (targetGs != null)
            {
                _groupSubjectId = targetGs.Id;
                OnPropertyChanged(nameof(GroupSubjectId));
                SelectedGroupSubjectLabel = $"{targetGs.Subject?.Name ?? $"مادة #{targetGs.SubjectId}"} — {targetGs.Group?.Name ?? $"مجموعة #{targetGs.GroupId}"}";
            }
            else
            {
                SelectedGroupSubjectLabel = "لا توجد مجموعة مادة متاحة";
            }
        });
    }

    public async Task LoadAssignmentAsync()
    {
        if (AssignmentId <= 0 || IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            var existing = await _service.GetByIdAsync(AssignmentId);
            if (existing is null)
            {
                return;
            }

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                _groupSubjectId = existing.GroupSubjectId;
                OnPropertyChanged(nameof(GroupSubjectId));

                _teacherId = existing.TeacherId;
                OnPropertyChanged(nameof(TeacherId));

                var createdDate = existing.AssignedDate != default ? existing.AssignedDate.Date : DateTime.Today;
                AssignedDate = createdDate;
                DueDate = existing.DueDate != default && existing.DueDate.Date > createdDate
                    ? existing.DueDate.Date
                    : createdDate.AddDays(1);

                Status = existing.Status;
                Notes = existing.Notes;
            });

            await EnsureGroupSubjectAutoAssignedAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task SaveAsync()
    {
        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;

            if (_groupSubjectId <= 0)
            {
                await EnsureGroupSubjectAutoAssignedAsync();
            }

            if (_groupSubjectId <= 0)
            {
                return;
            }

            var targetGs = await _dbContext.GroupSubjects
                .AsNoTracking()
                .FirstOrDefaultAsync(gs => gs.Id == _groupSubjectId);

            int? effectiveTeacherId = await ResolveDefaultTeacherIdAsync(targetGs);

            DateTime effectiveAssignedDate = AssignmentId > 0
                ? AssignedDate.Date
                : DateTime.Today;

            DateTime effectiveDueDate = DueDate.Date <= effectiveAssignedDate
                ? effectiveAssignedDate.AddDays(1)
                : DueDate.Date;

            bool success = AssignmentId > 0
                ? await _service.UpdateAssignmentAsync(AssignmentId, _groupSubjectId, effectiveAssignedDate, effectiveDueDate, Status, Notes, effectiveTeacherId)
                : await _service.CreateAssignmentAsync(_groupSubjectId, effectiveAssignedDate, effectiveDueDate, Status, Notes, effectiveTeacherId);

            if (success && Shell.Current != null)
            {
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    await Shell.Current.GoToAsync("..");
                });
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task CancelAsync()
    {
        if (Shell.Current != null)
        {
            await Shell.Current.GoToAsync("..");
        }
    }

    private void RaiseCanExecute()
    {
        (SaveCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (CancelCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (ClosePageCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (Equals(field, value))
        {
            return false;
        }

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
            {
                await _execute();
            }
        }

        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
