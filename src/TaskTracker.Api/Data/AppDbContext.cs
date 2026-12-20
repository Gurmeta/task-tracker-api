using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Models;

namespace TaskTracker.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Each DbSet<T> is a table. Tasks is the table of TaskItem rows.
    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    public DbSet<TaskEvent> TaskEvents => Set<TaskEvent>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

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

            // Soft-deleted tasks stay out of every query that does not call IgnoreQueryFilters.
            entity.HasQueryFilter(t => t.DeletedAt == null);
        });

        modelBuilder.Entity<TaskEvent>(entity =>
        {
            entity.Property(e => e.TaskTitle).HasMaxLength(100);
            entity.Property(e => e.Action).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.CorrelationId).HasMaxLength(64);
            entity.OwnsMany(e => e.Changes, changes => changes.ToJson());

            // No foreign key: the Purged entry outlives its task.
            entity.HasIndex(e => e.TaskId);
        });

        modelBuilder.Entity<IdempotencyRecord>(entity =>
        {
            entity.HasKey(r => r.Key);
            entity.Property(r => r.Key).HasMaxLength(IdempotencyRecord.MaxKeyLength);
            entity.Property(r => r.RequestHash).HasMaxLength(64);
        });
    }
}
