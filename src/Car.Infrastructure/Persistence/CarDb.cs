using Car.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Car.Api.Infrastructure.Persistence;

public sealed class CarDb(DbContextOptions<CarDb> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<CorrectiveAction> Cars => Set<CorrectiveAction>(); public DbSet<CarHistory> History => Set<CarHistory>();
    public DbSet<Attachment> Attachments => Set<Attachment>(); public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();
    public DbSet<IdempotencyRecord> Idempotency => Set<IdempotencyRecord>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<AppUser>().Property(u => u.IsActive).HasDefaultValue(true);
        b.HasSequence<long>("CarNumbers").StartsAt(21);
        var c = b.Entity<CorrectiveAction>();
        c.ToTable("Cars", table =>
        {
            table.HasCheckConstraint("CK_Cars_Status", "[Status] IN ('Draft','Open','Containment','RootCauseAnalysis','CorrectiveAction','Verification','Closed','Cancelled')");
            table.HasCheckConstraint("CK_Cars_Severity", "[Severity] IN ('Low','Medium','High','Critical')");
            table.HasCheckConstraint("CK_Cars_Source", "[Source] IN ('Internal Audit','Customer Complaint','Production Nonconformance','Supplier')");
        });
        c.Property(x => x.ContainmentAction).HasMaxLength(4000);
        c.Property(x => x.RootCause).HasMaxLength(4000);
        c.Property(x => x.CorrectiveActionPlan).HasMaxLength(4000);
        c.Property(x => x.VerificationNotes).HasMaxLength(4000);
        c.Property(x => x.CancellationComment).HasMaxLength(4000);
        c.Ignore(x => x.Final);
        c.Property(x => x.Number).HasMaxLength(30);
        c.HasIndex(x => x.Number).IsUnique();
        c.Property(x => x.Title).HasMaxLength(200);
        c.Property(x => x.Description).HasMaxLength(4000);
        c.Property(x => x.Source).HasMaxLength(50);
        c.Property(x => x.Plant).HasMaxLength(150);
        c.Property(x => x.Line).HasMaxLength(100);
        c.Property(x => x.PartNumber).HasMaxLength(100);
        c.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        c.Property(x => x.Severity).HasConversion<string>().HasMaxLength(10);
        c.Property(x => x.RowVersion).IsRowVersion();
        c.HasIndex(x => x.Status);
        c.HasIndex(x => x.DueDate);
        c.HasIndex(x => x.OwnerId);
        c.HasIndex(x => x.Plant);
        c.HasOne<AppUser>().WithMany().HasForeignKey(x => x.InitiatorId).OnDelete(DeleteBehavior.Restrict);
        c.HasOne<AppUser>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
        c.HasOne<AppUser>().WithMany().HasForeignKey(x => x.ApproverId).OnDelete(DeleteBehavior.Restrict);
        var h = b.Entity<CarHistory>();
        h.ToTable("CarHistory");
        h.Property(x => x.FieldName).HasMaxLength(100).HasDefaultValue("Snapshot");
        h.Property(x => x.FromStatus).HasMaxLength(30);
        h.Property(x => x.ToStatus).HasMaxLength(30);
        h.HasIndex(x => new { x.CarId, x.OccurredAtUtc });
        h.HasOne<CorrectiveAction>().WithMany().HasForeignKey(x => x.CarId).OnDelete(DeleteBehavior.Restrict);
        h.HasOne<AppUser>().WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.Restrict);
        var a = b.Entity<Attachment>();
        a.Property(x => x.StorageKey).HasColumnName("StoredKey");
        a.HasIndex(x => x.StorageKey).IsUnique();
        a.HasIndex(x => x.CarId);
        a.HasOne<CorrectiveAction>().WithMany().HasForeignKey(x => x.CarId).OnDelete(DeleteBehavior.Restrict);
        a.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UploadedBy).OnDelete(DeleteBehavior.Restrict);
        a.HasOne<AppUser>().WithMany().HasForeignKey(x => x.DeletedBy).OnDelete(DeleteBehavior.Restrict);
        var o = b.Entity<OutboxMessage>();
        o.ToTable("NotificationOutbox");
        o.Property(x => x.Recipient).HasColumnName("RecipientKey");
        o.Property(x => x.PayloadJson).HasColumnName("SafePayloadJson");
        o.Property(x => x.EventId).HasMaxLength(350);
        o.Property(x => x.EventType).HasMaxLength(50);
        o.Property(x => x.DedupKey).HasMaxLength(350);
        o.HasIndex(x => x.DedupKey).IsUnique();
        o.HasIndex(x => new { x.SentAtUtc, x.NextAttemptAtUtc });
        o.HasOne<CorrectiveAction>().WithMany().HasForeignKey(x => x.CarId).OnDelete(DeleteBehavior.Restrict);
        var i = b.Entity<IdempotencyRecord>();
        i.ToTable("IdempotencyRecords");
        i.Property(x => x.Operation).HasMaxLength(100).HasDefaultValue("Car.Create");
        i.Property(x => x.Key).HasMaxLength(100);
        i.HasIndex(x => new { x.UserId, x.Operation, x.Key }).IsUnique();
        i.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        if (ChangeTracker.Entries<CarHistory>().Any(e => e.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("CAR history is append-only.");
        return base.SaveChangesAsync(ct);
    }
}
