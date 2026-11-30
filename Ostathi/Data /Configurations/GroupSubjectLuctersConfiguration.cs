using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ostathi;

public class GroupSubjectLuctersConfiguration : IEntityTypeConfiguration<GroupSubjectLucters>
{
    public void Configure(EntityTypeBuilder<GroupSubjectLucters> builder)
    {
        // Configure table name.
        builder.ToTable("GroupSubjectLucters");

        // Configure primary key.
        builder.HasKey(x => x.Id);

        // Configure required columns and default values.
        builder.Property(x => x.GroupSubjectId)
               .IsRequired();

        builder.Property(x => x.LectureId)
               .IsRequired();

        builder.Property(x => x.LectureNumber)
               .IsRequired()
               .HasDefaultValue(1);

        builder.Property(x => x.IsTaken)
               .IsRequired()
               .HasDefaultValue(false);

        // Configure foreign key referencing GroupSubject navigation property.
        builder.HasOne(x => x.GroupSubject)
               .WithMany()
               .HasForeignKey(x => x.GroupSubjectId)
               .OnDelete(DeleteBehavior.Cascade);

        // Configure foreign key referencing Lecture navigation property.
        builder.HasOne(x => x.Lecture)
               .WithMany()
               .HasForeignKey(x => x.LectureId)
               .OnDelete(DeleteBehavior.Cascade);

        // Add indexes to speed up lookups and enforce uniqueness per group-subject and lecture.
        builder.HasIndex(x => x.GroupSubjectId);
        builder.HasIndex(x => new { x.GroupSubjectId, x.LectureId })
               .IsUnique();
    }
}
