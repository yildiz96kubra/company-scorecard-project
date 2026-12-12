using Microsoft.AspNetCore.Http.HttpResults;
using ScoreCard.SharedKernel;

namespace ScoreCard.Host.Health;

public static class HealthEndpoints
{
    /// <summary>
    /// <c>GET /api/health</c> (<c>/api</c> grubu altında) — anonim (docs/security.md). API çalıştığı sürece her zaman 200;
    /// durum gövdededir (plan 0001, sağlık sözleşmesi).
    /// </summary>
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", GetHealthAsync)
            .WithName("GetHealth")
            .AllowAnonymous();
        return app;
    }

    private static async Task<Ok<HealthReport>> GetHealthAsync(DatabaseProbe probe, CancellationToken cancellationToken)
    {
        var result = await probe.CheckAsync(cancellationToken);
        return TypedResults.Ok(HealthReport.From(AppVersion.Current, result));
    }
}
