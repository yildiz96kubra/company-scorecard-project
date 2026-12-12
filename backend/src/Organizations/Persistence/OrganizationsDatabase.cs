using Microsoft.EntityFrameworkCore;
using Npgsql;
using ScoreCard.SharedKernel;

namespace ScoreCard.Organizations.Persistence;

/// <summary>Veritabanı şeması: migration'lar tablo sahibi bağlantısıyla uygulanır (plan 0002, Risk 3).</summary>
public static class OrganizationsDatabase
{
    /// <summary>Uygulamanın veritabanı rolü: DML yetkisi var; tablo sahibi değil, RLS'yi aşamaz.</summary>
    public const string AppRole = "scorecard_app";

    public static async Task MigrateAsync(string ownerConnectionString, CancellationToken cancellationToken = default)
    {
        await using var dataSource = NpgsqlDataSource.Create(ownerConnectionString);
        var options = Configure(new DbContextOptionsBuilder<OrganizationsDbContext>(), dataSource).Options;
        await using var db = new OrganizationsDbContext(options, new TenantContext());
        await db.Database.MigrateAsync(cancellationToken);
    }

    internal static DbContextOptionsBuilder<OrganizationsDbContext> Configure(DbContextOptionsBuilder<OrganizationsDbContext> builder, NpgsqlDataSource? dataSource)
    {
        static void Npgsql(Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure.NpgsqlDbContextOptionsBuilder o) =>
            o.MigrationsHistoryTable("__ef_migrations_history", OrganizationsDbContext.Schema);

        if (dataSource is null)
        {
            builder.UseNpgsql(Npgsql);
        }
        else
        {
            builder.UseNpgsql(dataSource, Npgsql);
        }

        builder.UseSnakeCaseNamingConvention();
        return builder;
    }
}
