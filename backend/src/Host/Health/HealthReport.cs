using System.Text.Json.Serialization;

namespace ScoreCard.Host.Health;

/// <summary>Sistemin genel durumu (spec 0001, sağlık sözleşmesi).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<HealthStatus>))]
public enum HealthStatus
{
    [JsonStringEnumMemberName("ok")] Ok,
    [JsonStringEnumMemberName("degraded")] Degraded,
}

/// <summary>Veritabanı bağlantı durumu.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DatabaseStatus>))]
public enum DatabaseStatus
{
    [JsonStringEnumMemberName("connected")] Connected,
    [JsonStringEnumMemberName("unreachable")] Unreachable,
}

/// <summary>Veritabanı durumu: yalnız durum ve ana sürüm — bağlantı ayrıntısı asla (R7, AC-6).</summary>
public sealed record DatabaseHealth(DatabaseStatus Status, int? MajorVersion);

/// <summary><c>GET /api/health</c> gövdesi. API çalıştığı sürece yanıt her zaman 200'dür.</summary>
public sealed record HealthReport(HealthStatus Status, string Version, DatabaseHealth Database)
{
    /// <summary>Veritabanı yoklamasının sonucunu sözleşmeye eşler (saf fonksiyon).</summary>
    public static HealthReport From(string version, DatabaseProbeResult probe)
    {
        ArgumentNullException.ThrowIfNull(probe);
        return probe.Reachable
            ? new HealthReport(HealthStatus.Ok, version, new DatabaseHealth(DatabaseStatus.Connected, probe.MajorVersion))
            : new HealthReport(HealthStatus.Degraded, version, new DatabaseHealth(DatabaseStatus.Unreachable, null));
    }
}

/// <summary>Veritabanı yoklamasının iç sonucu; dışarıya yalnız <see cref="HealthReport"/> çıkar.</summary>
public sealed record DatabaseProbeResult(bool Reachable, int? MajorVersion)
{
    public static DatabaseProbeResult Unreachable { get; } = new(false, null);

    public static DatabaseProbeResult Connected(int majorVersion) => new(true, majorVersion);
}
