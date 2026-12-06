using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Ostathi.Services;

namespace Ostathi;

public class GroupSubjectAssignmentService
{
    private readonly CurrentSession _session = CurrentSession.Instance;
    private readonly AppDbContext _dbContext;

    public GroupSubjectAssignmentService()
    {
        _dbContext = _session.DbContext;
    }

    public GroupSubjectAssignmentService(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    // Retrieve all assignments including related GroupSubject, Group, Subject, and Teacher details.
    public async Task<List<GroupSubjectAssignment>> GetAllAsync()
    {
        try
        {
            return await _dbContext.GroupSubjectAssignments
                .AsNoTracking()
                .Include(a => a.GroupSubject)
                    .ThenInclude(gs => gs!.Group)
                .Include(a => a.GroupSubject)
                    .ThenInclude(gs => gs!.Subject)
                .Include(a => a.Teacher)
                .OrderBy(a => a.DueDate)
                .ThenByDescending(a => a.Id)
                .ToListAsync();
        }
        catch (Exception)
        {
            return new List<GroupSubjectAssignment>();
        }
    }

    // Retrieve a single assignment by Id.
    public async Task<GroupSubjectAssignment?> GetByIdAsync(int assignmentId)
    {
        if (assignmentId <= 0)
            return null;

        try
        {
            return await _dbContext.GroupSubjectAssignments
                .AsNoTracking()
                .Include(a => a.GroupSubject)
                    .ThenInclude(gs => gs!.Group)
                .Include(a => a.GroupSubject)
                    .ThenInclude(gs => gs!.Subject)
                .Include(a => a.Teacher)
                .FirstOrDefaultAsync(a => a.Id == assignmentId);
        }
        catch (Exception)
        {
            return null;
        }
    }

    // Retrieve all assignments for a specific GroupSubject.
    public async Task<List<GroupSubjectAssignment>> GetByGroupSubjectIdAsync(int groupSubjectId)
    {
        if (groupSubjectId <= 0)
            return new List<GroupSubjectAssignment>();

        try
        {
            return await _dbContext.GroupSubjectAssignments
                .AsNoTracking()
                .Include(a => a.GroupSubject)
                    .ThenInclude(gs => gs!.Group)
                .Include(a => a.GroupSubject)
                    .ThenInclude(gs => gs!.Subject)
                .Include(a => a.Teacher)
                .Where(a => a.GroupSubjectId == groupSubjectId)
                .OrderBy(a => a.DueDate)
                .ThenByDescending(a => a.Id)
                .ToListAsync();
        }
        catch (Exception)
        {
            return new List<GroupSubjectAssignment>();
        }
    }

    // Resolve TeacherId from explicit parameter, GroupSubject, CurrentSession, or default Teacher.
    private async Task<int?> ResolveTeacherIdAsync(int? explicitTeacherId, GroupSubject groupSubject)
    {
        if (explicitTeacherId.HasValue && explicitTeacherId.Value > 0)
        {
            bool exists = await _dbContext.Teachers.AnyAsync(t => t.Id == explicitTeacherId.Value);
            if (exists)
                return explicitTeacherId.Value;
        }

        if (groupSubject.TeacherId.HasValue && groupSubject.TeacherId.Value > 0)
        {
            bool exists = await _dbContext.Teachers.AnyAsync(t => t.Id == groupSubject.TeacherId.Value);
            if (exists)
                return groupSubject.TeacherId.Value;
        }

        if (_session.TeacherId > 0)
        {
            bool exists = await _dbContext.Teachers.AnyAsync(t => t.Id == _session.TeacherId);
            if (exists)
                return _session.TeacherId;
        }

        return await _dbContext.Teachers
            .AsNoTracking()
            .OrderBy(t => t.Id)
            .Select(t => (int?)t.Id)
            .FirstOrDefaultAsync();
    }

    // Create a new assignment for a GroupSubject.
    public async Task<bool> CreateAssignmentAsync(
        int groupSubjectId,
        DateTime? assignedDate = null,
        DateTime? dueDate = null,
        string status = "Active",
        string? notes = null,
        int? teacherId = null)
    {
        try
        {
            if (groupSubjectId <= 0)
                return false;

            var groupSubject = await _dbContext.GroupSubjects
                .AsNoTracking()
                .FirstOrDefaultAsync(gs => gs.Id == groupSubjectId);

            if (groupSubject == null)
                return false;

            int? resolvedTeacherId = await ResolveTeacherIdAsync(teacherId, groupSubject);

            DateTime effectiveAssignedDate = (assignedDate ?? DateTime.Today).Date;
            DateTime effectiveDueDate = (dueDate ?? effectiveAssignedDate.AddDays(1)).Date;
            if (effectiveDueDate <= effectiveAssignedDate)
            {
                effectiveDueDate = effectiveAssignedDate.AddDays(1);
            }

            var assignment = new GroupSubjectAssignment
            {
                GroupSubjectId = groupSubjectId,
                TeacherId = resolvedTeacherId,
                AssignedDate = effectiveAssignedDate,
                DueDate = effectiveDueDate,
                Status = string.IsNullOrWhiteSpace(status) ? "Active" : status.Trim(),
                Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
            };

            await _dbContext.GroupSubjectAssignments.AddAsync(assignment);
            await _dbContext.SaveChangesAsync();

            MessengerService.NotifyLectureAdded();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    // Update an existing assignment record while keeping its original AssignedDate immutable.
    public async Task<bool> UpdateAssignmentAsync(
        int assignmentId,
        int groupSubjectId,
        DateTime assignedDate,
        DateTime? dueDate = null,
        string? status = null,
        string? notes = null,
        int? teacherId = null)
    {
        try
        {
            if (assignmentId <= 0 || groupSubjectId <= 0)
                return false;

            var existing = await _dbContext.GroupSubjectAssignments
                .FirstOrDefaultAsync(a => a.Id == assignmentId);

            if (existing == null)
                return false;

            var groupSubject = await _dbContext.GroupSubjects
                .AsNoTracking()
                .FirstOrDefaultAsync(gs => gs.Id == groupSubjectId);

            if (groupSubject == null)
                return false;

            int? resolvedTeacherId = await ResolveTeacherIdAsync(
                teacherId ?? existing.TeacherId,
                groupSubject);

            DateTime fixedAssignedDate = existing.AssignedDate != default
                ? existing.AssignedDate.Date
                : assignedDate.Date;

            DateTime effectiveDueDate = (dueDate ?? existing.DueDate).Date;
            if (effectiveDueDate <= fixedAssignedDate)
            {
                effectiveDueDate = fixedAssignedDate.AddDays(1);
            }

            existing.GroupSubjectId = groupSubjectId;
            existing.TeacherId = resolvedTeacherId;
            existing.AssignedDate = fixedAssignedDate;
            existing.DueDate = effectiveDueDate;

            if (!string.IsNullOrWhiteSpace(status))
            {
                existing.Status = status.Trim();
            }

            if (notes != null)
            {
                existing.Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
            }

            await _dbContext.SaveChangesAsync();
            MessengerService.NotifyLectureAdded();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    // Update only the status of an assignment.
    public async Task<bool> UpdateStatusAsync(int assignmentId, string status)
    {
        try
        {
            if (assignmentId <= 0 || string.IsNullOrWhiteSpace(status))
                return false;

            var existing = await _dbContext.GroupSubjectAssignments
                .FirstOrDefaultAsync(a => a.Id == assignmentId);

            if (existing == null)
                return false;

            existing.Status = status.Trim();
            await _dbContext.SaveChangesAsync();
            MessengerService.NotifyLectureAdded();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    // Delete an assignment by Id.
    public async Task<bool> DeleteAssignmentAsync(int assignmentId)
    {
        try
        {
            if (assignmentId <= 0)
                return false;

            var existing = await _dbContext.GroupSubjectAssignments
                .FirstOrDefaultAsync(a => a.Id == assignmentId);

            if (existing == null)
                return false;

            _dbContext.GroupSubjectAssignments.Remove(existing);
            await _dbContext.SaveChangesAsync();
            MessengerService.NotifyLectureAdded();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
