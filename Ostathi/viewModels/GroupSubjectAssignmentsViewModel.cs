using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;

namespace Ostathi;

/// <summary>
/// ViewModel for displaying and navigating to create or edit GroupSubjectAssignment records.
/// </summary>
[QueryProperty(nameof(GroupSubjectId), "GroupSubjectId")]
public class GroupSubjectAssignmentsViewModel : INotifyPropertyChanged
{
    // Service responsible for GroupSubjectAssignment data access
    private readonly GroupSubjectAssignmentService _service;

    private int _groupSubjectId;
    private bool _isBusy;

    // Initializes collection and navigation commands
    public GroupSubjectAssignmentsViewModel(GroupSubjectAssignmentService service)
    {
        _service = service;
        Assignments = new ObservableCollection<GroupSubjectAssignment>();

        LoadCommand = new RelayCommand(async () => await LoadAsync());
        AddCommand = new RelayCommand(async () => await AddAssignmentAsync(), () => !IsBusy);
        EditCommand = new RelayCommand<GroupSubjectAssignment>(async item => await EditAssignmentAsync(item), _ => !IsBusy);
        DeleteCommand = new RelayCommand<GroupSubjectAssignment>(async item => await DeleteAssignmentAsync(item), _ => !IsBusy);
    }

    // Assignments for the active GroupSubject
    public ObservableCollection<GroupSubjectAssignment> Assignments { get; }

    // Active GroupSubject identifier passed via Shell navigation
    public int GroupSubjectId
    {
        get => _groupSubjectId;
        set
        {
            if (SetProperty(ref _groupSubjectId, value) && value > 0)
            {
                _ = LoadAsync();
            }
        }
    }

    // Indicates whether an async operation is running
    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RaiseCanExecute();
            }
        }
    }

    // Commands bound to the view
    public ICommand LoadCommand { get; }
    public ICommand AddCommand { get; }
    public ICommand EditCommand { get; }
    public ICommand DeleteCommand { get; }

    // Loads assignments for the active GroupSubjectId
    public async Task LoadAsync()
    {
        if (GroupSubjectId <= 0 || IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            var items = await _service.GetByGroupSubjectIdAsync(GroupSubjectId);

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                Assignments.Clear();
                foreach (var item in items)
                {
                    Assignments.Add(item);
                }
            });
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Navigates to AddUpdateGroupSubjectAssignmentPage in add mode
    public async Task AddAssignmentAsync()
    {
        if (GroupSubjectId <= 0 || Shell.Current is null)
        {
            return;
        }

        await Shell.Current.GoToAsync(
            $"{nameof(AddUpdateGroupSubjectAssignmentPage)}?GroupSubjectId={GroupSubjectId}");
    }

    // Navigates to AddUpdateGroupSubjectAssignmentPage in edit mode
    public async Task EditAssignmentAsync(GroupSubjectAssignment? assignment)
    {
        if (assignment is null || Shell.Current is null)
        {
            return;
        }

        int targetGroupSubjectId = assignment.GroupSubjectId > 0 ? assignment.GroupSubjectId : GroupSubjectId;
        await Shell.Current.GoToAsync(
            $"{nameof(AddUpdateGroupSubjectAssignmentPage)}?AssignmentId={assignment.Id}&GroupSubjectId={targetGroupSubjectId}");
    }

    // Deletes a specific GroupSubjectAssignment and refreshes the list
    public async Task DeleteAssignmentAsync(GroupSubjectAssignment? assignment)
    {
        if (assignment is null || IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            if (await _service.DeleteAssignmentAsync(assignment.Id))
            {
                await LoadAsync();
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    // Refreshes CanExecute state for commands
    private void RaiseCanExecute()
    {
        (AddCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (EditCommand as RelayCommand<GroupSubjectAssignment>)?.RaiseCanExecuteChanged();
        (DeleteCommand as RelayCommand<GroupSubjectAssignment>)?.RaiseCanExecuteChanged();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    // Updates field and raises PropertyChanged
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

    // Non-parameterized async command implementation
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

    // Parameterized async command implementation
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

        public bool CanExecute(object? parameter)
        {
            if (_canExecute is null)
            {
                return true;
            }

            return parameter is T typed ? _canExecute(typed) : _canExecute(default);
        }

        public async void Execute(object? parameter)
        {
            if (!CanExecute(parameter))
            {
                return;
            }

            if (parameter is T typed)
            {
                await _execute(typed);
            }
            else
            {
                await _execute(default);
            }
        }

        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
