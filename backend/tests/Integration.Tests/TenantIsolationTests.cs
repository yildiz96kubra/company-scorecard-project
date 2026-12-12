using System.Net;

namespace ScoreCard.Integration.Tests;

/// <summary>AC-12: uygulama katmanı (H1 katman 1) — iki kurum, API üzerinden.</summary>
[Trait("Category", "Integration")]
public sealed class TenantIsolationTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>, IAsyncLifetime
{
    private TestApp _app = null!;
    private AuthClient _a = null!;
    private Guid _userA;
    private Guid _userB;
    private Guid _orgB;
    private string _emailB = string.Empty;
    private readonly string _orgNameA = $"Kurum A {Guid.NewGuid():N}";
    private readonly string _orgNameB = $"Kurum B {Guid.NewGuid():N}";

    public async ValueTask InitializeAsync()
    {
        _app = new TestApp(postgres.AppConnectionString);
        _a = _app.CreateClient();
        _userA = (await _a.SignUpOkAsync(AuthClient.NewEmail(), _orgNameA, "Ali Kaya")).GetProperty("userId").GetGuid();

        using var b = _app.CreateClient();
        _emailB = AuthClient.NewEmail();
        _userB = (await b.SignUpOkAsync(_emailB, _orgNameB, "Bora Yıldırım")).GetProperty("userId").GetGuid();
        _orgB = (await postgres.OwnerScalarAsync<Guid?>("SELECT org_id FROM organizations.users WHERE id = @u", ("u", _userB)))!.Value;
    }

    public async ValueTask DisposeAsync()
    {
        _a.Dispose();
        await _app.DisposeAsync();
    }

    [Fact]
    public async Task AC12_other_org_user_is_404_without_leak()
    {
        // Pozitif kontrol: kendi kullanıcısı görünür.
        Assert.Equal(HttpStatusCode.OK, (await _a.GetAsync($"/api/users/{_userA}")).StatusCode);

        using var other = await _a.GetAsync($"/api/users/{_userB}");
        using var missing = await _a.GetAsync($"/api/users/{Guid.CreateVersion7()}");

        Assert.Equal(HttpStatusCode.NotFound, other.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        // Var olan başka kurum kaydı ile hiç olmayan kayıt ayırt edilemez.
        var otherBody = await AuthClient.ProblemWithoutTraceAsync(other);
        Assert.Equal(await AuthClient.ProblemWithoutTraceAsync(missing), otherBody);
        foreach (var secret in new[] { "Bora", _emailB, _orgNameB, _orgB.ToString() })
        {
            Assert.DoesNotContain(secret, otherBody, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task AC12_org_id_in_route_query_or_body_is_ignored()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri($"/api/auth/me?orgId={_orgB}&org_id={_orgB}", UriKind.Relative));
        request.Headers.Add("X-Org-Id", _orgB.ToString());
        using var me = await _a.Http.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var session = await AuthClient.JsonAsync(me);
        Assert.Equal(_orgNameA, session.GetProperty("organizationName").GetString());
        Assert.Equal(_userA, session.GetProperty("userId").GetGuid());

        Assert.Equal(HttpStatusCode.NotFound, (await _a.GetAsync($"/api/users/{_userB}?orgId={_orgB}")).StatusCode);

        // Gövdedeki kurum kimliği de bir şey değiştirmez: çıkış yalnız kendi oturumunu bitirir.
        using var signOut = await _a.PostAsync("/api/auth/sign-out", new { orgId = _orgB, userId = _userB });
        Assert.Equal(HttpStatusCode.NoContent, signOut.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _a.GetAsync("/api/auth/me")).StatusCode);
    }
}
