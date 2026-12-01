using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Ostathi;

public class SubjectGroupStudentGradeService
{
    private readonly AppDbContext _context;

    public SubjectGroupStudentGradeService(AppDbContext context)
    {
        _context = context;
    }

    // Get all student grades
    public async Task<List<SubjectGroupStudentGrade>> GetAllAsync()
    {
        return await _context.SubjectGroupStudentGrades
            .AsNoTracking()
            .ToListAsync();
    }

    // Get a specific student grade by its ID
    public async Task<SubjectGroupStudentGrade?> GetByIdAsync(int id)
    {
        return await _context.SubjectGroupStudentGrades
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == id);
    }

    // Get grades for a specific student
    public async Task<List<SubjectGroupStudentGrade>> GetByStudentIdAsync(int studentId)
    {
        return await _context.SubjectGroupStudentGrades
            .AsNoTracking()
            .Where(g => g.StudentId == studentId)
            .ToListAsync();
    }

    // Get grades for a specific group subject
    public async Task<List<SubjectGroupStudentGrade>> GetByGroupSubjectIdAsync(int groupSubjectId)
    {
        return await _context.SubjectGroupStudentGrades
            .AsNoTracking()
            .Where(g => g.GroupSubjectId == groupSubjectId)
            .ToListAsync();
    }

    // Add or update a student grade safely without tracking conflicts
    public async Task<bool> SaveAsync(SubjectGroupStudentGrade grade)
    {
        if (grade == null)
            return false;

        if (grade.Id == 0)
        {
            // Check if a record already exists for the same StudentId and GroupSubjectId
            var existing = await _context.SubjectGroupStudentGrades
                .FirstOrDefaultAsync(g => g.StudentId == grade.StudentId && g.GroupSubjectId == grade.GroupSubjectId);

            if (existing != null)
            {
                existing.Attendance = grade.Attendance;
                existing.Assignments = grade.Assignments;
                existing.Midterm = grade.Midterm;
                existing.Final = grade.Final;
                grade.Id = existing.Id;
            }
            else
            {
                await _context.SubjectGroupStudentGrades.AddAsync(grade);
            }
        }
        else
        {
            var existing = await _context.SubjectGroupStudentGrades
                .FirstOrDefaultAsync(g => g.Id == grade.Id);

            if (existing == null)
                return false;

            existing.StudentId = grade.StudentId;
            existing.GroupSubjectId = grade.GroupSubjectId;
            existing.Attendance = grade.Attendance;
            existing.Assignments = grade.Assignments;
            existing.Midterm = grade.Midterm;
            existing.Final = grade.Final;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    // Delete a student grade by ID
    public async Task<bool> DeleteAsync(int id)
    {
        var grade = await _context.SubjectGroupStudentGrades
            .FirstOrDefaultAsync(g => g.Id == id);

        if (grade == null)
            return false;

        _context.SubjectGroupStudentGrades.Remove(grade);
        await _context.SaveChangesAsync();
        return true;
    }
}
