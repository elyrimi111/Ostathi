using System;

namespace Ostathi;

public class StudentExportDto
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string AcademicId { get; set; } = string.Empty;

    public double CourseworkScore { get; set; }
    public double FinalExamScore { get; set; }

    public double TotalScore => CourseworkScore + FinalExamScore;
}
