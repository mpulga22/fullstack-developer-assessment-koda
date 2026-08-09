using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ProjectTracker.Api.Data;

namespace ProjectTracker.Api.Tests.Support;

/// <summary>
/// A throwaway SQLite database held in memory for the lifetime of one test.
/// </summary>
/// <remarks>
/// Real SQLite rather than the EF in-memory provider: the in-memory provider does
/// not enforce constraints or translate queries the way the production database
/// does, so tests written against it can pass while the app fails. The schema is
/// built by running the migrations, which checks them as a side effect.
/// </remarks>
internal sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public TestDatabase()
    {
        // The database lives as long as the connection stays open.
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        using var db = CreateContext();
        db.Database.Migrate();
    }

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    public void Dispose() => _connection.Dispose();
}
