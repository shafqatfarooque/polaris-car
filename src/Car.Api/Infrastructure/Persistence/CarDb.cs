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
        b.HasSequence<long>("CarNumbers").StartsAt(21);
        var c = b.Entity<CorrectiveAction>();
        c.ToTable("Cars");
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
        h.HasIndex(x => new { x.CarId, x.OccurredAtUtc });
        h.HasOne<CorrectiveAction>().WithMany().HasForeignKey(x => x.CarId).OnDelete(DeleteBehavior.Restrict);
        h.HasOne<AppUser>().WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.Restrict);
        var a = b.Entity<Attachment>();
        a.HasIndex(x => x.StorageKey).IsUnique();
        a.HasIndex(x => x.CarId);
        a.HasOne<CorrectiveAction>().WithMany().HasForeignKey(x => x.CarId).OnDelete(DeleteBehavior.Restrict);
        a.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UploadedBy).OnDelete(DeleteBehavior.Restrict);
        a.HasOne<AppUser>().WithMany().HasForeignKey(x => x.DeletedBy).OnDelete(DeleteBehavior.Restrict);
        var o = b.Entity<OutboxMessage>();
        o.Property(x => x.DedupKey).HasMaxLength(350);
        o.HasIndex(x => x.DedupKey).IsUnique();
        o.HasIndex(x => new { x.SentAtUtc, x.NextAttemptAtUtc });
        o.HasOne<CorrectiveAction>().WithMany().HasForeignKey(x => x.CarId).OnDelete(DeleteBehavior.Restrict);
        var i = b.Entity<IdempotencyRecord>();
        i.Property(x => x.Key).HasMaxLength(100);
        i.HasIndex(x => new { x.UserId, x.Key }).IsUnique();
        i.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        if (ChangeTracker.Entries<CarHistory>().Any(e => e.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("CAR history is append-only.");
        return base.SaveChangesAsync(ct);
    }
}
