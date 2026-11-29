using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Ostathi;

public class TeacherStudentNoteService
{
    private readonly AppDbContext _dbContext;

    // Initialize the service with an optional AppDbContext instance.
    public TeacherStudentNoteService(AppDbContext? dbContext = null)
    {
        _dbContext = dbContext ?? new AppDbContext();
    }

    // Retrieve all notes recorded for a specific student ordered by newest first.
    public async Task<List<TeacherStudentNote>> GetByStudentIdAsync(int studentId)
    {
        if (studentId <= 0)
            return new List<TeacherStudentNote>();

        return await _dbContext.TeacherStudentNotes
            .AsNoTracking()
            .Include(n => n.Teacher)
            .Where(n => n.StudentId == studentId)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync();
    }

    // Retrieve all notes written by a specific teacher ordered by newest first.
    public async Task<List<TeacherStudentNote>> GetByTeacherIdAsync(int teacherId)
    {
        if (teacherId <= 0)
            return new List<TeacherStudentNote>();

        return await _dbContext.TeacherStudentNotes
            .AsNoTracking()
            .Include(n => n.Student)
            .Where(n => n.TeacherId == teacherId)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync();
    }

    // Retrieve notes for a specific student written by a specific teacher.
    public async Task<List<TeacherStudentNote>> GetByStudentAndTeacherAsync(int studentId, int teacherId)
    {
        if (studentId <= 0 || teacherId <= 0)
            return new List<TeacherStudentNote>();

        return await _dbContext.TeacherStudentNotes
            .AsNoTracking()
            .Include(n => n.Teacher)
            .Include(n => n.Student)
            .Where(n => n.StudentId == studentId && n.TeacherId == teacherId)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync();
    }

    // Create and persist a new note for a student.
    public async Task<TeacherStudentNote> AddAsync(int teacherId, int studentId, string content, string category = "General")
    {
        if (teacherId <= 0)
            throw new ArgumentException("Invalid teacher ID.", nameof(teacherId));

        if (studentId <= 0)
            throw new ArgumentException("Invalid student ID.", nameof(studentId));

        if (string.IsNullOrWhiteSpace(content))
            throw new ArgumentException("Note content cannot be empty.", nameof(content));

        var note = new TeacherStudentNote
        {
            TeacherId = teacherId,
            StudentId = studentId,
            Content = content.Trim(),
            Category = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim(),
            CreatedAt = DateTime.Now
        };

        await _dbContext.TeacherStudentNotes.AddAsync(note);
        await _dbContext.SaveChangesAsync();

        return note;
    }

    // Update an existing note's content and category.
    public async Task<bool> UpdateAsync(int noteId, string content, string? category = null)
    {
        if (noteId <= 0 || string.IsNullOrWhiteSpace(content))
            return false;

        var existingNote = await _dbContext.TeacherStudentNotes
            .FirstOrDefaultAsync(n => n.Id == noteId);

        if (existingNote == null)
            return false;

        existingNote.Content = content.Trim();

        if (!string.IsNullOrWhiteSpace(category))
            existingNote.Category = category.Trim();

        await _dbContext.SaveChangesAsync();
        return true;
    }

    // Delete a note by its ID.
    public async Task<bool> DeleteAsync(int noteId)
    {
        if (noteId <= 0)
            return false;

        var existingNote = await _dbContext.TeacherStudentNotes
            .FirstOrDefaultAsync(n => n.Id == noteId);

        if (existingNote == null)
            return false;

        _dbContext.TeacherStudentNotes.Remove(existingNote);
        await _dbContext.SaveChangesAsync();
        return true;
    }
}
