using System.Net;

namespace ScoreCard.Integration.Tests;

[Trait("Category", "Integration")]
public sealed class SignInTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>, IAsyncLifetime
{
    private TestApp _app = null!;

    public ValueTask InitializeAsync()
    {
        _app = new TestApp(postgres.AppConnectionString);
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    [Fact]
    public async Task AC4_sign_in_any_email_case_opens_session()
    {
        var email = AuthClient.NewEmail();
        var orgName = $"Kurum {Guid.NewGuid():N}";
        using (var owner = _app.CreateClient())
        {
            await owner.SignUpOkAsync(email, orgName, "Ayşe Demir");
        }

        // Türkçe klavye: "i" büyük harfte "İ" olur; yine aynı hesap.
        foreach (var variant in new[] { email, " " + email.ToUpperInvariant() + "  ", AuthClient.TurkishUpper(email) })
        {
            using var client = _app.CreateClient();
            using var response = await client.SignInAsync(variant);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var me = await client.GetAsync("/api/auth/me");
            Assert.Equal(HttpStatusCode.OK, me.StatusCode);
            var session = await AuthClient.JsonAsync(me);
            Assert.Equal("Ayşe Demir", session.GetProperty("fullName").GetString());
            Assert.Equal(orgName, session.GetProperty("organizationName").GetString());
            Assert.Equal("owner", session.GetProperty("role").GetString());
        }
    }

    [Fact]
    public async Task AC5_wrong_password_and_unknown_email_same_response()
    {
        var email = AuthClient.NewEmail();
        using (var owner = _app.CreateClient())
        {
            await owner.SignUpOkAsync(email);
        }

        using var client = _app.CreateClient();
        using var wrongPassword = await client.SignInAsync(email, "yanlis-parola-uzun");
        using var unknownEmail = await client.SignInAsync(AuthClient.NewEmail());
        using var empty = await client.SignInAsync(string.Empty, string.Empty);

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, empty.StatusCode);
        var expected = await AuthClient.ProblemWithoutTraceAsync(wrongPassword);
        Assert.Contains("invalid_credentials", expected, StringComparison.Ordinal);
        Assert.Equal(expected, await AuthClient.ProblemWithoutTraceAsync(unknownEmail));
        Assert.Equal(expected, await AuthClient.ProblemWithoutTraceAsync(empty));

        using var me = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task AC6_lockout_after_5_failures_and_release_after_15_min()
    {
        var email = AuthClient.NewEmail();
        Guid userId;
        using (var owner = _app.CreateClient())
        {
            userId = (await owner.SignUpOkAsync(email)).GetProperty("userId").GetGuid();
        }

        using var client = _app.CreateClient();
        for (var attempt = 1; attempt <= 5; attempt++)
        {
            using var wrong = await client.SignInAsync(email, "yanlis-parola-uzun");
            Assert.NotEqual(HttpStatusCode.OK, wrong.StatusCode);
        }

        // 6. deneme: doğru parola da reddedilir.
        using (var locked = await client.SignInAsync(email))
        {
            Assert.Equal(HttpStatusCode.Locked, locked.StatusCode);
            Assert.Equal("locked_out", (await AuthClient.JsonAsync(locked)).GetProperty("code").GetString());
        }

        var lockoutEnd = await postgres.OwnerScalarAsync<DateTime>(
            "SELECT lockout_end::timestamp FROM organizations.users WHERE id = @u", ("u", userId));
        var remaining = lockoutEnd - DateTime.UtcNow;
        Assert.InRange(remaining, TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(15.5));

        // 15 dakikanın geçmesi: kilit bitişi geçmişe çekilir (plan 0002, Risk 5).
        await postgres.OwnerExecuteAsync(
            "UPDATE organizations.users SET lockout_end = now() - interval '1 second' WHERE id = @u", ("u", userId));
        using var released = await client.SignInAsync(email);
        Assert.Equal(HttpStatusCode.OK, released.StatusCode);
    }

    [Fact]
    public async Task AC6_success_resets_failure_count()
    {
        var email = AuthClient.NewEmail();
        using (var owner = _app.CreateClient())
        {
            await owner.SignUpOkAsync(email);
        }

        for (var round = 0; round < 2; round++)
        {
            using var client = _app.CreateClient();
            for (var attempt = 1; attempt <= 4; attempt++)
            {
                using var wrong = await client.SignInAsync(email, "yanlis-parola-uzun");
                Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
            }

            // 4 hatadan sonra başarılı giriş sayacı sıfırlar: ikinci turda da kilit yok.
            using var ok = await client.SignInAsync(email);
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        }
    }

    [Fact]
    public async Task AC7_rate_limit_sign_in_and_sign_up_then_window_resets()
    {
        const int window = 2;
        await using var limited = new TestApp(postgres.AppConnectionString, signInLimit: (3, window), signUpLimit: (2, window));
        using var client = limited.CreateClient();

        for (var i = 0; i < 3; i++)
        {
            using var allowed = await client.SignInAsync(AuthClient.NewEmail());
            Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);
        }

        using (var rejected = await client.SignInAsync(AuthClient.NewEmail()))
        {
            Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
            Assert.Equal("too_many_attempts", (await AuthClient.JsonAsync(rejected)).GetProperty("code").GetString());
        }

        for (var i = 0; i < 2; i++)
        {
            using var allowed = await limited.CreateClient().SignUpAsync(AuthClient.NewEmail(), $"Kurum {Guid.NewGuid():N}");
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }

        using (var rejected = await client.SignUpAsync(AuthClient.NewEmail()))
        {
            Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
            Assert.Equal("too_many_attempts", (await AuthClient.JsonAsync(rejected)).GetProperty("code").GetString());
        }

        await Task.Delay(TimeSpan.FromSeconds(window + 0.5), TestContext.Current.CancellationToken);

        using var again = await client.SignInAsync(AuthClient.NewEmail());
        Assert.Equal(HttpStatusCode.Unauthorized, again.StatusCode);
        using var signUpAgain = await client.SignUpAsync(AuthClient.NewEmail(), $"Kurum {Guid.NewGuid():N}");
        Assert.Equal(HttpStatusCode.OK, signUpAgain.StatusCode);
    }
}
