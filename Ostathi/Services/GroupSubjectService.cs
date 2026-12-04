using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Ostathi.Services;

namespace Ostathi;

public class GroupSubjectService
{
    private const int DefaultLecturesCount = 12;
    private readonly AppDbContext _dbContext;

    public GroupSubjectService()
    {
        _dbContext = new AppDbContext();
    }

    public GroupSubjectService(AppDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    // Retrieve a single GroupSubject record including related Group and Subject.
    public async Task<GroupSubject?> GetByIdAsync(int groupSubjectId)
    {
        try
        {
            return await _dbContext.GroupSubjects
                .Include(gs => gs.Group)
                .Include(gs => gs.Subject)
                .FirstOrDefaultAsync(gs => gs.Id == groupSubjectId);
        }
        catch (Exception)
        {
            return null;
        }
    }

    // Get all subjects assigned to a specific group with related details.
    public async Task<List<GroupSubject>> GetSubjectsForGroupAsync(int groupId)
    {
        try
        {
            return await _dbContext.GroupSubjects
                .Include(gs => gs.Group)
                .Include(gs => gs.Subject)
                .Where(gs => gs.GroupId == groupId)
                .ToListAsync();
        }
        catch (Exception)
        {
            return new List<GroupSubject>();
        }
    }

    // Assign a subject to a group and automatically generate and save 12 lectures.
    public async Task<bool> AssignSubjectToGroupAsync(
        int groupId,
        int subjectId,
        string status = "Active",
        string? notes = null)
    {
        try
        {
            if (groupId <= 0 || subjectId <= 0)
                return false;

            var existing = await _dbContext.GroupSubjects
                .FirstOrDefaultAsync(gs => gs.GroupId == groupId && gs.SubjectId == subjectId);

            if (existing != null)
                return false;

            var groupSubject = new GroupSubject
            {
                GroupId = groupId,
                SubjectId = subjectId,
                Status = string.IsNullOrWhiteSpace(status) ? "Active" : status.Trim(),
                Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
            };

            await _dbContext.GroupSubjects.AddAsync(groupSubject);
            await _dbContext.SaveChangesAsync();

            await CreateDefaultLecturesAsync(groupSubject.Id, DefaultLecturesCount);

            MessengerService.NotifyLectureAdded();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    // Update an existing GroupSubject record including status and notes.
    public async Task<bool> UpdateGroupSubjectAsync(
        int groupSubjectId,
        int newGroupId,
        int newSubjectId,
        string? status = null,
        string? notes = null)
    {
        try
        {
            var existingRecord = await _dbContext.GroupSubjects
                .FirstOrDefaultAsync(gs => gs.Id == groupSubjectId);

            if (existingRecord == null)
                return false;

            var duplicate = await _dbContext.GroupSubjects
                .FirstOrDefaultAsync(gs => gs.Id != groupSubjectId &&
                                           gs.GroupId == newGroupId &&
                                           gs.SubjectId == newSubjectId);

            if (duplicate != null)
                return false;

            existingRecord.GroupId = newGroupId;
            existingRecord.SubjectId = newSubjectId;

            if (!string.IsNullOrWhiteSpace(status))
            {
                existingRecord.Status = status.Trim();
            }

            if (notes != null)
            {
                existingRecord.Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
            }

            await _dbContext.SaveChangesAsync();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    // Remove a subject from a group.
    public async Task<bool> RemoveSubjectFromGroupAsync(int groupSubjectId)
    {
        try
        {
            var item = await _dbContext.GroupSubjects.FindAsync(groupSubjectId);
            if (item != null)
            {
                _dbContext.GroupSubjects.Remove(item);
                await _dbContext.SaveChangesAsync();
                return true;
            }
            return false;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private async Task<int> ResolveTeacherIdAsync(int groupSubjectId)
    {
        var existingTeacherId = await _dbContext.GroupSubjectLucters
            .AsNoTracking()
            .Where(x => x.GroupSubjectId == groupSubjectId && x.TeacherId > 0)
            .Select(x => (int?)x.TeacherId)
            .FirstOrDefaultAsync();

        if (existingTeacherId.HasValue && existingTeacherId.Value > 0)
            return existingTeacherId.Value;

        return await _dbContext.Teachers
            .AsNoTracking()
            .OrderBy(t => t.Id)
            .Select(t => t.Id)
            .FirstOrDefaultAsync();
    }

    // Create default weekly lectures and link entries for a GroupSubject.
    private async Task CreateDefaultLecturesAsync(int groupSubjectId, int count)
    {
        if (groupSubjectId <= 0 || count <= 0)
            return;

        int teacherId = await ResolveTeacherIdAsync(groupSubjectId);
        if (teacherId <= 0)
            throw new InvalidOperationException("No valid Teacher exists in the database to link lectures.");

        var existingCount = await _dbContext.Lectures
            .CountAsync(l => l.GroupSubjectId == groupSubjectId);

        if (existingCount >= count)
            return;

        int startNumber = existingCount + 1;
        var createdLectures = new List<Lecture>();

        for (int i = startNumber; i <= count; i++)
        {
            DateTime lectureDate = DateTime.Today.AddDays((i - 1) * 7);

            var lecture = new Lecture
            {
                LectureNumber = i,
                GroupSubjectId = groupSubjectId,
                HallName = "قاعة 1",
                DayOfWeek = ScheduleService.ToOstathiWeekDay(lectureDate.DayOfWeek),
                LectureDate = lectureDate,
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(9, 30),
                IsCancelled = false
            };

            createdLectures.Add(lecture);
            await _dbContext.Lectures.AddAsync(lecture);
        }

        await _dbContext.SaveChangesAsync();

        foreach (var lecture in createdLectures)
        {
            bool linkExists = await _dbContext.GroupSubjectLucters
                .AnyAsync(x => x.GroupSubjectId == groupSubjectId && x.LectureId == lecture.Id);

            if (!linkExists)
            {
                await _dbContext.GroupSubjectLucters.AddAsync(new GroupSubjectLucters
                {
                    GroupSubjectId = groupSubjectId,
                    LectureId = lecture.Id,
                    TeacherId = teacherId,
                    LectureNumber = lecture.LectureNumber,
                    IsTaken = false
                });
            }
        }

        await _dbContext.SaveChangesAsync();
    }
}
