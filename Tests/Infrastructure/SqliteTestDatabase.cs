using Gridly.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Gridly.Tests.Infrastructure;

// An in-memory SQLite database built from the real migrations. The connection stays open for the
// lifetime of the test, so every context created from it sees the same data.
internal sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<GridlyDbContext> _options;

    public SqliteTestDatabase()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<GridlyDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = CreateContext();
        context.Database.Migrate();
    }

    public GridlyDbContext CreateContext() => new(_options);

    public void Dispose() => _connection.Dispose();
}
