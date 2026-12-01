using Microsoft.Maui.Controls;

namespace Ostathi;

public partial class GroupSubjectStudentGradeCardView : ContentView
{
    public static readonly BindableProperty StudentNameProperty =
        BindableProperty.Create(nameof(StudentName), typeof(string), typeof(GroupSubjectStudentGradeCardView), string.Empty);

    public static readonly BindableProperty SubjectNameProperty =
        BindableProperty.Create(nameof(SubjectName), typeof(string), typeof(GroupSubjectStudentGradeCardView), string.Empty);

    public static readonly BindableProperty AttendanceProperty =
        BindableProperty.Create(nameof(Attendance), typeof(double), typeof(GroupSubjectStudentGradeCardView), 0.0, propertyChanged: OnGradeChanged);

    public static readonly BindableProperty AssignmentsProperty =
        BindableProperty.Create(nameof(Assignments), typeof(double), typeof(GroupSubjectStudentGradeCardView), 0.0, propertyChanged: OnGradeChanged);

    public static readonly BindableProperty MidtermProperty =
        BindableProperty.Create(nameof(Midterm), typeof(double), typeof(GroupSubjectStudentGradeCardView), 0.0, propertyChanged: OnGradeChanged);

    public static readonly BindableProperty FinalProperty =
        BindableProperty.Create(nameof(Final), typeof(double), typeof(GroupSubjectStudentGradeCardView), 0.0, propertyChanged: OnGradeChanged);

    public string StudentName
    {
        get => (string)GetValue(StudentNameProperty);
        set => SetValue(StudentNameProperty, value);
    }

    public string SubjectName
    {
        get => (string)GetValue(SubjectNameProperty);
        set => SetValue(SubjectNameProperty, value);
    }

    public double Attendance
    {
        get => (double)GetValue(AttendanceProperty);
        set => SetValue(AttendanceProperty, value);
    }

    public double Assignments
    {
        get => (double)GetValue(AssignmentsProperty);
        set => SetValue(AssignmentsProperty, value);
    }

    public double Midterm
    {
        get => (double)GetValue(MidtermProperty);
        set => SetValue(MidtermProperty, value);
    }

    public double Final
    {
        get => (double)GetValue(FinalProperty);
        set => SetValue(FinalProperty, value);
    }

    public double Total => Attendance + Assignments + Midterm + Final;

    public GroupSubjectStudentGradeCardView()
    {
        InitializeComponent();
    }

    private static void OnGradeChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is GroupSubjectStudentGradeCardView card)
        {
            card.OnPropertyChanged(nameof(Total));
        }
    }
}
