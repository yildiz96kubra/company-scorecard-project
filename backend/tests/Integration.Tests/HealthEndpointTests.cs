using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using ScoreCard.SharedKernel;

namespace ScoreCard.Integration.Tests;

[Trait("Category", "Integration")]
public sealed class HealthEndpointTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    // Hiçbir şeyin dinlemediği bir adres: bağlantı hemen reddedilir.
    private const string ClosedPortConnectionString =
        "Host=127.0.0.1;Port=1;Username=closed_user;Password=closed_secret;Database=closed_db";

    [Fact]
    public async Task AC7_database_up_reports_connected_pg18()
    {
        var (status, body) = await GetHealthAsync(postgres.ConnectionString);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("ok", body.GetProperty("status").GetString());
        Assert.Equal(AppVersion.Current, body.GetProperty("version").GetString());
        Assert.Equal("connected", body.GetProperty("database").GetProperty("status").GetString());
        Assert.Equal(18, body.GetProperty("database").GetProperty("majorVersion").GetInt32());
    }

    [Fact]
    public async Task AC7_database_stopped_reports_unreachable()
    {
        await using var own = PostgresFixture.NewContainer();
        await own.StartAsync(TestContext.Current.CancellationToken);
        var connectionString = own.GetConnectionString();
        await own.StopAsync(TestContext.Current.CancellationToken);

        var (status, body) = await GetHealthAsync(connectionString);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("degraded", body.GetProperty("status").GetString());
        Assert.Equal("unreachable", body.GetProperty("database").GetProperty("status").GetString());
    }

    [Fact]
    public async Task AC5_database_down_returns_200_degraded_body()
    {
        var (status, body) = await GetHealthAsync(ClosedPortConnectionString);

        // Sözleşme: API çalıştığı sürece 200; durum gövdede (MSW handler'ları aynı kodu döndürür).
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("degraded", body.GetProperty("status").GetString());
        Assert.Equal(AppVersion.Current, body.GetProperty("version").GetString());
        Assert.Equal("unreachable", body.GetProperty("database").GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("database").GetProperty("majorVersion").ValueKind);
    }

    [Fact]
    public async Task R10_database_unresponsive_reports_unreachable_within_2s()
    {
        await using var own = PostgresFixture.NewContainer();
        await own.StartAsync(TestContext.Current.CancellationToken);
        var connectionString = own.GetConnectionString();
        await own.PauseAsync(TestContext.Current.CancellationToken);
        try
        {
            var stopwatch = Stopwatch.StartNew();
            var (status, body) = await GetHealthAsync(connectionString);
            stopwatch.Stop();

            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Equal("unreachable", body.GetProperty("database").GetProperty("status").GetString());
            Assert.True(stopwatch.Elapsed <= TimeSpan.FromSeconds(3), $"Yanıt {stopwatch.Elapsed.TotalSeconds:F1} sn sürdü (sınır 2 sn + pay).");
        }
        finally
        {
            await own.UnpauseAsync(TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task AC6_responses_never_leak_connection_details()
    {
        var upConnection = new NpgsqlConnectionStringBuilder(postgres.ConnectionString);
        var cases = new[] { postgres.ConnectionString, ClosedPortConnectionString };
        string[] forbidden =
        [
            "127.0.0.1", "localhost", "Port", "Host=", "closed_user", "closed_secret", "closed_db",
            upConnection.Username!, upConnection.Password!, upConnection.Database!,
            upConnection.Port.ToString(System.Globalization.CultureInfo.InvariantCulture),
            "Exception", "Npgsql", "at ",
        ];

        foreach (var connectionString in cases)
        {
            var (_, body) = await GetHealthAsync(connectionString);
            var raw = body.GetRawText();

            // Yalnız sözleşmedeki alanlar: status, version, database{status, majorVersion}.
            Assert.Equal(["status", "version", "database"], body.EnumerateObject().Select(p => p.Name));
            Assert.Equal(["status", "majorVersion"], body.GetProperty("database").EnumerateObject().Select(p => p.Name));
            foreach (var secret in forbidden)
            {
                Assert.DoesNotContain(secret, raw, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    private static async Task<(HttpStatusCode Status, JsonElement Body)> GetHealthAsync(string connectionString)
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:ScoreCard", connectionString);
        });
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri("/api/health", UriKind.Relative), TestContext.Current.CancellationToken);
        var json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(json);
        return (response.StatusCode, document.RootElement.Clone());
    }
}
