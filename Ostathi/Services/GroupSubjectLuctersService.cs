using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Ostathi.Services;

namespace Ostathi;

public class GroupSubjectLuctersService
{
    private readonly AppDbContext _context;

    // Initialize the service with a new AppDbContext instance.
    public GroupSubjectLuctersService()
    {
        _context = new AppDbContext();
    }

    // Initialize the service with an injected or shared AppDbContext instance.
    public GroupSubjectLuctersService(AppDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    // Retrieve all group-subject lecture links ordered by group-subject, lecture number, and ID.
    public async Task<List<GroupSubjectLucters>> GetAllAsync()
    {
        return await _context.GroupSubjectLucters
            .AsNoTracking()
            .OrderBy(x => x.GroupSubjectId)
            .ThenBy(x => x.LectureNumber)
            .ThenBy(x => x.Id)
            .ToListAsync();
    }

    // Retrieve all lecture links for a specific TeacherId.
    public async Task<List<GroupSubjectLucters>> GetByTeacherIdAsync(int teacherId)
    {
        if (teacherId <= 0)
            return new List<GroupSubjectLucters>();

        return await _context.GroupSubjectLucters
            .AsNoTracking()
            .Where(x => x.TeacherId == teacherId)
            .OrderBy(x => x.GroupSubjectId)
            .ThenBy(x => x.LectureNumber)
            .ThenBy(x => x.Id)
            .ToListAsync();
    }

    // Retrieve a link record by its primary key.
    public async Task<GroupSubjectLucters?> GetByIdAsync(int id)
    {
        if (id <= 0)
            return null;

        return await _context.GroupSubjectLucters.FindAsync(id);
    }

    // Retrieve a link record by its associated LectureId.
    public async Task<GroupSubjectLucters?> GetByLectureIdAsync(int lectureId)
    {
        if (lectureId <= 0)
            return null;

        return await _context.GroupSubjectLucters
            .FirstOrDefaultAsync(x => x.LectureId == lectureId);
    }

    // Retrieve all lecture links for a specific GroupSubjectId.
    public async Task<List<GroupSubjectLucters>> GetByGroupSubjectIdAsync(int groupSubjectId)
    {
        if (groupSubjectId <= 0)
            return new List<GroupSubjectLucters>();

        return await _context.GroupSubjectLucters
            .AsNoTracking()
            .Where(x => x.GroupSubjectId == groupSubjectId)
            .OrderBy(x => x.LectureNumber)
            .ThenBy(x => x.Id)
            .ToListAsync();
    }

    // Retrieve all untaken lecture links for a specific GroupSubjectId.
    public async Task<List<GroupSubjectLucters>> GetUntakenByGroupSubjectIdAsync(int groupSubjectId)
    {
        if (groupSubjectId <= 0)
            return new List<GroupSubjectLucters>();

        return await _context.GroupSubjectLucters
            .AsNoTracking()
            .Where(x => x.GroupSubjectId == groupSubjectId && !x.IsTaken)
            .OrderBy(x => x.LectureNumber)
            .ThenBy(x => x.Id)
            .ToListAsync();
    }

    // Retrieve the next untaken lecture link for a GroupSubjectId, optionally excluding a specific record ID.
    public async Task<GroupSubjectLucters?> GetNextUntakenAsync(int groupSubjectId, int? excludeId = null)
    {
        if (groupSubjectId <= 0)
            return null;

        var query = _context.GroupSubjectLucters
            .AsNoTracking()
            .Where(x => x.GroupSubjectId == groupSubjectId && !x.IsTaken);

        if (excludeId.HasValue && excludeId.Value > 0)
        {
            query = query.Where(x => x.Id != excludeId.Value);
        }

        return await query
            .OrderBy(x => x.LectureNumber)
            .ThenBy(x => x.Id)
            .FirstOrDefaultAsync();
    }

    // Calculate the next sequential lecture number for a GroupSubjectId.
    public async Task<int> GetNextLectureNumberAsync(int groupSubjectId)
    {
        if (groupSubjectId <= 0)
            return 1;

        int maxNumber = await _context.GroupSubjectLucters
            .Where(x => x.GroupSubjectId == groupSubjectId)
            .Select(x => (int?)x.LectureNumber)
            .MaxAsync() ?? 0;

        return maxNumber + 1;
    }

    // Add a new GroupSubjectLucters record or return the existing duplicate link.
    public async Task<GroupSubjectLucters> AddAsync(GroupSubjectLucters item)
    {
        if (item == null)
            throw new ArgumentNullException(nameof(item));

        if (item.GroupSubjectId <= 0)
            throw new ArgumentException("GroupSubjectId must be greater than zero.", nameof(item));

        if (item.LectureId <= 0)
            throw new ArgumentException("LectureId must be greater than zero.", nameof(item));

        if (item.TeacherId <= 0)
            throw new ArgumentException("TeacherId must be greater than zero.", nameof(item));

        var existingLink = await _context.GroupSubjectLucters
            .FirstOrDefaultAsync(x => x.GroupSubjectId == item.GroupSubjectId && x.LectureId == item.LectureId);

        if (existingLink != null)
            return existingLink;

        if (item.LectureNumber <= 0)
        {
            item.LectureNumber = await GetNextLectureNumberAsync(item.GroupSubjectId);
        }

        await _context.GroupSubjectLucters.AddAsync(item);
        await _context.SaveChangesAsync();
        MessengerService.NotifyLectureAdded();

        return item;
    }

    // Create and persist a new link between a GroupSubject, a Lecture, and a required Teacher.
    public async Task<GroupSubjectLucters> CreateLinkAsync(
        int groupSubjectId,
        int lectureId,
        int teacherId,
        bool isTaken = false,
        int? lectureNumber = null)
    {
        if (teacherId <= 0)
            throw new ArgumentException("TeacherId must be greater than zero.", nameof(teacherId));

        var item = new GroupSubjectLucters
        {
            GroupSubjectId = groupSubjectId,
            LectureId = lectureId,
            TeacherId = teacherId,
            LectureNumber = lectureNumber.HasValue && lectureNumber.Value > 0
                ? lectureNumber.Value
                : await GetNextLectureNumberAsync(groupSubjectId),
            IsTaken = isTaken
        };

        return await AddAsync(item);
    }

    // Update an existing GroupSubjectLucters record or insert it if not found.
    public async Task<int> UpdateAsync(GroupSubjectLucters item)
    {
        if (item == null)
            throw new ArgumentNullException(nameof(item));

        if (item.GroupSubjectId <= 0)
            throw new ArgumentException("GroupSubjectId must be greater than zero.", nameof(item));

        if (item.LectureId <= 0)
            throw new ArgumentException("LectureId must be greater than zero.", nameof(item));

        if (item.TeacherId <= 0)
            throw new ArgumentException("TeacherId must be greater than zero.", nameof(item));

        var existing = await GetByIdAsync(item.Id)
            ?? await _context.GroupSubjectLucters
                .FirstOrDefaultAsync(x => x.GroupSubjectId == item.GroupSubjectId && x.LectureId == item.LectureId);

        if (existing != null)
        {
            existing.GroupSubjectId = item.GroupSubjectId;
            existing.LectureId = item.LectureId;
            existing.TeacherId = item.TeacherId;
            existing.LectureNumber = item.LectureNumber > 0
                ? item.LectureNumber
                : existing.LectureNumber;
            existing.IsTaken = item.IsTaken;
        }
        else
        {
            if (item.LectureNumber <= 0)
            {
                item.LectureNumber = await GetNextLectureNumberAsync(item.GroupSubjectId);
            }

            await _context.GroupSubjectLucters.AddAsync(item);
        }

        int result = await _context.SaveChangesAsync();
        MessengerService.NotifyLectureAdded();
        return result;
    }

    // Update the IsTaken flag of a specific link record.
    public async Task<bool> MarkAsTakenAsync(int id, bool isTaken = true)
    {
        var existing = await GetByIdAsync(id);
        if (existing == null)
            return false;

        existing.IsTaken = isTaken;
        await _context.SaveChangesAsync();
        MessengerService.NotifyLectureAdded();
        return true;
    }

    // Delete a link record by its primary key.
    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await GetByIdAsync(id);
        if (existing == null)
            return false;

        _context.GroupSubjectLucters.Remove(existing);
        await _context.SaveChangesAsync();
        MessengerService.NotifyLectureAdded();
        return true;
    }

    // Delete a link record by its associated LectureId.
    public async Task<bool> DeleteByLectureIdAsync(int lectureId)
    {
        var existing = await GetByLectureIdAsync(lectureId);
        if (existing == null)
            return false;

        _context.GroupSubjectLucters.Remove(existing);
        await _context.SaveChangesAsync();
        MessengerService.NotifyLectureAdded();
        return true;
    }
}
