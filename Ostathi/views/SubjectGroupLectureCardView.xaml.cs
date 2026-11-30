using System;
using System.Windows.Input;
using Microsoft.Maui.Controls;
using Ostathi.ViewModels;

namespace Ostathi;

public partial class SubjectGroupLectureCardView : ContentView
{
    public static readonly BindableProperty ItemProperty =
        BindableProperty.Create(
            nameof(Item),
            typeof(SubjectGroupLectureDisplayItem),
            typeof(SubjectGroupLectureCardView),
            null);

    public static readonly BindableProperty LectureNumberProperty =
        BindableProperty.Create(
            nameof(LectureNumber),
            typeof(int),
            typeof(SubjectGroupLectureCardView),
            1);

    public static readonly BindableProperty HallNameProperty =
        BindableProperty.Create(
            nameof(HallName),
            typeof(string),
            typeof(SubjectGroupLectureCardView),
            string.Empty);

    public static readonly BindableProperty ArabicDayNameProperty =
        BindableProperty.Create(
            nameof(ArabicDayName),
            typeof(string),
            typeof(SubjectGroupLectureCardView),
            string.Empty);

    public static readonly BindableProperty LectureDateProperty =
        BindableProperty.Create(
            nameof(LectureDate),
            typeof(DateTime),
            typeof(SubjectGroupLectureCardView),
            DateTime.Today);

    public static readonly BindableProperty StartTimeProperty =
        BindableProperty.Create(
            nameof(StartTime),
            typeof(TimeOnly),
            typeof(SubjectGroupLectureCardView),
            default(TimeOnly));

    public static readonly BindableProperty IsTakenProperty =
        BindableProperty.Create(
            nameof(IsTaken),
            typeof(bool),
            typeof(SubjectGroupLectureCardView),
            false);

    public static readonly BindableProperty IsLectureClickableProperty =
        BindableProperty.Create(
            nameof(IsLectureClickable),
            typeof(bool),
            typeof(SubjectGroupLectureCardView),
            false);

    public static readonly BindableProperty TakenStatusTextProperty =
        BindableProperty.Create(
            nameof(TakenStatusText),
            typeof(string),
            typeof(SubjectGroupLectureCardView),
            "لم تُؤخذ");

    public static readonly BindableProperty ToggleTakenCommandProperty =
        BindableProperty.Create(
            nameof(ToggleTakenCommand),
            typeof(ICommand),
            typeof(SubjectGroupLectureCardView),
            null);

    public SubjectGroupLectureDisplayItem? Item
    {
        get => (SubjectGroupLectureDisplayItem?)GetValue(ItemProperty);
        set => SetValue(ItemProperty, value);
    }

    public int LectureNumber
    {
        get => (int)GetValue(LectureNumberProperty);
        set => SetValue(LectureNumberProperty, value);
    }

    public string HallName
    {
        get => (string)GetValue(HallNameProperty);
        set => SetValue(HallNameProperty, value);
    }

    public string ArabicDayName
    {
        get => (string)GetValue(ArabicDayNameProperty);
        set => SetValue(ArabicDayNameProperty, value);
    }

    public DateTime LectureDate
    {
        get => (DateTime)GetValue(LectureDateProperty);
        set => SetValue(LectureDateProperty, value);
    }

    public TimeOnly StartTime
    {
        get => (TimeOnly)GetValue(StartTimeProperty);
        set => SetValue(StartTimeProperty, value);
    }

    public bool IsTaken
    {
        get => (bool)GetValue(IsTakenProperty);
        set => SetValue(IsTakenProperty, value);
    }

    public bool IsLectureClickable
    {
        get => (bool)GetValue(IsLectureClickableProperty);
        set => SetValue(IsLectureClickableProperty, value);
    }

    public string TakenStatusText
    {
        get => (string)GetValue(TakenStatusTextProperty);
        set => SetValue(TakenStatusTextProperty, value);
    }

    public ICommand? ToggleTakenCommand
    {
        get => (ICommand?)GetValue(ToggleTakenCommandProperty);
        set => SetValue(ToggleTakenCommandProperty, value);
    }

    public SubjectGroupLectureCardView()
    {
        InitializeComponent();
    }
}
