using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TaskTracker.Api.Data;
using TaskTracker.Api.Models;

namespace TaskTracker.Tests;

// Upgrades a database created by an older release and checks that its data survives.
public class MigrationTests
{
    [Fact]
    public async Task DatabaseFromVersion120_KeepsItsTasksAndGetsSensibleDefaults()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);

        // The last migration that shipped in v1.2.0.
        await db.GetService<IMigrator>().MigrateAsync("AddUpdatedAndCompletedAt");
        await using (var insert = connection.CreateCommand())
        {
            insert.CommandText =
                "INSERT INTO Tasks (Title, Description, Status, CreatedAt) " +
                "VALUES ('from 1.2.0', 'old', 'InProgress', '2026-11-01 10:00:00')";
            await insert.ExecuteNonQueryAsync();
        }

        await db.Database.MigrateAsync();

        var task = await db.Tasks.SingleAsync();
        Assert.Equal("from 1.2.0", task.Title);
        Assert.Equal("old", task.Description);
        Assert.Equal(TaskItemStatus.InProgress, task.Status);
        Assert.Equal(new DateTime(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc), task.CreatedAt);
        Assert.Equal(TaskPriority.Medium, task.Priority);
        Assert.Empty(task.Tags);
        Assert.Null(task.Assignee);
        Assert.Equal(1, task.Version);
        Assert.Null(task.DeletedAt);
        Assert.Null(task.OwnerId); // existing tasks stay public
    }
}
