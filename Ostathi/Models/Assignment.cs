using System;

namespace Ostathi;

public class Assignment
{
    public int Id { get; set; }

    public int GroupSubjectId { get; set; }
    public GroupSubject? GroupSubject { get; set; }

    public int? GroupSubjectLuctersId { get; set; }
    public GroupSubjectLucters? GroupSubjectLucters { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime DueDate { get; set; } = DateTime.Today.AddDays(7);
    public bool IsCompleted { get; set; }
}
