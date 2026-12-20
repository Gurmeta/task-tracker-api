using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace TaskTracker.Api.Data;

// SQLite ignores case only for the letters A to Z. These functions compare the way .NET does,
// so a search also matches Cyrillic, Greek or accented text written in another case.
public static class SqliteText
{
    // Calls to these two are translated to SQL; they are never executed as C#.
    public static bool Contains(string? text, string term) => throw new NotSupportedException();

    public static bool Same(string? text, string other) => throw new NotSupportedException();

    public static void Map(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDbFunction(typeof(SqliteText).GetMethod(nameof(Contains))!).HasName("text_contains");
        modelBuilder.HasDbFunction(typeof(SqliteText).GetMethod(nameof(Same))!).HasName("text_same");
    }

    // Has to be called for the connection of a query that uses them. Repeating it is harmless.
    public static void Register(AppDbContext db)
    {
        var connection = (SqliteConnection)db.Database.GetDbConnection();
        connection.CreateFunction("text_contains",
            (string? text, string term) => text?.Contains(term, StringComparison.OrdinalIgnoreCase) == true,
            isDeterministic: true);
        connection.CreateFunction("text_same",
            (string? text, string other) => string.Equals(text, other, StringComparison.OrdinalIgnoreCase),
            isDeterministic: true);
    }
}
