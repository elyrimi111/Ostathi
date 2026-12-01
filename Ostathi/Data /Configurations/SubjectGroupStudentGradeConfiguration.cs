using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ostathi;

public class SubjectGroupStudentGradeConfiguration : IEntityTypeConfiguration<SubjectGroupStudentGrade>
{
    public void Configure(EntityTypeBuilder<SubjectGroupStudentGrade> builder)
    {
        builder.ToTable("SubjectGroupStudentGrades");

        builder.HasKey(g => g.Id);

        // Ignore computed property so it is not mapped as a database column
        builder.Ignore(g => g.Total);

        // Configure grade columns and default values
        builder.Property(g => g.Attendance)
            .HasDefaultValue(0.0);

        builder.Property(g => g.Assignments)
            .HasDefaultValue(0.0);

        builder.Property(g => g.Midterm)
            .HasDefaultValue(0.0);

        builder.Property(g => g.Final)
            .HasDefaultValue(0.0);

        // Many-to-one relationship with Student
        builder.HasOne(g => g.Student)
            .WithMany()
            .HasForeignKey(g => g.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Many-to-one relationship with GroupSubject
        builder.HasOne(g => g.GroupSubject)
            .WithMany()
            .HasForeignKey(g => g.GroupSubjectId)
            .OnDelete(DeleteBehavior.Cascade);

        // Unique index to prevent duplicate grade records for the same student and group subject
        builder.HasIndex(g => new { g.StudentId, g.GroupSubjectId })
            .IsUnique();
    }
}
