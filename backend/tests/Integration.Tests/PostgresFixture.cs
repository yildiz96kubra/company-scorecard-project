using System.Security.Cryptography;
using Npgsql;
using ScoreCard.Organizations.Persistence;
using Testcontainers.PostgreSql;

namespace ScoreCard.Integration.Tests;

/// <summary>
/// Paylaşılan PostgreSQL 18 container'ı. ASLA durdurulmaz (plan 0001, L-2); her çalıştırma temiz
/// bir container ile başlar ve sonunda kaldırılır (docs/testing.md, Resource hygiene 5).
/// Şema sahip bağlantısıyla kurulur; uygulama <see cref="AppConnectionString"/> ile — RLS'yi
/// aşamayan <c>scorecard_app</c> üyesi bir giriş kullanıcısıyla — bağlanır (plan 0002, Risk 3).
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    public const string Image = "postgres:18";
    private const string AppLogin = "scorecard_app_test";

    private readonly PostgreSqlContainer _container = NewContainer();

    /// <summary>Sahip (süper kullanıcı) bağlantısı: migration ve test kurulumu için.</summary>
    public string ConnectionString => _container.GetConnectionString();

    public string AppConnectionString { get; private set; } = string.Empty;

    public static PostgreSqlContainer NewContainer() => new PostgreSqlBuilder(Image).Build();

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        await OrganizationsDatabase.MigrateAsync(ConnectionString);

        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        await using (var owner = new NpgsqlConnection(ConnectionString))
        {
            await owner.OpenAsync();
            await using var create = new NpgsqlCommand(
                $"CREATE ROLE {AppLogin} LOGIN PASSWORD '{password}' IN ROLE {OrganizationsDatabase.AppRole}", owner);
            await create.ExecuteNonQueryAsync();
        }

        AppConnectionString = new NpgsqlConnectionStringBuilder(ConnectionString)
        {
            Username = AppLogin,
            Password = password,
        }.ConnectionString;
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    public async Task<T?> OwnerScalarAsync<T>(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        var result = await command.ExecuteScalarAsync();
        return result is null or DBNull ? default : (T)result;
    }

    public Task OwnerExecuteAsync(string sql, params (string Name, object Value)[] parameters) =>
        OwnerScalarAsync<object>(sql, parameters);
}
