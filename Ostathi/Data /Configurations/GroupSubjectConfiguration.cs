using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ostathi;

public class GroupSubjectConfiguration : IEntityTypeConfiguration<GroupSubject>
{
    public void Configure(EntityTypeBuilder<GroupSubject> builder)
    {
        // Map entity to the GroupSubjects table in SQLite.
        builder.ToTable("GroupSubjects");

        // Configure primary key with auto-increment generation.
        builder.HasKey(gs => gs.Id);

        builder.Property(gs => gs.Id)
               .ValueGeneratedOnAdd();

        // Configure required Group foreign key.
        builder.Property(gs => gs.GroupId)
               .IsRequired();

        // Configure required Subject foreign key.
        builder.Property(gs => gs.SubjectId)
               .IsRequired();

        // Configure optional Teacher foreign key.
        builder.Property(gs => gs.TeacherId)
               .IsRequired(false);

        // Configure weekly day and time schedule for the group-subject assignment.
        builder.Property(gs => gs.DayOfWeek)
               .IsRequired()
               .HasDefaultValue(WeekDay.Saturday);

        builder.Property(gs => gs.StartTime)
               .IsRequired();

        builder.Property(gs => gs.EndTime)
               .IsRequired();

        // Configure total number of taken lectures with a default value of zero.
        builder.Property(gs => gs.TakenLecturesCount)
               .IsRequired()
               .HasDefaultValue(0);

        // Configure status and optional notes.
        builder.Property(gs => gs.Status)
               .IsRequired()
               .HasMaxLength(50)
               .HasDefaultValue("Active");

        builder.Property(gs => gs.Notes)
               .HasMaxLength(500);

        // Configure the relationship between GroupSubject and Group.
        builder.HasOne(gs => gs.Group)
               .WithMany()
               .HasForeignKey(gs => gs.GroupId)
               .OnDelete(DeleteBehavior.Cascade);

        // Configure the relationship between GroupSubject and Subject.
        builder.HasOne(gs => gs.Subject)
               .WithMany()
               .HasForeignKey(gs => gs.SubjectId)
               .OnDelete(DeleteBehavior.Restrict);

        // Configure the relationship between GroupSubject and Teacher.
        builder.HasOne(gs => gs.Teacher)
               .WithMany()
               .HasForeignKey(gs => gs.TeacherId)
               .OnDelete(DeleteBehavior.SetNull);

        // Create indexes for faster lookups and prevent duplicate assignments.
        builder.HasIndex(gs => gs.GroupId)
               .HasDatabaseName("IX_GroupSubjects_GroupId");

        builder.HasIndex(gs => gs.SubjectId)
               .HasDatabaseName("IX_GroupSubjects_SubjectId");

        builder.HasIndex(gs => gs.TeacherId)
               .HasDatabaseName("IX_GroupSubjects_TeacherId");

        builder.HasIndex(gs => gs.DayOfWeek)
               .HasDatabaseName("IX_GroupSubjects_DayOfWeek");

        builder.HasIndex(gs => new { gs.GroupId, gs.SubjectId })
               .IsUnique()
               .HasDatabaseName("IX_GroupSubjects_GroupId_SubjectId");
    }
}
