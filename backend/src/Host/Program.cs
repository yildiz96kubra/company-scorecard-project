using System.Text.Json.Serialization;
using Npgsql;
using ScoreCard.Host.Health;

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

var app = builder.Build();

// Beklenmeyen hata: genel ProblemDetails, iç ayrıntı yok (docs/conventions.md H-2).
app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapOpenApi();
app.MapHealthEndpoints();

await app.RunAsync();

/// <summary>Entegrasyon testlerindeki WebApplicationFactory için.</summary>
public partial class Program;
