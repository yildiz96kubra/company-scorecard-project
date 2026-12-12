using ScoreCard.Host.Health;

namespace ScoreCard.Host.Tests;

public class HealthReportTests
{
    [Fact]
    public void AC3_database_connected_reports_ok_with_major_version()
    {
        var report = HealthReport.From("0.1.0", DatabaseProbeResult.Connected(18));

        Assert.Equal(HealthStatus.Ok, report.Status);
        Assert.Equal("0.1.0", report.Version);
        Assert.Equal(DatabaseStatus.Connected, report.Database.Status);
        Assert.Equal(18, report.Database.MajorVersion);
    }

    [Fact]
    public void AC5_database_down_reports_degraded()
    {
        var report = HealthReport.From("0.1.0", DatabaseProbeResult.Unreachable);

        Assert.Equal(HealthStatus.Degraded, report.Status);
        Assert.Equal("0.1.0", report.Version);
        Assert.Equal(DatabaseStatus.Unreachable, report.Database.Status);
        Assert.Null(report.Database.MajorVersion);
    }
}
