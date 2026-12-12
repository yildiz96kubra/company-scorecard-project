using System.Globalization;
using Npgsql;

namespace ScoreCard.Host.Health;

/// <summary>
/// Veritabanına ulaşılabildiğini yoklar. Bağlantı ve sorgu birlikte <see cref="Timeout"/> ile
/// sınırlıdır (spec 0001 R10: 2 sn). Hata ayrıntısı dışarı sızmaz; yalnız loglanır.
/// </summary>
public sealed partial class DatabaseProbe(NpgsqlDataSource? dataSource, ILogger<DatabaseProbe> logger)
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(2);

    public async Task<DatabaseProbeResult> CheckAsync(CancellationToken cancellationToken)
    {
        if (dataSource is null)
        {
            LogNotConfigured(logger);
            return DatabaseProbeResult.Unreachable;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);
        try
        {
            await using var connection = await dataSource.OpenConnectionAsync(timeout.Token);
            await using var command = new NpgsqlCommand("SHOW server_version_num", connection);
            var raw = await command.ExecuteScalarAsync(timeout.Token) as string;
            var versionNumber = int.Parse(raw ?? "0", CultureInfo.InvariantCulture);
            return DatabaseProbeResult.Connected(versionNumber / 10000);
        }
#pragma warning disable CA1031 // Yoklama her hatada "ulaşılamıyor" demeli; ayrıntı yalnız loga gider.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogUnreachable(logger, ex.GetType().Name);
            return DatabaseProbeResult.Unreachable;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Database probe: no connection string configured")]
    private static partial void LogNotConfigured(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Database probe failed: {ErrorType}")]
    private static partial void LogUnreachable(ILogger logger, string errorType);
}
