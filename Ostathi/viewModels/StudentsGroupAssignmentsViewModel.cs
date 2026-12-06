using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Ostathi;

/// <summary>
/// ViewModel for managing subject group assignments.
/// </summary>
public class StudentsGroupAssignmentsViewModel : INotifyPropertyChanged
{
    private readonly StudentsGroupAssignmentService _assignmentService;

    private int _groupSubjectId;
    private string _groupSubject = string.Empty;
    private string _title = string.Empty;
    private string _description = string.Empty;
    private DateTime _dueDate = DateTime.Today.AddDays(7);
    private AssignmentStatus _selectedStatus = AssignmentStatus.Pending;
    private double? _grade;
    private double _maxGrade = 100;
    private string? _notes;
    private StudentsGroupAssignment? _selectedAssignment;
    private bool _isBusy;

    // Initializes the ViewModel with the group assignment service
    public StudentsGroupAssignmentsViewModel(StudentsGroupAssignmentService assignmentService)
    {
        _assignmentService = assignmentService;

        Assignments = new ObservableCollection<StudentsGroupAssignment>();
        StatusOptions = Enum.GetValues<AssignmentStatus>();

        LoadAssignmentsCommand = new RelayCommand(async () => await LoadAssignmentsAsync());
        AddAssignmentCommand = new RelayCommand(async () => await AddAssignmentAsync(), () => !IsBusy);
        UpdateAssignmentCommand = new RelayCommand(async () => await UpdateAssignmentAsync(), () => !IsBusy && SelectedAssignment is not null);
        DeleteAssignmentCommand = new RelayCommand(async () => await DeleteAssignmentAsync(), () => !IsBusy && SelectedAssignment is not null);
        ClearFormCommand = new RelayCommand(ClearForm);
    }

    // Collection of assignments for the active group subject
    public ObservableCollection<StudentsGroupAssignment> Assignments { get; }

    // Available assignment status options
    public AssignmentStatus[] StatusOptions { get; }

    // Target group subject identifier
    public int GroupSubjectId
    {
        get => _groupSubjectId;
        set => SetProperty(ref _groupSubjectId, value);
    }

    // Target group subject display label
    public string GroupSubject
    {
        get => _groupSubject;
        set => SetProperty(ref _groupSubject, value);
    }

    // Assignment title
    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    // Assignment description
    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    // Assignment due date
    public DateTime DueDate
    {
        get => _dueDate;
        set => SetProperty(ref _dueDate, value);
    }

    // Selected submission status
    public AssignmentStatus SelectedStatus
    {
        get => _selectedStatus;
        set => SetProperty(ref _selectedStatus, value);
    }

    // Grade assigned to the assignment
    public double? Grade
    {
        get => _grade;
        set => SetProperty(ref _grade, value);
    }

    // Maximum grade for the assignment
    public double MaxGrade
    {
        get => _maxGrade;
        set => SetProperty(ref _maxGrade, value);
    }

    // Optional notes
    public string? Notes
    {
        get => _notes;
        set => SetProperty(ref _notes, value);
    }

    // Selected item in the assignments list
    public StudentsGroupAssignment? SelectedAssignment
    {
        get => _selectedAssignment;
        set
        {
            if (SetProperty(ref _selectedAssignment, value))
            {
                LoadSelectedIntoForm(value);
                RaiseCommandCanExecuteChanged();
            }
        }
    }

    // Indicates whether a database operation is running
    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RaiseCommandCanExecuteChanged();
            }
        }
    }

    // Commands bound to the UI
    public ICommand LoadAssignmentsCommand { get; }
    public ICommand AddAssignmentCommand { get; }
    public ICommand UpdateAssignmentCommand { get; }
    public ICommand DeleteAssignmentCommand { get; }
    public ICommand ClearFormCommand { get; }

    // Loads assignments for the current GroupSubjectId
    public async Task LoadAssignmentsAsync()
    {
        if (GroupSubjectId <= 0 || IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            var items = await _assignmentService.GetByGroupSubjectIdAsync(GroupSubjectId);

            Assignments.Clear();
            foreach (var item in items)
            {
                Assignments.Add(item);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Adds a new assignment to the database
    public async Task AddAssignmentAsync()
    {
        if (string.IsNullOrWhiteSpace(Title) || GroupSubjectId <= 0 || IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;

            var assignment = new StudentsGroupAssignment
            {
                GroupSubjectId = GroupSubjectId,
                GroupSubject = GroupSubject.Trim(),
                Title = Title.Trim(),
                Description = Description.Trim(),
                AssignedDate = DateTime.Now,
                DueDate = DueDate,
                SubmittedDate = SelectedStatus is AssignmentStatus.Submitted or AssignmentStatus.Late ? DateTime.Now : null,
                Status = SelectedStatus,
                Grade = Grade,
                MaxGrade = MaxGrade,
                Notes = Notes
            };

            var created = await _assignmentService.AddAsync(assignment);
            Assignments.Insert(0, created);
            ClearForm();
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Updates the selected assignment
    public async Task UpdateAssignmentAsync()
    {
        if (SelectedAssignment is null || string.IsNullOrWhiteSpace(Title) || IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;

            SelectedAssignment.GroupSubjectId = GroupSubjectId;
            SelectedAssignment.GroupSubject = GroupSubject.Trim();
            SelectedAssignment.Title = Title.Trim();
            SelectedAssignment.Description = Description.Trim();
            SelectedAssignment.DueDate = DueDate;
            SelectedAssignment.Status = SelectedStatus;
            SelectedAssignment.SubmittedDate = SelectedStatus is AssignmentStatus.Submitted or AssignmentStatus.Late
                ? SelectedAssignment.SubmittedDate ?? DateTime.Now
                : null;
            SelectedAssignment.Grade = Grade;
            SelectedAssignment.MaxGrade = MaxGrade;
            SelectedAssignment.Notes = Notes;

            var updated = await _assignmentService.UpdateAsync(SelectedAssignment);
            if (updated)
            {
                await LoadAssignmentsAsync();
                ClearForm();
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Deletes the selected assignment
    public async Task DeleteAssignmentAsync()
    {
        if (SelectedAssignment is null || IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            var deleted = await _assignmentService.DeleteAsync(SelectedAssignment.Id);
            if (deleted)
            {
                Assignments.Remove(SelectedAssignment);
                ClearForm();
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Populates form fields from the selected assignment
    private void LoadSelectedIntoForm(StudentsGroupAssignment? assignment)
    {
        if (assignment is null)
        {
            return;
        }

        GroupSubjectId = assignment.GroupSubjectId;
        GroupSubject = assignment.GroupSubject;
        Title = assignment.Title;
        Description = assignment.Description;
        DueDate = assignment.DueDate;
        SelectedStatus = assignment.Status;
        Grade = assignment.Grade;
        MaxGrade = assignment.MaxGrade;
        Notes = assignment.Notes;
    }

    // Resets input fields to default values
    public void ClearForm()
    {
        SelectedAssignment = null;
        Title = string.Empty;
        Description = string.Empty;
        DueDate = DateTime.Today.AddDays(7);
        SelectedStatus = AssignmentStatus.Pending;
        Grade = null;
        MaxGrade = 100;
        Notes = null;
    }

    // Updates CanExecute state for commands
    private void RaiseCommandCanExecuteChanged()
    {
        (AddAssignmentCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (UpdateAssignmentCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (DeleteAssignmentCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (Equals(field, value))
        {
            return false;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }

    // Lightweight ICommand implementation for async and sync actions
    private sealed class RelayCommand : ICommand
    {
        private readonly Func<Task>? _asyncExecute;
        private readonly Action? _execute;
        private readonly Func<bool>? _canExecute;

        public RelayCommand(Func<Task> asyncExecute, Func<bool>? canExecute = null)
        {
            _asyncExecute = asyncExecute;
            _canExecute = canExecute;
        }

        public RelayCommand(Action execute, Func<bool>? canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

        public async void Execute(object? parameter)
        {
            if (!CanExecute(parameter))
            {
                return;
            }

            if (_asyncExecute is not null)
            {
                await _asyncExecute();
            }
            else
            {
                _execute?.Invoke();
            }
        }

        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
