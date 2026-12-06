using System;

namespace Ostathi;

public class GroupSubjectAssignment
{
    public int Id { get; set; }

    public int GroupSubjectId { get; set; }
    public GroupSubject? GroupSubject { get; set; }

    public int? TeacherId { get; set; }
    public Teacher? Teacher { get; set; }

    public DateTime AssignedDate { get; set; } = DateTime.Today;

    public DateTime DueDate { get; set; } = DateTime.Today.AddDays(7);

    public string Status { get; set; } = "Active";

    public string? Notes { get; set; }
}
