using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SupportRequests.Api.Domain;

namespace SupportRequests.Api.Data.Configurations;

public class SavedQueryConfiguration : IEntityTypeConfiguration<SavedQuery>
{
    // SQLite stores DateTime as TEXT without the kind; read it back as UTC so it serializes with 'Z'.
    private static readonly ValueConverter<DateTime, DateTime> UtcConverter = new(
        v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    public void Configure(EntityTypeBuilder<SavedQuery> builder)
    {
        builder.ToTable("SavedQueries");
        builder.HasKey(q => q.Id);

        builder.Property(q => q.Name).IsRequired().HasMaxLength(100);
        builder.Property(q => q.FreeText).HasMaxLength(500);

        builder.Property(q => q.ApplicantType).HasConversion<string>().HasMaxLength(32);
        builder.Property(q => q.Field).HasConversion<string>().HasMaxLength(32);
        builder.Property(q => q.Status).HasConversion<string>().HasMaxLength(32);

        builder.Property(q => q.CreatedAt).IsRequired().HasConversion(UtcConverter);

        builder.HasIndex(q => q.Name).IsUnique();
    }
}
