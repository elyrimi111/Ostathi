using System;

namespace Ostathi;

public class GroupSubject
{
    public int Id { get; set; }

    // Foreign key referencing the Group entity
    public int GroupId { get; set; }

    // Navigation property for the related Group
    public Group? Group { get; set; }

    // Foreign key referencing the Subject entity
    public int SubjectId { get; set; }

    // Navigation property for the related Subject
    public Subject? Subject { get; set; }

    // Foreign key referencing the Teacher entity
    public int? TeacherId { get; set; }

    // Navigation property for the related Teacher
    public Teacher? Teacher { get; set; }

    // Scheduled day of the week for this subject
    public WeekDay DayOfWeek { get; set; } = WeekDay.Saturday;

    // Start and end time for this subject on the scheduled day
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }

    // Total number of lectures already taken for this group-subject
    public int TakenLecturesCount { get; set; }

    // Current status of the subject assignment within the group (e.g., Active, Completed, Archived)
    public string Status { get; set; } = "Active";

    // Optional notes or remarks for this group-subject link
    public string? Notes { get; set; }
}
