using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ostathi;

public class GroupSubjectAssignmentConfiguration : IEntityTypeConfiguration<GroupSubjectAssignment>
{
    public void Configure(EntityTypeBuilder<GroupSubjectAssignment> builder)
    {
        // Configure table name.
        builder.ToTable("GroupSubjectAssignments");

        // Configure primary key.
        builder.HasKey(x => x.Id);

        // Configure required columns and default values.
        builder.Property(x => x.GroupSubjectId)
               .IsRequired();

        builder.Property(x => x.TeacherId)
               .IsRequired(false);

        builder.Property(x => x.AssignedDate)
               .IsRequired();

        builder.Property(x => x.DueDate)
               .IsRequired();

        builder.Property(x => x.Status)
               .IsRequired()
               .HasMaxLength(32)
               .HasDefaultValue("Active");

        builder.Property(x => x.Notes)
               .HasMaxLength(500);

        // Configure foreign key referencing GroupSubject navigation property.
        builder.HasOne(x => x.GroupSubject)
               .WithMany()
               .HasForeignKey(x => x.GroupSubjectId)
               .OnDelete(DeleteBehavior.Cascade);

        // Configure foreign key referencing Teacher navigation property.
        builder.HasOne(x => x.Teacher)
               .WithMany()
               .HasForeignKey(x => x.TeacherId)
               .OnDelete(DeleteBehavior.SetNull);

        // Add indexes to speed up lookups.
        builder.HasIndex(x => x.GroupSubjectId);
        builder.HasIndex(x => x.TeacherId);
        builder.HasIndex(x => x.DueDate);
    }
}
