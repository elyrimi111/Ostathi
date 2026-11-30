using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ostathi;

public class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    public void Configure(EntityTypeBuilder<Assignment> builder)
    {
        builder.ToTable("Assignments");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(a => a.Description)
            .HasMaxLength(1000);

        builder.Property(a => a.DueDate)
            .IsRequired();

        builder.Property(a => a.IsCompleted)
            .HasDefaultValue(false);

        builder.HasOne(a => a.GroupSubject)
            .WithMany()
            .HasForeignKey(a => a.GroupSubjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.GroupSubjectLucters)
            .WithMany()
            .HasForeignKey(a => a.GroupSubjectLuctersId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
