using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace ScoreCard.Integration.Tests;

/// <summary>AC-11: varsayılan ret (H2) ve CSRF.</summary>
[Trait("Category", "Integration")]
public sealed class AuthorizationTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>, IAsyncLifetime
{
    // Oturumsuz erişilebilen uç noktaların TAM listesi (R10). Yeni bir anonim uç nokta bu testi kırar.
    private static readonly string[] AnonymousAllowlist =
    [
        "GET /api/health",
        "POST /api/auth/sign-up",
        "POST /api/auth/sign-in",
        "GET /api/auth/antiforgery",
    ];

    private TestApp _app = null!;

    public ValueTask InitializeAsync()
    {
        _app = new TestApp(postgres.AppConnectionString);
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    [Fact]
    public async Task AC11_every_endpoint_requires_session_except_allowlist()
    {
        var endpoints = _app.Services.GetServices<EndpointDataSource>()
            .SelectMany(s => s.Endpoints)
            .OfType<RouteEndpoint>()
            .SelectMany(e => (e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET"])
                .Select(m => (Method: m, Pattern: "/" + e.RoutePattern.RawText!.TrimStart('/'), Endpoint: e)))
            .ToList();
        Assert.NotEmpty(endpoints);

        var anonymous = endpoints
            .Where(e => e.Endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(e => $"{e.Method} {e.Pattern}")
            .Order(StringComparer.Ordinal);
        Assert.Equal(AnonymousAllowlist.Order(StringComparer.Ordinal), anonymous);

        using var client = _app.CreateClient();
        foreach (var (method, pattern, endpoint) in endpoints.Where(e => e.Endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null))
        {
            var path = pattern
                .Replace("{id:guid}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal)
                .Replace("{documentName}", "v1", StringComparison.Ordinal);
            using var request = new HttpRequestMessage(new HttpMethod(method), new Uri(path, UriKind.Relative));
            if (method != "GET")
            {
                request.Headers.Add("X-XSRF-TOKEN", await client.AntiforgeryTokenAsync());
                request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
            }

            using var response = await client.Http.SendAsync(request, TestContext.Current.CancellationToken);
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{method} {pattern} oturumsuz {(int)response.StatusCode} döndü.");
        }
    }

    [Fact]
    public async Task AC11_every_unsafe_endpoint_requires_antiforgery()
    {
        var unsafeEndpoints = _app.Services.GetServices<EndpointDataSource>()
            .SelectMany(s => s.Endpoints)
            .OfType<RouteEndpoint>()
            .SelectMany(e => (e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET"])
                .Select(m => (Method: m, Pattern: "/" + e.RoutePattern.RawText!.TrimStart('/'))))
            .Where(e => e.Method is not ("GET" or "HEAD" or "OPTIONS"))
            .ToList();
        Assert.NotEmpty(unsafeEndpoints);

        // Oturum açık: yetkilendirme geçer, istek antiforgery filtresine ulaşır. /api grubu dışında
        // eşlenen yeni bir güvensiz uç nokta filtresiz kalır ve bu testi kırar.
        using var client = _app.CreateClient();
        await client.SignUpOkAsync(AuthClient.NewEmail());
        foreach (var (method, pattern) in unsafeEndpoints)
        {
            var path = pattern.Replace("{id:guid}", Guid.CreateVersion7().ToString(), StringComparison.Ordinal);
            using var request = new HttpRequestMessage(new HttpMethod(method), new Uri(path, UriKind.Relative))
            {
                Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json"),
            };

            using var response = await client.Http.SendAsync(request, TestContext.Current.CancellationToken);
            Assert.True(response.StatusCode == HttpStatusCode.BadRequest, $"{method} {pattern} belirteçsiz {(int)response.StatusCode} döndü.");
            Assert.Equal("antiforgery", (await AuthClient.JsonAsync(response)).GetProperty("code").GetString());
        }

        // Hiçbiri işlenmedi: oturum sürüyor.
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task AC11_unsafe_request_without_antiforgery_rejected()
    {
        using var client = _app.CreateClient();
        var email = AuthClient.NewEmail();

        // Anonim güvensiz istek de korunur (giriş CSRF'i).
        using (var signUp = await client.PostAsync("/api/auth/sign-up", new { organizationName = "K", fullName = "A", email, password = AuthClient.Password, currency = "TRY" }, withAntiforgery: false))
        {
            Assert.Equal(HttpStatusCode.BadRequest, signUp.StatusCode);
            Assert.Equal("antiforgery", (await AuthClient.JsonAsync(signUp)).GetProperty("code").GetString());
        }

        await client.SignUpOkAsync(email);

        using (var signOut = await client.PostAsync("/api/auth/sign-out", null, withAntiforgery: false))
        {
            Assert.Equal(HttpStatusCode.BadRequest, signOut.StatusCode);
        }

        // İşlem yapılmadı: oturum sürüyor.
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);

        using var withToken = await client.PostAsync("/api/auth/sign-out", null);
        Assert.Equal(HttpStatusCode.NoContent, withToken.StatusCode);
    }
}
