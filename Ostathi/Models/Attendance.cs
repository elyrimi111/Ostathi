using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Ostathi;

public class Attendance
{
    [Key]
    public int Id { get; set; }

    [ForeignKey(nameof(Lecture))]
    public int LectureId { get; set; }
    public Lecture? Lecture { get; set; }

    [ForeignKey(nameof(Student))]
    public int StudentId { get; set; }
    public Student? Student { get; set; }

    public int GroupSubjectId { get; set; }
    public GroupSubject? GroupSubject { get; set; }

    public DateTime Date { get; set; } = DateTime.Today;

    public TimeSpan Time { get; set; }

    // Default to unspecified until an explicit attendance status is chosen
    public AttendanceStatus Status { get; set; } = AttendanceStatus.Unspecified;
}
