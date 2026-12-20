using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Models;
using TaskTracker.Api.Security;

namespace TaskTracker.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options, CurrentUser? currentUser = null)
    : DbContext(options)
{
    public const string SoftDeleteFilter = "SoftDelete";
    private const string OwnerFilter = "Owner";

    // Read by the query filters each time a query runs.
    private string? UserId => currentUser?.Id;

    // Each DbSet<T> is a table. Tasks is the table of TaskItem rows.
    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    public DbSet<TaskEvent> TaskEvents => Set<TaskEvent>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Webhook> Webhooks => Set<Webhook>();
    public DbSet<WebhookDelivery> WebhookDeliveries => Set<WebhookDelivery>();

    // Applies to every DateTime property in the model.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<NullableUtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TaskItem>(entity =>
        {
            entity.Property(t => t.Title).IsRequired().HasMaxLength(100);
            entity.Property(t => t.Description).HasMaxLength(500);

            // Store the status as text ("Done") instead of a number, so the table is readable.
            entity.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);

            // Priority stays a number, because it is sorted by urgency and not alphabetically.
            entity.Property(t => t.Assignee).HasMaxLength(64);

            // Tags is a List<string>: EF Core stores it as a JSON array in one text column
            // and can still search inside it.

            // Every UPDATE gets "WHERE Version = <the version that was read>". If another request
            // changed the row in between, EF Core throws instead of overwriting that change.
            entity.Property(t => t.Version).IsConcurrencyToken();

            // Soft-deleted tasks stay out of every query that does not ask for them.
            entity.HasQueryFilter(SoftDeleteFilter, t => t.DeletedAt == null);

            // Every query sees only public tasks and the tasks of the current user.
            entity.HasQueryFilter(OwnerFilter, t => t.OwnerId == null || t.OwnerId == UserId);
            entity.Property(t => t.OwnerId).HasMaxLength(32);
            entity.HasIndex(t => t.OwnerId);
        });

        modelBuilder.Entity<TaskEvent>(entity =>
        {
            entity.Property(e => e.TaskTitle).HasMaxLength(100);
            entity.Property(e => e.Action).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.CorrelationId).HasMaxLength(64);
            entity.OwnsMany(e => e.Changes, changes => changes.ToJson());

            // No foreign key: the Purged entry outlives its task.
            entity.HasIndex(e => e.TaskId);

            entity.HasQueryFilter(OwnerFilter, e => e.OwnerId == null || e.OwnerId == UserId);
            entity.Property(e => e.OwnerId).HasMaxLength(32);
            entity.Property(e => e.ActorName).HasMaxLength(64);
            entity.HasIndex(e => e.OwnerId);
        });

        modelBuilder.Entity<IdempotencyRecord>(entity =>
        {
            entity.HasKey(r => new { r.OwnerId, r.Key });
            entity.Property(r => r.OwnerId).HasMaxLength(32);
            entity.Property(r => r.Key).HasMaxLength(IdempotencyRecord.MaxKeyLength);
            entity.Property(r => r.RequestHash).HasMaxLength(64);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(u => u.Id).HasMaxLength(32);
            entity.Property(u => u.Email).HasMaxLength(254);
            entity.Property(u => u.DisplayName).HasMaxLength(64);
            entity.Property(u => u.Role).HasMaxLength(20);
            entity.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Webhook>(entity =>
        {
            entity.Property(w => w.OwnerId).HasMaxLength(32);
            entity.Property(w => w.Name).HasMaxLength(64);
            entity.Property(w => w.Url).HasMaxLength(2048);
            entity.Property(w => w.Secret).HasMaxLength(128);
            entity.HasIndex(w => w.OwnerId);

            // Webhooks are never public: without a signed-in user none are visible.
            entity.HasQueryFilter(OwnerFilter, w => w.OwnerId == UserId);
        });

        modelBuilder.Entity<WebhookDelivery>(entity =>
        {
            entity.Property(d => d.Event).HasMaxLength(32);
            entity.Property(d => d.Status).HasMaxLength(16);
            entity.Property(d => d.Error).HasMaxLength(200);
            entity.Property(d => d.Signature).HasMaxLength(71);
            entity.HasOne(d => d.Webhook).WithMany().HasForeignKey(d => d.WebhookId).OnDelete(DeleteBehavior.Cascade);
            entity.HasQueryFilter(OwnerFilter, d => d.Webhook!.OwnerId == UserId);
        });
    }
}
