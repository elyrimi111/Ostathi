using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ostathi;

public class TeacherStudentNoteConfiguration : IEntityTypeConfiguration<TeacherStudentNote>
{
    public void Configure(EntityTypeBuilder<TeacherStudentNote> builder)
    {
        // Configure table name
        builder.ToTable("TeacherStudentNotes");

        // Configure primary key
        builder.HasKey(x => x.Id);

        // Configure note content and metadata properties
        builder.Property(x => x.Content)
               .IsRequired()
               .HasMaxLength(1000);

        builder.Property(x => x.Category)
               .IsRequired()
               .HasMaxLength(50)
               .HasDefaultValue("General");

        builder.Property(x => x.CreatedAt)
               .IsRequired();

        // Configure foreign key to Teacher without inverse collection on Teacher
        builder.HasOne(x => x.Teacher)
               .WithMany()
               .HasForeignKey(x => x.TeacherId)
               .OnDelete(DeleteBehavior.Restrict);

        // Configure foreign key to Student without inverse collection on Student
        builder.HasOne(x => x.Student)
               .WithMany()
               .HasForeignKey(x => x.StudentId)
               .OnDelete(DeleteBehavior.Cascade);

        // Add indexes to speed up queries filtering by teacher or student
        builder.HasIndex(x => x.TeacherId);
        builder.HasIndex(x => x.StudentId);
    }
}
