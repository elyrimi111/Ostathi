using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ostathi;

public class LectureConfiguration : IEntityTypeConfiguration<Lecture>
{
    public void Configure(EntityTypeBuilder<Lecture> builder)
    {
        // Configure table name.
        builder.ToTable("Lectures");

        // Configure primary key.
        builder.HasKey(x => x.Id);

        // Configure required properties and defaults.
        builder.Property(x => x.LectureNumber)
               .IsRequired()
               .HasDefaultValue(1);

        builder.Property(x => x.GroupSubjectId)
               .IsRequired();

        builder.Property(x => x.DayOfWeek)
               .IsRequired();

        builder.Property(x => x.HallName)
               .IsRequired()
               .HasMaxLength(150);

        builder.Property(x => x.LectureDate)
               .IsRequired();

        builder.Property(x => x.StartTime)
               .IsRequired();

        builder.Property(x => x.EndTime)
               .IsRequired();

        builder.Property(x => x.IsCancelled)
               .IsRequired()
               .HasDefaultValue(false);

        builder.Property(x => x.Notes)
               .HasMaxLength(1000);

        // Configure required relationship with GroupSubject.
        builder.HasOne(x => x.GroupSubject)
               .WithMany()
               .HasForeignKey(x => x.GroupSubjectId)
               .OnDelete(DeleteBehavior.Cascade);

        // Add indexes to speed up schedule and group-subject lecture lookups.
        builder.HasIndex(x => x.GroupSubjectId);
        builder.HasIndex(x => x.LectureDate);
    }
}
