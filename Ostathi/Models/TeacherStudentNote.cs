using System;
using System.ComponentModel.DataAnnotations;

namespace Ostathi;

public class TeacherStudentNote
{
    // Primary key.
    [Key]
    public int Id { get; set; }

    // Foreign key referencing the Teacher entity.
    public int TeacherId { get; set; }

    // Navigation property for the related Teacher.
    public Teacher Teacher { get; set; } = null!;

    // Foreign key referencing the Student entity.
    public int StudentId { get; set; }

    // Navigation property for the related Student.
    public Student Student { get; set; } = null!;

    // Note body or text recorded by the teacher about the student.
    [Required]
    public string Content { get; set; } = string.Empty;

    // Optional category of the note (e.g., General, Positive, Warning).
    public string Category { get; set; } = "General";

    // Date and time when the note was created.
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
