using System.Net;
using Microsoft.Net.Http.Headers;

namespace ScoreCard.Integration.Tests;

[Trait("Category", "Integration")]
public sealed class SessionTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private const string CookieName = "__Host-scorecard";

    [Fact]
    public async Task AC9_sliding_12h_expiry()
    {
        var time = new ManualTimeProvider(DateTimeOffset.UtcNow);
        await using var app = new TestApp(postgres.AppConnectionString, time);
        using var client = app.CreateClient();
        await client.SignUpOkAsync(AuthClient.NewEmail());

        // Her kullanım süreyi yeniler: 11 + 11 saat, toplam 12 saati aşar ama oturum sürer.
        time.Advance(TimeSpan.FromHours(11));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);
        time.Advance(TimeSpan.FromHours(11));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);

        // 12 saat hareketsizlik: oturum biter.
        time.Advance(TimeSpan.FromHours(12) + TimeSpan.FromMinutes(1));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task AC9_remember_me_persists_14_days_otherwise_session_cookie()
    {
        var time = new ManualTimeProvider(DateTimeOffset.UtcNow);
        await using var app = new TestApp(postgres.AppConnectionString, time);
        var email = AuthClient.NewEmail();
        using (var owner = app.CreateClient())
        {
            await owner.SignUpOkAsync(email);
        }

        // "Beni hatırla" yok: tarayıcı oturumu çerezi (Expires yok) — tarayıcı kapanınca biter.
        using (var plain = app.CreateClient())
        {
            using var response = await plain.SignInAsync(email);
            var cookie = SessionCookie(response);
            Assert.Null(cookie.Expires);
            Assert.True(cookie.HttpOnly);
            Assert.True(cookie.Secure);
            Assert.Equal(Microsoft.Net.Http.Headers.SameSiteMode.Lax, cookie.SameSite);
        }

        // "Beni hatırla": kalıcı çerez, 14 gün.
        using var remembered = app.CreateClient();
        using (var response = await remembered.SignInAsync(email, rememberMe: true))
        {
            var cookie = SessionCookie(response);
            Assert.NotNull(cookie.Expires);
            Assert.InRange(cookie.Expires!.Value - time.GetUtcNow(), TimeSpan.FromDays(14) - TimeSpan.FromMinutes(1), TimeSpan.FromDays(14) + TimeSpan.FromMinutes(1));
            Assert.True(cookie.HttpOnly);
            Assert.True(cookie.Secure);
        }

        // 12 saatten uzun hareketsizlikte bile sürer (13 gün); 14 günü aşan hareketsizlikte biter.
        time.Advance(TimeSpan.FromDays(13));
        Assert.Equal(HttpStatusCode.OK, (await remembered.GetAsync("/api/auth/me")).StatusCode);
        time.Advance(TimeSpan.FromDays(14) + TimeSpan.FromMinutes(1));
        Assert.Equal(HttpStatusCode.Unauthorized, (await remembered.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task AC10_sign_out_ends_session()
    {
        await using var app = new TestApp(postgres.AppConnectionString);
        using var client = app.CreateClient();
        var session = await client.SignUpOkAsync(AuthClient.NewEmail());
        var userPath = $"/api/users/{session.GetProperty("userId").GetGuid()}";
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(userPath)).StatusCode);

        using var signOut = await client.PostAsync("/api/auth/sign-out", null);

        Assert.Equal(HttpStatusCode.NoContent, signOut.StatusCode);
        var cleared = SessionCookie(signOut);
        Assert.True(cleared.Expires < DateTimeOffset.UtcNow, "Çıkış çerezi silmeli.");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(userPath)).StatusCode);
    }

    private static SetCookieHeaderValue SessionCookie(HttpResponseMessage response)
    {
        Assert.True(response.Headers.TryGetValues("Set-Cookie", out var values), "Set-Cookie yok.");
        var cookies = SetCookieHeaderValue.ParseList(values.ToList());
        return Assert.Single(cookies, c => c.Name.Value == CookieName);
    }
}
