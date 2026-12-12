using System.Net;

namespace ScoreCard.Integration.Tests;

[Trait("Category", "Integration")]
public sealed class SignUpTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>, IAsyncLifetime
{
    private TestApp _app = null!;

    public ValueTask InitializeAsync()
    {
        _app = new TestApp(postgres.AppConnectionString);
        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();

    [Fact]
    public async Task AC1_sign_up_creates_org_owner_session_and_defaults()
    {
        using var client = _app.CreateClient();
        var email = AuthClient.NewEmail();
        var orgName = $"Kurum {Guid.NewGuid():N}";

        using var response = await client.SignUpAsync(email, orgName, "  Ayşe Demir ", currency: "USD");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var session = await AuthClient.JsonAsync(response);
        Assert.Equal("Ayşe Demir", session.GetProperty("fullName").GetString());
        Assert.Equal(orgName, session.GetProperty("organizationName").GetString());
        Assert.Equal("owner", session.GetProperty("role").GetString());

        // Oturum açık: /me aynı kullanıcıyı döndürür.
        using var me = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Equal(session.GetProperty("userId").GetGuid(), (await AuthClient.JsonAsync(me)).GetProperty("userId").GetGuid());

        // Kurum varsayılanları (R2) ve seçilen para birimi.
        Assert.Equal("USD|1|Europe/Istanbul", await postgres.OwnerScalarAsync<string>(
            "SELECT currency || '|' || fiscal_year_start_month || '|' || time_zone FROM organizations.organizations WHERE name = @n", ("n", orgName)));

        // E-posta doğrulanmamış başlar (R5).
        Assert.False(await postgres.OwnerScalarAsync<bool>(
            "SELECT email_confirmed FROM organizations.users WHERE id = @u", ("u", session.GetProperty("userId").GetGuid())));
    }

    [Fact]
    public async Task AC14_sign_up_user_is_owner()
    {
        using var client = _app.CreateClient();
        var session = await client.SignUpOkAsync(AuthClient.NewEmail());

        Assert.Equal("owner", await postgres.OwnerScalarAsync<string>(
            "SELECT role FROM organizations.users WHERE id = @u", ("u", session.GetProperty("userId").GetGuid())));
    }

    [Fact]
    public async Task AC2_invalid_fields_return_field_errors_and_create_nothing()
    {
        using var client = _app.CreateClient();
        var email = "ayse@demir";

        using var response = await client.PostAsync("/api/auth/sign-up", new
        {
            organizationName = "   ",
            fullName = new string('a', 101),
            email,
            password = new string('a', 11),
            currency = "GBP",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await AuthClient.JsonAsync(response)).GetProperty("errors");
        Assert.Equal("required", errors.GetProperty("organizationName")[0].GetString());
        Assert.Equal("tooLong", errors.GetProperty("fullName")[0].GetString());
        Assert.Equal("invalid", errors.GetProperty("email")[0].GetString());
        Assert.Equal("tooShort", errors.GetProperty("password")[0].GetString());
        Assert.Equal("invalid", errors.GetProperty("currency")[0].GetString());
        Assert.Equal(0L, await postgres.OwnerScalarAsync<long>(
            "SELECT count(*) FROM organizations.account_directory WHERE normalized_email = @e", ("e", email.ToUpperInvariant())));
    }

    [Fact]
    public async Task AC3_duplicate_email_any_case_rejected_no_second_org()
    {
        var email = AuthClient.NewEmail();
        using (var first = _app.CreateClient())
        {
            await first.SignUpOkAsync(email);
        }

        var secondOrg = $"İkinci {Guid.NewGuid():N}";
        // Türkçe klavye: "i" büyük harfte "İ" olur; yine aynı adres sayılır.
        foreach (var variant in new[] { email, "  " + email.ToUpperInvariant() + " ", AuthClient.TurkishUpper(email) })
        {
            using var client = _app.CreateClient();
            using var response = await client.SignUpAsync(variant, secondOrg);

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("email_taken", (await AuthClient.JsonAsync(response)).GetProperty("code").GetString());
            using var me = await client.GetAsync("/api/auth/me");
            Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
        }

        Assert.Equal(0L, await postgres.OwnerScalarAsync<long>(
            "SELECT count(*) FROM organizations.organizations WHERE name = @n", ("n", secondOrg)));
        Assert.Equal(1L, await postgres.OwnerScalarAsync<long>(
            "SELECT count(*) FROM organizations.users WHERE normalized_email = @e", ("e", email.ToUpperInvariant())));
    }
}
