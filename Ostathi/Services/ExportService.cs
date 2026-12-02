using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace Ostathi;

public class ExportService
{
    private readonly AppDbContext _context;

    public ExportService(AppDbContext context)
    {
        _context = context;
    }

    // Build export DTO rows combining student data and subject-group grades.
    private async Task<List<StudentExportDto>> BuildStudentExportRowsAsync(int groupId, int subjectId)
    {
        var groupSubject = await _context.GroupSubjects
            .AsNoTracking()
            .FirstOrDefaultAsync(gs => gs.GroupId == groupId && gs.SubjectId == subjectId);

        var students = await _context.Students
            .AsNoTracking()
            .Where(s => s.GroupId == groupId)
            .OrderBy(s => s.LastName)
            .ThenBy(s => s.FirstName)
            .ToListAsync();

        var grades = groupSubject != null
            ? await _context.SubjectGroupStudentGrades
                .AsNoTracking()
                .Where(g => g.GroupSubjectId == groupSubject.Id)
                .ToListAsync()
            : new List<SubjectGroupStudentGrade>();

        var gradesByStudentId = grades
            .GroupBy(g => g.StudentId)
            .ToDictionary(grp => grp.Key, grp => grp.First());

        var rows = new List<StudentExportDto>(students.Count);

        foreach (var student in students)
        {
            gradesByStudentId.TryGetValue(student.Id, out var grade);

            var fullName = $"{student.FirstName} {student.SecondName} {student.ThirdName} {student.LastName}".Trim();

            double coursework = grade != null
                ? grade.Attendance + grade.Assignments + grade.Midterm
                : 0;

            double finalExam = grade != null
                ? grade.Final
                : 0;

            rows.Add(new StudentExportDto
            {
                StudentId = student.Id,
                StudentName = fullName,
                AcademicId = student.AcademicId ?? string.Empty,
                CourseworkScore = coursework,
                FinalExamScore = finalExam
            });
        }

        return rows;
    }

    // Export student grades report to CSV (compatible with Excel).
    public async Task ExportToExcelAsync(int groupId, int subjectId)
    {
        try
        {
            var group = await _context.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == groupId);
            var subject = await _context.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == subjectId);
            var rows = await BuildStudentExportRowsAsync(groupId, subjectId);

            var csvContent = new StringBuilder();
            csvContent.AppendLine("\uFEFFالرقم,اسم الطالب,الرقم الأكاديمي,أعمال السنة,الاختبار النهائي,المجموع");

            int index = 1;
            foreach (var row in rows)
            {
                csvContent.AppendLine(
                    $"{index}," +
                    $"\"{EscapeCsv(row.StudentName)}\"," +
                    $"\"{EscapeCsv(row.AcademicId)}\"," +
                    $"{row.CourseworkScore}," +
                    $"{row.FinalExamScore}," +
                    $"{row.TotalScore}");
                index++;
            }

            var safeGroup = SanitizeFileName(group?.Name ?? "Group");
            var safeSubject = SanitizeFileName(subject?.Name ?? "Subject");
            var fileName = $"{safeGroup}_{safeSubject}_Grades.csv";
            var filePath = Path.Combine(FileSystem.CacheDirectory, fileName);

            await File.WriteAllTextAsync(filePath, csvContent.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

            await ShareFileAsync(filePath, "تصدير تقرير Excel");
        }
        catch (Exception ex)
        {
            await ShowErrorAsync($"تعذر تصدير ملف الإكسل: {ex.Message}");
        }
    }

    // Export formatted HTML report containing student name, academic ID, coursework, final exam, and total.
    public async Task ExportToHtmlReportAsync(int groupId, int subjectId)
    {
        try
        {
            var group = await _context.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == groupId);
            var subject = await _context.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == subjectId);
            var rows = await BuildStudentExportRowsAsync(groupId, subjectId);

            var html = new StringBuilder();
            html.AppendLine("<!DOCTYPE html>");
            html.AppendLine("<html lang=\"ar\" dir=\"rtl\">");
            html.AppendLine("<head>");
            html.AppendLine("<meta charset=\"utf-8\" />");
            html.AppendLine("<title>تقرير درجات الطلاب</title>");
            html.AppendLine("<style>");
            html.AppendLine("body { font-family: Arial, sans-serif; margin: 24px; color: #111; }");
            html.AppendLine("h2 { margin-bottom: 8px; }");
            html.AppendLine(".meta { margin-bottom: 16px; color: #444; }");
            html.AppendLine("table { width: 100%; border-collapse: collapse; }");
            html.AppendLine("th, td { border: 1px solid #ccc; padding: 8px; text-align: right; }");
            html.AppendLine("th { background-color: #f3f4f6; }");
            html.AppendLine("</style>");
            html.AppendLine("</head>");
            html.AppendLine("<body>");
            html.AppendLine("<h2>تقرير كشف الطلاب والدرجات</h2>");
            html.AppendLine($"<div class=\"meta\">المجموعة: <strong>{EscapeHtml(group?.Name ?? "غير معروف")}</strong> | المادة: <strong>{EscapeHtml(subject?.Name ?? "غير معروف")}</strong> | التاريخ: <strong>{DateTime.Now:yyyy-MM-dd}</strong></div>");
            html.AppendLine("<table>");
            html.AppendLine("<thead><tr><th>#</th><th>اسم الطالب</th><th>الرقم الأكاديمي</th><th>أعمال السنة</th><th>الاختبار النهائي</th><th>المجموع</th></tr></thead>");
            html.AppendLine("<tbody>");

            int index = 1;
            foreach (var row in rows)
            {
                html.AppendLine(
                    $"<tr>" +
                    $"<td>{index}</td>" +
                    $"<td>{EscapeHtml(row.StudentName)}</td>" +
                    $"<td>{EscapeHtml(row.AcademicId)}</td>" +
                    $"<td>{row.CourseworkScore}</td>" +
                    $"<td>{row.FinalExamScore}</td>" +
                    $"<td><strong>{row.TotalScore}</strong></td>" +
                    $"</tr>");
                index++;
            }

            html.AppendLine("</tbody>");
            html.AppendLine("</table>");
            html.AppendLine("</body>");
            html.AppendLine("</html>");

            var safeGroup = SanitizeFileName(group?.Name ?? "Group");
            var safeSubject = SanitizeFileName(subject?.Name ?? "Subject");
            var fileName = $"{safeGroup}_{safeSubject}_Report.html";
            var filePath = Path.Combine(FileSystem.CacheDirectory, fileName);

            await File.WriteAllTextAsync(filePath, html.ToString(), Encoding.UTF8);

            await ShareFileAsync(filePath, "تصدير التقرير");
        }
        catch (Exception ex)
        {
            await ShowErrorAsync($"تعذر تصدير التقرير: {ex.Message}");
        }
    }

    private static async Task ShareFileAsync(string filePath, string title)
    {
        if (Share.Default != null)
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await Share.Default.RequestAsync(new ShareFileRequest
                {
                    Title = title,
                    File = new ShareFile(filePath)
                });
            });
        }
    }

    private static async Task ShowErrorAsync(string message)
    {
        if (Shell.Current != null)
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await Shell.Current.DisplayAlert("خطأ", message, "موافق");
            });
        }
    }

    private static string EscapeCsv(string? value) =>
        (value ?? string.Empty).Replace("\"", "\"\"");

    private static string EscapeHtml(string? value) =>
        System.Net.WebUtility.HtmlEncode(value ?? string.Empty);

    private static string SanitizeFileName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, '_');
        }
        return string.IsNullOrWhiteSpace(name) ? "Report" : name.Trim();
    }
}
