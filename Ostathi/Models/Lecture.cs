using System;

namespace Ostathi;

public class Lecture
{
    // Primary key.
    public int Id { get; set; }

    // Sequential number of the lecture.
    public int LectureNumber { get; set; }

    // Required foreign key referencing the GroupSubject link.
    public int GroupSubjectId { get; set; }

    // Navigation property for the related GroupSubject.
    public GroupSubject? GroupSubject { get; set; }

    // Day of the week on which the lecture is scheduled.
    public WeekDay DayOfWeek { get; set; }

    // Hall or classroom name where the lecture takes place.
    public string HallName { get; set; } = string.Empty;

    // Scheduled date of the lecture.
    public DateTime LectureDate { get; set; } = DateTime.Today;

    // Start time of the lecture.
    public TimeOnly StartTime { get; set; }

    // End time of the lecture.
    public TimeOnly EndTime { get; set; }

    // Indicates whether the lecture was cancelled.
    public bool IsCancelled { get; set; }

    // Additional notes about the lecture.
    public string Notes { get; set; } = string.Empty;

    // Combined start date and time.
    public DateTime StartDateTime => LectureDate.Date.Add(StartTime.ToTimeSpan());

    // Combined end date and time.
    public DateTime EndDateTime => LectureDate.Date.Add(EndTime.ToTimeSpan());
}
