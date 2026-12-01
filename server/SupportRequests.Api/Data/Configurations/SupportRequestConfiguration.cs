using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportRequests.Api.Domain;

namespace SupportRequests.Api.Data.Configurations;

public class SupportRequestConfiguration : IEntityTypeConfiguration<SupportRequest>
{
    public void Configure(EntityTypeBuilder<SupportRequest> builder)
    {
        builder.ToTable("SupportRequests");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.RequestNumber).IsRequired().HasMaxLength(20);
        builder.Property(r => r.OrganizationName).IsRequired().HasMaxLength(200);
        builder.Property(r => r.Description).HasMaxLength(500);

        // Enums stored as their English names so the DB file is human-readable.
        builder.Property(r => r.ApplicantType).HasConversion<string>().HasMaxLength(32);
        builder.Property(r => r.Field).HasConversion<string>().HasMaxLength(32);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(32);

        // SQLite has no decimal type; EF's default would store decimal as TEXT, which SQLite
        // cannot SUM/ORDER BY numerically. Amounts are whole shekels (<= 500,000), which a
        // REAL (double) represents exactly, so we store them as REAL.
        builder.Property(r => r.RequestedAmount).HasConversion<double>();
        builder.Property(r => r.ApprovedAmount).HasConversion<double?>();

        // DateOnly is stored by the SQLite provider as TEXT 'yyyy-MM-dd' (sorts correctly).
        builder.Property(r => r.SubmittedAt);

        builder.HasIndex(r => r.RequestNumber).IsUnique();
        builder.HasIndex(r => r.ApplicantType);
        builder.HasIndex(r => r.Field);
        builder.HasIndex(r => r.Status);
        builder.HasIndex(r => r.Year);
        builder.HasIndex(r => new { r.Year, r.Status });
    }
}
