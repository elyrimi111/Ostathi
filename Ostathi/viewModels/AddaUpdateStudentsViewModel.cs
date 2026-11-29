using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Ostathi.Services;

namespace Ostathi;

public class AddaUpdateStudentsViewModel : BaseViewModel, IQueryAttributable
{
    private readonly StudentService _studentService;
    private readonly TeacherStudentNoteService _noteService;
    private int _studentId = 0; // Holds the ID for update operations (0 for new student)
    private int _currentTeacherId = 1; // Default teacher ID; update with active logged-in teacher ID if available

    private string _firstName = string.Empty;
    private string _secondName = string.Empty;
    private string _thirdName = string.Empty;
    private string _lastName = string.Empty;
    private string _academicId = string.Empty;
    private string _phoneNumber = string.Empty;
    private string? _selectedMajor;
    private string? _selectedYear;
    private string? _selectedGroupText;
    private int _groupId;
    private int _majorId;

    private string _newNoteContent = string.Empty;
    private string? _selectedNoteCategory = "General";
    private bool _hasStudentNotesSection;

    public string FirstName
    {
        get => _firstName;
        set => SetProperty(ref _firstName, value);
    }

    public string SecondName
    {
        get => _secondName;
        set => SetProperty(ref _secondName, value);
    }

    public string ThirdName
    {
        get => _thirdName;
        set => SetProperty(ref _thirdName, value);
    }

    public string LastName
    {
        get => _lastName;
        set => SetProperty(ref _lastName, value);
    }

    public string AcademicId
    {
        get => _academicId;
        set => SetProperty(ref _academicId, value);
    }

    public string PhoneNumber
    {
        get => _phoneNumber;
        set => SetProperty(ref _phoneNumber, value);
    }

    // For select Major in the variable
    public string? SelectedMajor
    {
        get => _selectedMajor;
        set
        {
            if (SetProperty(ref _selectedMajor, value))
            {
                _majorId = value switch
                {
                    "علوم الحاسب (CIS)" => 1,
                    "تقنية المعلومات (IT)" => 2,
                    "هندسة البرمجيات (SE)" => 3,
                    _ => 1
                };
            }
        }
    }

    public int MajorId
    {
        get => _majorId;
        set => SetProperty(ref _majorId, value);
    }

    public string? SelectedYear
    {
        get => _selectedYear;
        set => SetProperty(ref _selectedYear, value);
    }

    public string? SelectedGroupText
    {
        get => _selectedGroupText;
        set
        {
            if (SetProperty(ref _selectedGroupText, value))
            {
                // Map group text selection to GroupId integer
                _groupId = value switch
                {
                    "مجموعة C#" => 1,
                    "مجموعة قواعد البيانات" => 2,
                    "مجموعة MAUI" => 3,
                    _ => 1
                };
            }
        }
    }

    public int GroupId
    {
        get => _groupId;
        set => SetProperty(ref _groupId, value);
    }

    // Teacher-student note fields
    public string NewNoteContent
    {
        get => _newNoteContent;
        set => SetProperty(ref _newNoteContent, value);
    }

    public string? SelectedNoteCategory
    {
        get => _selectedNoteCategory;
        set => SetProperty(ref _selectedNoteCategory, value);
    }

    // Show notes section when editing an existing student
    public bool HasStudentNotesSection
    {
        get => _hasStudentNotesSection;
        set => SetProperty(ref _hasStudentNotesSection, value);
    }

    public ObservableCollection<TeacherStudentNote> StudentNotes { get; } = new();

    public ICommand SaveCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand AddNoteCommand { get; }
    public ICommand DeleteNoteCommand { get; }

    // Inject StudentService and TeacherStudentNoteService via Dependency Injection
    public AddaUpdateStudentsViewModel(StudentService studentService, TeacherStudentNoteService? noteService = null)
    {
        _studentService = studentService;
        _noteService = noteService ?? new TeacherStudentNoteService();

        SaveCommand = new Command(OnSave);
        CancelCommand = new Command(OnCancel);
        AddNoteCommand = new Command(async () => await OnAddNoteAsync());
        DeleteNoteCommand = new Command<TeacherStudentNote>(async (note) => await OnDeleteNoteAsync(note));
    }

    // Receives query navigation parameters to populate data when editing an existing student
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("TeacherId", out var teacherIdObj) && teacherIdObj is int tId && tId > 0)
        {
            _currentTeacherId = tId;
        }

        if (query.TryGetValue("Student", out var studentObj) && studentObj is Student student)
        {
            _studentId = student.Id;
            HasStudentNotesSection = _studentId > 0;

            FirstName = student.FirstName;
            SecondName = student.SecondName;
            ThirdName = student.ThirdName;
            LastName = student.LastName;
            AcademicId = student.AcademicId;
            GroupId = student.GroupId;
            MajorId = student.MajorId;
            SelectedYear = student.AcademicYear;

            // Map GroupId back to Picker text
            SelectedGroupText = student.GroupId switch
            {
                1 => "مجموعة C#",
                2 => "مجموعة قواعد البيانات",
                3 => "مجموعة MAUI",
                _ => null
            };

            // Map MajorId back to Picker text
            SelectedMajor = student.MajorId switch
            {
                1 => "علوم الحاسب (CIS)",
                2 => "تقنية المعلومات (IT)",
                3 => "هندسة البرمجيات (SE)",
                _ => null
            };

            if (_studentId > 0)
            {
                _ = LoadStudentNotesAsync();
            }
        }
    }

    private async Task LoadStudentNotesAsync()
    {
        if (_studentId <= 0) return;

        try
        {
            var notes = await _noteService.GetByStudentIdAsync(_studentId);
            MainThread.BeginInvokeOnMainThread(() =>
            {
                StudentNotes.Clear();
                foreach (var note in notes)
                {
                    StudentNotes.Add(note);
                }
            });
        }
        catch (Exception ex)
        {
            if (Shell.Current != null)
            {
                await Shell.Current.DisplayAlert("Database Error", $"Failed to load notes: {ex.Message}", "OK");
            }
        }
    }

    private async Task OnAddNoteAsync()
    {
        if (_studentId <= 0)
        {
            if (Shell.Current != null)
            {
                await Shell.Current.DisplayAlert("Info", "Save the student first before adding notes.", "OK");
            }
            return;
        }

        if (string.IsNullOrWhiteSpace(NewNoteContent))
        {
            if (Shell.Current != null)
            {
                await Shell.Current.DisplayAlert("Warning", "Please enter note text first.", "OK");
            }
            return;
        }

        try
        {
            string category = string.IsNullOrWhiteSpace(SelectedNoteCategory) ? "General" : SelectedNoteCategory!;
            await _noteService.AddAsync(_currentTeacherId, _studentId, NewNoteContent, category);

            NewNoteContent = string.Empty;
            await LoadStudentNotesAsync();
        }
        catch (Exception ex)
        {
            string errorDetails = ex.InnerException?.Message ?? ex.Message;
            if (Shell.Current != null)
            {
                await Shell.Current.DisplayAlert("Database Error", $"Failed to add note: {errorDetails}", "OK");
            }
        }
    }

    private async Task OnDeleteNoteAsync(TeacherStudentNote? note)
    {
        if (note == null || Shell.Current == null) return;

        bool confirm = await Shell.Current.DisplayAlert(
            "Confirm Delete",
            "Do you want to delete this note?",
            "Delete",
            "Cancel");

        if (!confirm) return;

        try
        {
            bool deleted = await _noteService.DeleteAsync(note.Id);
            if (deleted)
            {
                await LoadStudentNotesAsync();
            }
        }
        catch (Exception ex)
        {
            string errorDetails = ex.InnerException?.Message ?? ex.Message;
            await Shell.Current.DisplayAlert("Database Error", $"Failed to delete note: {errorDetails}", "OK");
        }
    }

    private async void OnSave()
    {
        if (string.IsNullOrWhiteSpace(FirstName))
        {
            await Shell.Current.DisplayAlert("Warning", "Please enter the student's first name", "OK");
            return;
        }

        try
        {
            // 1. Prepare student data including MajorId & GroupId foreign keys
            var student = new Student
            {
                Id = _studentId,
                FirstName = FirstName,
                SecondName = SecondName,
                ThirdName = ThirdName,
                LastName = LastName,
                AcademicId = AcademicId,
                MajorId = _majorId > 0 ? _majorId : 1, // ربط المعرف الأجنبي للتخصص
                GroupId = _groupId > 0 ? _groupId : 1, // ربط المعرف الأجنبي للمجموعة
                AcademicYear = SelectedYear ?? string.Empty
            };

            // 2. Perform actual save or update operation in SQLite database via service
            await _studentService.SaveStudentAsync(student);

            // 3. Send instant notification via MessengerService to update student list UI
            MessengerService.NotifyStudentAdded();

            await Shell.Current.DisplayAlert("Success", "Student data saved successfully", "OK");
            await Shell.Current.GoToAsync(".."); // Return to the previous page
        }
        catch (Exception ex)
        {
            // Catch and display detailed error message if database save fails
            string errorDetails = ex.InnerException?.Message ?? ex.Message;
            await Shell.Current.DisplayAlert("Database Error", $"Failed to save student: {errorDetails}", "OK");
        }
    }

    private async void OnCancel()
    {
        await Shell.Current.GoToAsync("..");
    }
}
