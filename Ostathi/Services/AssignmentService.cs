using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Ostathi.Models;

namespace Ostathi;

public class AssignmentService
{
    private readonly AppDbContext _context;

    public AssignmentService(AppDbContext context)
    {
        _context = context;
    }

    // Retrieve all assignments for a specific group-subject link ordered by due date.
    public async Task<List<Assignment>> GetAssignmentsByGroupSubjectAsync(int groupSubjectId)
    {
        return await _context.Assignments
            .AsNoTracking()
            .Include(a => a.GroupSubject)
            .Include(a => a.GroupSubjectLucters)
            .Where(a => a.GroupSubjectId == groupSubjectId)
            .OrderBy(a => a.DueDate)
            .ThenBy(a => a.Id)
            .ToListAsync();
    }

    // Retrieve all assignments linked to a specific lecture record in GroupSubjectLucters.
    public async Task<List<Assignment>> GetAssignmentsByGroupSubjectLectureAsync(int groupSubjectLuctersId)
    {
        return await _context.Assignments
            .AsNoTracking()
            .Include(a => a.GroupSubject)
            .Include(a => a.GroupSubjectLucters)
            .Where(a => a.GroupSubjectLuctersId == groupSubjectLuctersId)
            .OrderBy(a => a.DueDate)
            .ThenBy(a => a.Id)
            .ToListAsync();
    }

    // Retrieve a single assignment by its ID including related navigation entities.
    public async Task<Assignment?> GetAssignmentAsync(int id)
    {
        return await _context.Assignments
            .Include(a => a.GroupSubject)
            .Include(a => a.GroupSubjectLucters)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    // Insert a new assignment or update an existing one in the database.
    public async Task<int> SaveAssignmentAsync(Assignment assignment)
    {
        if (assignment.GroupSubjectLuctersId is <= 0)
        {
            assignment.GroupSubjectLuctersId = null;
        }

        if (assignment.Id == 0)
        {
            _context.Assignments.Add(assignment);
        }
        else
        {
            _context.Assignments.Update(assignment);
        }

        return await _context.SaveChangesAsync();
    }

    // Delete an assignment from the database.
    public async Task<int> DeleteAssignmentAsync(Assignment assignment)
    {
        _context.Assignments.Remove(assignment);
        return await _context.SaveChangesAsync();
    }
}
