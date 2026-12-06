using System;
using Microsoft.EntityFrameworkCore;

namespace Ostathi;

/// <summary>
/// Application database context for Entity Framework Core.
/// </summary>
public class AppDbContext : DbContext
{
    // Parameterless constructor for design-time and tooling support
    public AppDbContext()
    {
    }

    // Constructor accepting strongly typed DbContext options
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // Core academic entities
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<Major> Majors => Set<Major>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<Subject> Subjects => Set<Subject>();

    // Group and subject relationships
    public DbSet<GroupSubject> GroupSubjects => Set<GroupSubject>();
    public DbSet<GroupSubjectAssignment> GroupSubjectAssignments => Set<GroupSubjectAssignment>();
    public DbSet<MajorSubject> MajorSubjects => Set<MajorSubject>();
    public DbSet<GroupSubjectLucters> GroupSubjectLucters => Set<GroupSubjectLucters>();

    // Lectures, attendance, assignments, and grades
    public DbSet<Lecture> Lectures => Set<Lecture>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<SubjectGroupStudentGrade> SubjectGroupStudentGrades => Set<SubjectGroupStudentGrade>();
    public DbSet<StudentsGroupAssignment> StudentsGroupAssignments => Set<StudentsGroupAssignment>();

    // System settings and teacher notes
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<TeacherStudentNote> TeacherStudentNotes => Set<TeacherStudentNote>();

    // Configures the SQLite database provider if not already configured
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite(DatabaseConfig.ConnectionString);
        }
    }

    // Applies all entity type configurations from the current assembly
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
