using Testcontainers.PostgreSql;

namespace ScoreCard.Integration.Tests;

/// <summary>
/// Paylaşılan PostgreSQL 18 container'ı. ASLA durdurulmaz (plan 0001, L-2); her çalıştırma temiz
/// bir container ile başlar ve sonunda kaldırılır (docs/testing.md, Resource hygiene 5).
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    public const string Image = "postgres:18";

    private readonly PostgreSqlContainer _container = NewContainer();

    public string ConnectionString => _container.GetConnectionString();

    public static PostgreSqlContainer NewContainer() => new PostgreSqlBuilder(Image).Build();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}
