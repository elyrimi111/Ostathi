using System;

namespace Ostathi;

/// <summary>
/// Represents an assignment assigned to a specific subject group.
/// </summary>
public class StudentsGroupAssignment
{
    // Primary identifier for the assignment
    public int Id { get; set; }

    // Foreign key and name of the associated subject group
    public int GroupSubjectId { get; set; }
    public string GroupSubject { get; set; } = string.Empty;

    // Assignment title and instructions
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    // Key dates for tracking assignment timeline
    public DateTime AssignedDate { get; set; } = DateTime.Now;
    public DateTime DueDate { get; set; }
    public DateTime? SubmittedDate { get; set; }

    // Current submission status of the assignment
    public AssignmentStatus Status { get; set; } = AssignmentStatus.Pending;

    // Grading details
    public double? Grade { get; set; }
    public double MaxGrade { get; set; } = 100;

    // Additional remarks or feedback
    public string? Notes { get; set; }
}
