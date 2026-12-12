using System.Net;
using System.Net.Http.Json;

namespace ScoreCard.Integration.Tests;

/// <summary>AC-15: parola, kişisel veri ve iç ayrıntı (H3, docs/security.md).</summary>
[Trait("Category", "Integration")]
public sealed class SensitiveDataTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private const string ClosedPortConnectionString =
        "Host=127.0.0.1;Port=1;Username=closed_user;Password=closed_secret;Database=closed_db";

    [Fact]
    public async Task AC15_password_stored_only_as_hash()
    {
        await using var app = new TestApp(postgres.AppConnectionString);
        using var client = app.CreateClient();
        var userId = (await client.SignUpOkAsync(AuthClient.NewEmail())).GetProperty("userId").GetGuid();

        var hash = await postgres.OwnerScalarAsync<string>("SELECT password_hash FROM organizations.users WHERE id = @u", ("u", userId));
        Assert.StartsWith("AQAAAA", hash, StringComparison.Ordinal); // Identity v3 özeti (PBKDF2)

        var everything = await postgres.OwnerScalarAsync<string>(
            """
            SELECT string_agg(t, ' ') FROM (
                SELECT row_to_json(o)::text AS t FROM organizations.organizations o
                UNION ALL SELECT row_to_json(u)::text FROM organizations.users u
                UNION ALL SELECT row_to_json(d)::text FROM organizations.account_directory d) x
            """);
        Assert.DoesNotContain(AuthClient.Password, everything, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AC15_logs_hold_no_password_hash_or_raw_email()
    {
        var logs = new LogSink();
        await using var app = new TestApp(postgres.AppConnectionString, logs: logs);
        var email = AuthClient.NewEmail();
        Guid userId;
        using (var owner = app.CreateClient())
        {
            userId = (await owner.SignUpOkAsync(email)).GetProperty("userId").GetGuid();
            using var again = await app.CreateClient().SignUpAsync(email);
            Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        }

        using var client = app.CreateClient();
        for (var i = 0; i < 6; i++)
        {
            using var _ = await client.SignInAsync(email, "yanlis-parola-uzun");
        }

        using (var unknown = await client.SignInAsync(AuthClient.NewEmail()))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        }

        var hash = await postgres.OwnerScalarAsync<string>("SELECT password_hash FROM organizations.users WHERE id = @u", ("u", userId));
        var all = string.Join(Environment.NewLine, logs.Lines);

        // Pozitif kontrol: olaylar loglandı, e-posta maskeli.
        Assert.Contains("Sign-in failed", all, StringComparison.Ordinal);
        Assert.Contains("account locked", all, StringComparison.Ordinal);
        Assert.Contains("k***@o***.tr", all, StringComparison.Ordinal);

        Assert.DoesNotContain(AuthClient.Password, all, StringComparison.Ordinal);
        Assert.DoesNotContain("yanlis-parola-uzun", all, StringComparison.Ordinal);
        Assert.DoesNotContain(hash!, all, StringComparison.Ordinal);
        Assert.DoesNotContain(email, all, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(email.Split('@')[0], all, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AC15_error_responses_hold_no_internals()
    {
        await using var broken = new TestApp(ClosedPortConnectionString);
        using var client = broken.CreateClient();

        using var dbDown = await client.SignInAsync(AuthClient.NewEmail());
        Assert.Equal(HttpStatusCode.InternalServerError, dbDown.StatusCode);

        using var malformed = await client.Http.SendAsync(
            new HttpRequestMessage(HttpMethod.Post, new Uri("/api/auth/sign-in", UriKind.Relative))
            {
                Content = new StringContent("{\"email\": ", System.Text.Encoding.UTF8, "application/json"),
                Headers = { { "X-XSRF-TOKEN", await client.AntiforgeryTokenAsync() } },
            },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);

        foreach (var response in new[] { dbDown, malformed })
        {
            var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            foreach (var secret in new[] { "Exception", "Npgsql", "   at ", "127.0.0.1", "Host=", "closed_user", "closed_secret", "SELECT", "organizations." })
            {
                Assert.DoesNotContain(secret, body, StringComparison.OrdinalIgnoreCase);
            }
        }

        _ = await dbDown.Content.ReadFromJsonAsync<object>(TestContext.Current.CancellationToken);
    }
}
