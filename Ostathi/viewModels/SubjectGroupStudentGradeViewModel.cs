using System;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.Controls;

namespace Ostathi;

[QueryProperty(nameof(GradeId), "GradeId")]
[QueryProperty(nameof(StudentId), "StudentId")]
[QueryProperty(nameof(GroupSubjectId), "GroupSubjectId")]
public partial class SubjectGroupStudentGradeViewModel : ObservableObject
{
    private readonly SubjectGroupStudentGradeService _gradeService;
    private readonly AppDbContext _context;
    private bool _isLoading;

    [ObservableProperty]
    private int _gradeId;

    [ObservableProperty]
    private int _studentId;

    [ObservableProperty]
    private int _groupSubjectId;

    [ObservableProperty]
    private string _studentFullName = string.Empty;

    [ObservableProperty]
    private string _academicId = string.Empty;

    [ObservableProperty]
    private string _subjectName = string.Empty;

    [ObservableProperty]
    private double _attendance;

    [ObservableProperty]
    private double _assignments;

    [ObservableProperty]
    private double _midterm;

    [ObservableProperty]
    private double _final;

    // حساب المجموع الكلي تلقائياً عند تغير أي درجة
    public double Total => Attendance + Assignments + Midterm + Final;

    public ICommand LoadDataCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand DeleteCommand { get; }

    public SubjectGroupStudentGradeViewModel(SubjectGroupStudentGradeService gradeService, AppDbContext context)
    {
        _gradeService = gradeService;
        _context = context;

        LoadDataCommand = new AsyncRelayCommand(InitializeDataAsync);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync);
    }

    partial void OnStudentIdChanged(int value)
    {
        if (value > 0 && !_isLoading)
        {
            _ = InitializeDataAsync();
        }
    }

    partial void OnGradeIdChanged(int value)
    {
        if (value > 0 && !_isLoading)
        {
            _ = InitializeDataAsync();
        }
    }

    partial void OnGroupSubjectIdChanged(int value)
    {
        if (value > 0 && !_isLoading)
        {
            _ = LoadSubjectNameAsync();
        }
    }

    // جلب اسم المادة عبر GroupSubjectId -> SubjectId
    private async Task LoadSubjectNameAsync()
    {
        if (GroupSubjectId <= 0)
        {
            SubjectName = string.Empty;
            return;
        }

        var subjectName = await (
            from gs in _context.GroupSubjects.AsNoTracking()
            join s in _context.Subjects.AsNoTracking() on gs.SubjectId equals s.Id
            where gs.Id == GroupSubjectId
            select s.Name
        ).FirstOrDefaultAsync();

        if (!string.IsNullOrWhiteSpace(subjectName))
        {
            SubjectName = subjectName;
            return;
        }

        var groupSubject = await _context.GroupSubjects
            .AsNoTracking()
            .FirstOrDefaultAsync(gs => gs.Id == GroupSubjectId);

        SubjectName = groupSubject != null ? $"مادة #{groupSubject.SubjectId}" : string.Empty;
    }

    // جلب بيانات الطالب والمادة والسجل المسجل مسبقاً
    public async Task InitializeDataAsync()
    {
        if (_isLoading)
            return;

        _isLoading = true;
        try
        {
            if (GradeId > 0)
            {
                var grade = await _gradeService.GetByIdAsync(GradeId);
                if (grade != null)
                {
                    Attendance = grade.Attendance;
                    Assignments = grade.Assignments;
                    Midterm = grade.Midterm;
                    Final = grade.Final;

                    if (StudentId <= 0 && grade.StudentId > 0)
                        StudentId = grade.StudentId;

                    if (GroupSubjectId <= 0 && grade.GroupSubjectId > 0)
                        GroupSubjectId = grade.GroupSubjectId;
                }
            }
            else if (StudentId > 0 && GroupSubjectId > 0)
            {
                // في حال فتح الشاشة لـ StudentId و GroupSubjectId بدون تمرير GradeId، نتحقق إن كان هناك سجل سابق
                var existingGrade = await _context.SubjectGroupStudentGrades
                    .AsNoTracking()
                    .FirstOrDefaultAsync(g => g.StudentId == StudentId && g.GroupSubjectId == GroupSubjectId);

                if (existingGrade != null)
                {
                    GradeId = existingGrade.Id;
                    Attendance = existingGrade.Attendance;
                    Assignments = existingGrade.Assignments;
                    Midterm = existingGrade.Midterm;
                    Final = existingGrade.Final;
                }
            }

            if (StudentId > 0)
            {
                var student = await _context.Students
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Id == StudentId);

                if (student != null)
                {
                    StudentFullName = $"{student.FirstName} {student.SecondName} {student.ThirdName} {student.LastName}".Trim();
                    AcademicId = student.AcademicId ?? string.Empty;
                }
            }

            if (GroupSubjectId > 0)
            {
                await LoadSubjectNameAsync();
            }
        }
        finally
        {
            _isLoading = false;
        }
    }

    partial void OnAttendanceChanged(double value) => OnPropertyChanged(nameof(Total));
    partial void OnAssignmentsChanged(double value) => OnPropertyChanged(nameof(Total));
    partial void OnMidtermChanged(double value) => OnPropertyChanged(nameof(Total));
    partial void OnFinalChanged(double value) => OnPropertyChanged(nameof(Total));

    // حفظ أو تحديث درجات الطالب
    private async Task SaveAsync()
    {
        if (StudentId <= 0 || GroupSubjectId <= 0)
        {
            if (Shell.Current != null)
            {
                await Shell.Current.DisplayAlert("تنبيه", "بيانات الطالب أو المادة غير مكتملة", "موافق");
            }
            return;
        }

        var gradeRecord = new SubjectGroupStudentGrade
        {
            Id = GradeId,
            StudentId = StudentId,
            GroupSubjectId = GroupSubjectId,
            Attendance = Attendance,
            Assignments = Assignments,
            Midterm = Midterm,
            Final = Final
        };

        bool success = await _gradeService.SaveAsync(gradeRecord);
        if (success)
        {
            GradeId = gradeRecord.Id;

            if (Shell.Current != null)
            {
                await Shell.Current.DisplayAlert("نجاح", "تم حفظ درجات الطالب بنجاح", "موافق");
                await Shell.Current.GoToAsync("..");
            }
        }
        else if (Shell.Current != null)
        {
            await Shell.Current.DisplayAlert("خطأ", "فشل في حفظ البيانات", "موافق");
        }
    }

    // حذف السجل
    private async Task DeleteAsync()
    {
        if (GradeId <= 0)
        {
            if (Shell.Current != null)
                await Shell.Current.GoToAsync("..");
            return;
        }

        if (Shell.Current == null)
            return;

        bool confirm = await Shell.Current.DisplayAlert("تأكيد الحذف", "هل أنت متأكد من حذف سجل درجات هذا الطالب؟", "نعم", "إلغاء");
        if (!confirm)
            return;

        bool success = await _gradeService.DeleteAsync(GradeId);
        if (success)
        {
            await Shell.Current.GoToAsync("..");
        }
        else
        {
            await Shell.Current.DisplayAlert("خطأ", "فشل في حذف السجل", "موافق");
        }
    }
}
