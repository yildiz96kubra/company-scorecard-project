using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using ScoreCard.SharedKernel;

namespace ScoreCard.Organizations.Persistence;

/// <summary>
/// RLS'nin (katman 2) okuduğu <c>app.current_org</c> ayarını her bağlantı açılışında isteğin
/// kiracısına kurar; kiracı yoksa boş — politika hiçbir satır vermez (plan 0002, Risk 1).
/// Havuzdaki bir bağlantının eski değeri bu yüzden hiçbir zaman taşınmaz.
/// </summary>
internal sealed class TenantConnectionInterceptor(TenantContext tenant) : DbConnectionInterceptor
{
    public const string SettingName = "app.current_org";

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var command = CreateCommand(connection);
        command.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        await using var command = CreateCommand(connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private DbCommand CreateCommand(DbConnection connection)
    {
        var command = connection.CreateCommand();
        command.CommandText = $"SELECT set_config('{SettingName}', @org, false)";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "org";
        parameter.Value = tenant.OrgId?.ToString() ?? string.Empty;
        command.Parameters.Add(parameter);
        return command;
    }
}
