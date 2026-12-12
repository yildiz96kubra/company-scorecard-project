using Npgsql;

namespace ScoreCard.Integration.Tests;

/// <summary>
/// AC-13: veritabanı katmanı (H1 katman 2). Uygulamanın veritabanı kullanıcısıyla doğrudan SQL —
/// EF filtresi (katman 1) hiç devrede değil.
/// </summary>
[Trait("Category", "Integration")]
public sealed class RowLevelSecurityTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>, IAsyncLifetime
{
    private readonly Guid _orgA = Guid.CreateVersion7();
    private readonly Guid _orgB = Guid.CreateVersion7();
    private readonly Guid _userA = Guid.CreateVersion7();
    private readonly Guid _userB = Guid.CreateVersion7();

    public async ValueTask InitializeAsync()
    {
        foreach (var (org, user) in new[] { (_orgA, _userA), (_orgB, _userB) })
        {
            await postgres.OwnerExecuteAsync(
                "INSERT INTO organizations.organizations (id, name, currency, fiscal_year_start_month, time_zone, created_at) VALUES (@o, 'Kurum', 'TRY', 1, 'Europe/Istanbul', now())",
                ("o", org));
            await InsertUserAsOwnerAsync(user, org, "owner");
        }
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task AC13_app_role_sees_only_current_org()
    {
        await using var app = await OpenAppAsync(_orgA);

        Assert.Equal([_orgA], await ReadGuidsAsync(app, "SELECT id FROM organizations.organizations"));
        Assert.Equal([_userA], await ReadGuidsAsync(app, "SELECT id FROM organizations.users"));
        Assert.Empty(await ReadGuidsAsync(app, $"SELECT id FROM organizations.users WHERE org_id = '{_orgB}'"));
        Assert.Empty(await ReadGuidsAsync(app, $"SELECT id FROM organizations.organizations WHERE id = '{_orgB}'"));
    }

    [Fact]
    public async Task AC13_no_context_sees_no_rows()
    {
        await using var app = await OpenAppAsync(null);

        Assert.Empty(await ReadGuidsAsync(app, "SELECT id FROM organizations.organizations"));
        Assert.Empty(await ReadGuidsAsync(app, "SELECT id FROM organizations.users"));
    }

    [Fact]
    public async Task AC13_app_role_cannot_write_other_org()
    {
        await using var app = await OpenAppAsync(_orgA);

        await using (var update = new NpgsqlCommand($"UPDATE organizations.users SET full_name = 'x' WHERE id = '{_userB}'", app))
        {
            Assert.Equal(0, await update.ExecuteNonQueryAsync(TestContext.Current.CancellationToken));
        }

        await using (var delete = new NpgsqlCommand($"DELETE FROM organizations.organizations WHERE id = '{_orgB}'", app))
        {
            Assert.Equal(0, await delete.ExecuteNonQueryAsync(TestContext.Current.CancellationToken));
        }

        var insert = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(app, InsertUserSql(Guid.CreateVersion7(), _orgB, "owner")));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, insert.SqlState);

        var move = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(app, $"UPDATE organizations.users SET org_id = '{_orgB}' WHERE id = '{_userA}'"));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, move.SqlState);

        Assert.Equal("Kullanıcı", await postgres.OwnerScalarAsync<string>("SELECT full_name FROM organizations.users WHERE id = @u", ("u", _userB)));
    }

    [Fact]
    public async Task AC13_app_role_cannot_disable_rls()
    {
        await using var app = await OpenAppAsync(_orgA);

        var disable = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(app, "ALTER TABLE organizations.users DISABLE ROW LEVEL SECURITY"));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, disable.SqlState);

        var noForce = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(app, "ALTER TABLE organizations.users NO FORCE ROW LEVEL SECURITY"));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, noForce.SqlState);

        // row_security = off RLS'yi aşmaz: politika uygulanacak sorgu hata verir.
        await ExecuteAsync(app, "SET row_security = off");
        var read = await Assert.ThrowsAsync<PostgresException>(() => ReadGuidsAsync(app, "SELECT id FROM organizations.users"));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, read.SqlState);

        // Ne grup rolü ne giriş kullanıcısı süper kullanıcı ya da BYPASSRLS taşır.
        Assert.False(await postgres.OwnerScalarAsync<bool>("SELECT bool_or(rolbypassrls OR rolsuper) FROM pg_roles WHERE rolname IN ('scorecard_app', 'scorecard_app_test')"));
    }

    [Fact]
    public async Task AC13_account_directory_is_not_readable_by_app_role()
    {
        var emailA = $"A-{_userA:N}@ORNEK.COM";
        var emailB = $"B-{_userB:N}@ORNEK.COM";
        await postgres.OwnerExecuteAsync(
            "INSERT INTO organizations.account_directory (normalized_email, user_id, org_id) VALUES (@ea, @ua, @oa), (@eb, @ub, @ob)",
            ("ea", emailA), ("ua", _userA), ("oa", _orgA), ("eb", emailB), ("ub", _userB), ("ob", _orgB));
        await using var app = await OpenAppAsync(_orgA);

        // Dizin tablosu doğrudan okunamaz: bağlam A iken B'nin (ya da kimsenin) e-postası dökülemez.
        var dump = await Assert.ThrowsAsync<PostgresException>(() => ReadGuidsAsync(app, "SELECT user_id FROM organizations.account_directory"));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, dump.SqlState);

        // Tek erişim yolu: verilen tek e-postanın kaydını döndüren fonksiyon (girişte kiracıyı bulmak için).
        Assert.Equal([_userB], await ReadGuidsAsync(app, $"SELECT user_id FROM organizations.find_account('{emailB}')"));
        Assert.Empty(await ReadGuidsAsync(app, "SELECT user_id FROM organizations.find_account('YOK@ORNEK.COM')"));
    }

    [Fact]
    public async Task AC14_role_check_constraint()
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => InsertUserAsOwnerAsync(Guid.CreateVersion7(), _orgA, "admin"));
        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
    }

    private static string InsertUserSql(Guid id, Guid org, string role) =>
        $"""
        INSERT INTO organizations.users (id, org_id, full_name, role, email_confirmed, phone_number_confirmed,
            two_factor_enabled, lockout_enabled, access_failed_count)
        VALUES ('{id}', '{org}', 'Kullanıcı', '{role}', false, false, false, true, 0)
        """;

    private Task InsertUserAsOwnerAsync(Guid id, Guid org, string role) => postgres.OwnerExecuteAsync(InsertUserSql(id, org, role));

    private async Task<NpgsqlConnection> OpenAppAsync(Guid? org)
    {
        var connection = new NpgsqlConnection(postgres.AppConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        if (org is { } id)
        {
            await ExecuteAsync(connection, $"SELECT set_config('app.current_org', '{id}', false)");
        }

        return connection;
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<List<Guid>> ReadGuidsAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var ids = new List<Guid>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            ids.Add(reader.GetGuid(0));
        }

        return ids;
    }
}
