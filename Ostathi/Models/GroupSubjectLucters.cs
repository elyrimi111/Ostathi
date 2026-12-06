using System;

namespace Ostathi;

public class GroupSubjectLucters
{
    public int Id { get; set; }

    public int GroupSubjectId { get; set; }
    public GroupSubject? GroupSubject { get; set; }

    public int LectureId { get; set; }
    public Lecture? Lecture { get; set; }

    public int TeacherId { get; set; }
    public Teacher? Teacher { get; set; }

    public int LectureNumber { get; set; }

    // Scheduled date for this group-subject lecture
    public DateTime LectureDate { get; set; }

    public bool IsTaken { get; set; }
}
