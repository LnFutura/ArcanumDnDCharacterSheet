using Arcanum.Server.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Arcanum.Tests.Server;

/// <summary>
/// Настоящая SQLite, но в памяти: живёт, пока открыто соединение, и исчезает после теста.
/// Миграции применяются те же, что и в приложении, поэтому тест проверяет реальную схему.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public TestDatabase()
    {
        _connection.Open();
        using var context = CreateContext();
        context.Database.Migrate();
    }

    /// <summary>Каждый вызов — новое подключение к той же базе, как отдельный запрос к серверу.</summary>
    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    public void Dispose() => _connection.Dispose();
}
