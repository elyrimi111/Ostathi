using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ostathi;

public class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> builder)
    {
        builder.ToTable("SystemSettings");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id)
               .ValueGeneratedOnAdd();

        builder.Property(s => s.Key)
               .IsRequired()
               .HasMaxLength(150);

        builder.HasIndex(s => s.Key)
               .IsUnique();

        builder.Property(s => s.Value)
               .IsRequired();
    }
}
