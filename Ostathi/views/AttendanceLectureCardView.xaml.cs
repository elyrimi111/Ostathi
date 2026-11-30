using System;
using System.Windows.Input;
using Microsoft.Maui.Controls;

namespace Ostathi;

public partial class AttendanceLectureCardView : ContentView
{
    public static readonly BindableProperty ItemProperty =
        BindableProperty.Create(nameof(Item), typeof(StudentLectureAttendanceItem), typeof(AttendanceLectureCardView), null);

    public static readonly BindableProperty CardTitleProperty =
        BindableProperty.Create(nameof(CardTitle), typeof(string), typeof(AttendanceLectureCardView), "محاضرة");

    public static readonly BindableProperty LectureDateProperty =
        BindableProperty.Create(nameof(LectureDate), typeof(DateTime), typeof(AttendanceLectureCardView), DateTime.Today);

    public static readonly BindableProperty HallNameProperty =
        BindableProperty.Create(nameof(HallName), typeof(string), typeof(AttendanceLectureCardView), string.Empty);

    public static readonly BindableProperty DayProperty =
        BindableProperty.Create(nameof(Day), typeof(string), typeof(AttendanceLectureCardView), string.Empty);

    public static readonly BindableProperty StatusProperty =
        BindableProperty.Create(nameof(Status), typeof(AttendanceStatus), typeof(AttendanceLectureCardView), AttendanceStatus.Unspecified);

    public static readonly BindableProperty PresentCommandProperty =
        BindableProperty.Create(nameof(PresentCommand), typeof(ICommand), typeof(AttendanceLectureCardView), null);

    public static readonly BindableProperty AbsentCommandProperty =
        BindableProperty.Create(nameof(AbsentCommand), typeof(ICommand), typeof(AttendanceLectureCardView), null);

    public static readonly BindableProperty ExcusedCommandProperty =
        BindableProperty.Create(nameof(ExcusedCommand), typeof(ICommand), typeof(AttendanceLectureCardView), null);

    public StudentLectureAttendanceItem? Item
    {
        get => (StudentLectureAttendanceItem?)GetValue(ItemProperty);
        set => SetValue(ItemProperty, value);
    }

    public string CardTitle
    {
        get => (string)GetValue(CardTitleProperty);
        set => SetValue(CardTitleProperty, value);
    }

    public DateTime LectureDate
    {
        get => (DateTime)GetValue(LectureDateProperty);
        set => SetValue(LectureDateProperty, value);
    }

    public string HallName
    {
        get => (string)GetValue(HallNameProperty);
        set => SetValue(HallNameProperty, value);
    }

    public string Day
    {
        get => (string)GetValue(DayProperty);
        set => SetValue(DayProperty, value);
    }

    public AttendanceStatus Status
    {
        get => (AttendanceStatus)GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    public ICommand? PresentCommand
    {
        get => (ICommand?)GetValue(PresentCommandProperty);
        set => SetValue(PresentCommandProperty, value);
    }

    public ICommand? AbsentCommand
    {
        get => (ICommand?)GetValue(AbsentCommandProperty);
        set => SetValue(AbsentCommandProperty, value);
    }

    public ICommand? ExcusedCommand
    {
        get => (ICommand?)GetValue(ExcusedCommandProperty);
        set => SetValue(ExcusedCommandProperty, value);
    }

    public AttendanceLectureCardView()
    {
        InitializeComponent();
    }
}
