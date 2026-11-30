using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Segma.Modules.Engagement.Domain;

namespace Segma.Modules.Engagement.Infrastructure;

internal sealed class EngagementDbContext(DbContextOptions<EngagementDbContext> options) : DbContext(options)
{
    public const string Schema = "engagement";

    public DbSet<WaitlistEntry> WaitlistEntries => Set<WaitlistEntry>();
    public DbSet<ConsentRecord> ConsentRecords => Set<ConsentRecord>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.HasDefaultSchema(Schema);

        b.Entity<WaitlistEntry>(e =>
        {
            e.ToTable("waitlist_entries");
            e.HasKey(x => x.Id);
            // PersonId references directory.people — a cross-module reference by id only (no navigation, no FK across modules).
            e.HasIndex(x => x.PersonId).IsUnique();
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.OrganizationName).HasMaxLength(200);
            e.Property(x => x.Specialization).HasMaxLength(200);
            e.Property(x => x.JobTitle).HasMaxLength(150);
            e.Property(x => x.StudyYear).HasMaxLength(10);
            // SQL Server has no array type: stored as a comma-separated list of enum names.
            e.Property(x => x.Interests)
                .HasConversion(
                    v => string.Join(',', v.Select(i => i.ToString())),
                    v => v.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(s => Enum.Parse<CompanyInterest>(s)).ToList(),
                    new ValueComparer<List<CompanyInterest>>(
                        (a, b) => a!.SequenceEqual(b!),
                        v => v.Aggregate(0, (h, i) => HashCode.Combine(h, i)),
                        v => v.ToList()))
                .HasMaxLength(400);
            e.Property(x => x.Locale).HasMaxLength(8);
            e.Property(x => x.Source).HasMaxLength(100);
            e.Property(x => x.ConfirmationTokenHash).HasMaxLength(32);
            e.HasIndex(x => x.ConfirmationTokenHash).IsUnique().HasFilter("confirmation_token_hash IS NOT NULL");
            e.HasIndex(x => new { x.Type, x.Status });
            e.HasIndex(x => x.CreatedAt);
            e.Property(x => x.CreatedBy).HasMaxLength(64);
            e.Property(x => x.UpdatedBy).HasMaxLength(64);
        });

        b.Entity<ConsentRecord>(e =>
        {
            e.ToTable("consent_records");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.PersonId, x.Purpose });
            e.Property(x => x.Purpose).HasMaxLength(50).IsRequired();
            e.Property(x => x.TextVersion).HasMaxLength(30).IsRequired();
            e.Property(x => x.Locale).HasMaxLength(8).IsRequired();
            e.Property(x => x.IpHash).HasMaxLength(64);
            e.Property(x => x.UserAgent).HasMaxLength(300);
        });

        b.Entity<OutboxMessage>(e =>
        {
            e.ToTable("outbox_messages");
            e.HasKey(x => x.Id);
            e.Property(x => x.Type).HasMaxLength(100).IsRequired();
            e.Property(x => x.Payload).IsRequired(); // JSON text, nvarchar(max)
            e.Property(x => x.LastError).HasMaxLength(1000);
            e.HasIndex(x => x.OccurredAt).HasFilter("processed_at IS NULL");
        });
    }
}
