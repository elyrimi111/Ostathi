using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Ostathi;

/// <summary>
/// Provides data operations for managing subject group assignments.
/// </summary>
public class StudentsGroupAssignmentService
{
    private readonly AppDbContext _context;

    // Initializes the service with the application database context
    public StudentsGroupAssignmentService(AppDbContext context)
    {
        _context = context;
    }

    // Retrieves all assignments belonging to a specific subject group
    public async Task<List<StudentsGroupAssignment>> GetByGroupSubjectIdAsync(int groupSubjectId)
    {
        return await _context.StudentsGroupAssignments
            .Where(a => a.GroupSubjectId == groupSubjectId)
            .OrderByDescending(a => a.AssignedDate)
            .ToListAsync();
    }

    // Retrieves a single assignment by its primary ID
    public async Task<StudentsGroupAssignment?> GetByIdAsync(int id)
    {
        return await _context.StudentsGroupAssignments
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    // Adds a new group assignment to the database
    public async Task<StudentsGroupAssignment> AddAsync(StudentsGroupAssignment assignment)
    {
        if (assignment.AssignedDate == default)
        {
            assignment.AssignedDate = DateTime.Now;
        }

        _context.StudentsGroupAssignments.Add(assignment);
        await _context.SaveChangesAsync();
        return assignment;
    }

    // Updates an existing group assignment
    public async Task<bool> UpdateAsync(StudentsGroupAssignment assignment)
    {
        var existing = await _context.StudentsGroupAssignments
            .FirstOrDefaultAsync(a => a.Id == assignment.Id);

        if (existing is null)
        {
            return false;
        }

        existing.GroupSubjectId = assignment.GroupSubjectId;
        existing.GroupSubject = assignment.GroupSubject;
        existing.Title = assignment.Title;
        existing.Description = assignment.Description;
        existing.AssignedDate = assignment.AssignedDate;
        existing.DueDate = assignment.DueDate;
        existing.SubmittedDate = assignment.SubmittedDate;
        existing.Status = assignment.Status;
        existing.Grade = assignment.Grade;
        existing.MaxGrade = assignment.MaxGrade;
        existing.Notes = assignment.Notes;

        await _context.SaveChangesAsync();
        return true;
    }

    // Updates assignment submission status and automatically sets SubmittedDate when submitted
    public async Task<bool> UpdateStatusAsync(int id, AssignmentStatus status, DateTime? submittedDate = null)
    {
        var assignment = await _context.StudentsGroupAssignments
            .FirstOrDefaultAsync(a => a.Id == id);

        if (assignment is null)
        {
            return false;
        }

        assignment.Status = status;

        if (status is AssignmentStatus.Submitted or AssignmentStatus.Late)
        {
            assignment.SubmittedDate = submittedDate ?? DateTime.Now;
        }
        else if (status == AssignmentStatus.Pending)
        {
            assignment.SubmittedDate = null;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    // Deletes an assignment by its primary ID
    public async Task<bool> DeleteAsync(int id)
    {
        var assignment = await _context.StudentsGroupAssignments
            .FirstOrDefaultAsync(a => a.Id == id);

        if (assignment is null)
        {
            return false;
        }

        _context.StudentsGroupAssignments.Remove(assignment);
        await _context.SaveChangesAsync();
        return true;
    }
}
