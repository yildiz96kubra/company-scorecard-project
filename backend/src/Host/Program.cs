using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Npgsql;
using ScoreCard.Host.Health;
using ScoreCard.Host.Security;
using ScoreCard.Organizations;
using ScoreCard.Organizations.Accounts;
using ScoreCard.Organizations.Persistence;

// Şema kurulumu ayrı bir komut: tablo sahibi bağlantısıyla (plan 0002, Risk 3; README).
if (args is ["migrate", ..])
{
    var migrationConfiguration = new ConfigurationBuilder()
        .AddEnvironmentVariables()
        .AddUserSecrets(typeof(Program).Assembly, optional: true)
        .AddCommandLine(args[1..])
        .Build();
    var owner = migrationConfiguration.GetConnectionString("ScoreCardMigrations")
        ?? throw new InvalidOperationException("ConnectionStrings:ScoreCardMigrations tanımlı değil.");
    await OrganizationsDatabase.MigrateAsync(owner);
    return;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);
builder.Services.AddOpenApi();

// Bağlantı dizesi yalnız ortamdan / user-secrets'tan gelir (docs/security.md, Secrets).
var connectionString = builder.Configuration.GetConnectionString("ScoreCard");
if (!string.IsNullOrWhiteSpace(connectionString))
{
    var csb = new NpgsqlConnectionStringBuilder(connectionString)
    {
        Timeout = (int)DatabaseProbe.Timeout.TotalSeconds,
    };
    builder.Services.AddSingleton(NpgsqlDataSource.Create(csb.ConnectionString));
}

builder.Services.AddSingleton(sp => new DatabaseProbe(
    sp.GetService<NpgsqlDataSource>(),
    sp.GetRequiredService<ILogger<DatabaseProbe>>()));

builder.Services.AddOrganizations();

// Varsayılan ret (H2): anonim erişim yalnız açıkça işaretlenen uç noktalarda.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddAntiforgery(o =>
{
    o.HeaderName = AntiforgeryFilter.HeaderName;
    o.Cookie.Name = "__Host-scorecard-af";
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Cookie.Path = "/";
});

var signInLimit = RateLimitSettings.Read(builder.Configuration, "SignIn", new RateLimitSettings(10, 60));
var signUpLimit = RateLimitSettings.Read(builder.Configuration, "SignUp", new RateLimitSettings(5, 3600));
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.OnRejected = async (context, cancellationToken) =>
    {
        var problem = TypedResults.Problem(
            statusCode: StatusCodes.Status429TooManyRequests,
            extensions: new Dictionary<string, object?>(StringComparer.Ordinal) { ["code"] = AuthProblemCodes.TooManyAttempts });
        await problem.ExecuteAsync(context.HttpContext);
    };
    o.AddPolicy(AuthRateLimits.SignIn, http => PerClient(http, signInLimit));
    o.AddPolicy(AuthRateLimits.SignUp, http => PerClient(http, signUpLimit));
});

var app = builder.Build();

// Beklenmeyen hata: genel ProblemDetails, iç ayrıntı yok (docs/conventions.md H-2).
app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapOpenApi();

var api = app.MapGroup("/api").AddEndpointFilter<AntiforgeryFilter>();
api.MapHealthEndpoints();
api.MapOrganizationsEndpoints();

await app.RunAsync();

// IP başına sabit pencere (R8). Vekil sunucu arkasında gerçek IP için ForwardedHeaders: B-6.
static RateLimitPartition<string> PerClient(HttpContext http, RateLimitSettings settings) =>
    RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = settings.PermitLimit,
            Window = TimeSpan.FromSeconds(settings.WindowSeconds),
            QueueLimit = 0,
        });

/// <summary>Entegrasyon testlerindeki WebApplicationFactory için.</summary>
public partial class Program;
