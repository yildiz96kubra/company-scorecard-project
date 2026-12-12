using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ScoreCard.Integration.Tests;

/// <summary>Uygulamayı gerçek PostgreSQL'e (uygulama rolüyle) bağlayan test sunucusu.</summary>
internal sealed class TestApp : IAsyncDisposable
{
    private readonly WebApplicationFactory<Program> _factory;

    public TestApp(
        string connectionString,
        TimeProvider? time = null,
        LogSink? logs = null,
        (int Permits, int WindowSeconds)? signInLimit = null,
        (int Permits, int WindowSeconds)? signUpLimit = null)
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:ScoreCard", connectionString);

            // Sınır testleri dışında deneme sınırı testleri birbirine karıştırmasın.
            var signIn = signInLimit ?? (100_000, 60);
            var signUp = signUpLimit ?? (100_000, 60);
            builder.UseSetting("RateLimits:SignIn:PermitLimit", signIn.Permits.ToString(System.Globalization.CultureInfo.InvariantCulture));
            builder.UseSetting("RateLimits:SignIn:WindowSeconds", signIn.WindowSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
            builder.UseSetting("RateLimits:SignUp:PermitLimit", signUp.Permits.ToString(System.Globalization.CultureInfo.InvariantCulture));
            builder.UseSetting("RateLimits:SignUp:WindowSeconds", signUp.WindowSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture));

            if (logs is not null)
            {
                builder.ConfigureLogging(l => l.AddProvider(logs).SetMinimumLevel(LogLevel.Trace));
            }

            builder.ConfigureTestServices(services =>
            {
                if (time is not null)
                {
                    services.AddSingleton(time);
                }
            });
        });
    }

    public IServiceProvider Services => _factory.Services;

    public AuthClient CreateClient() =>
        new(_factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            // Oturum çerezi Secure: istemci https üzerinden konuşur.
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = true,
            AllowAutoRedirect = false,
        }));

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();
}

/// <summary>Antiforgery başlığını her güvensiz istekte taze belirteçle ekleyen istemci.</summary>
internal sealed class AuthClient(HttpClient http) : IDisposable
{
    public const string Password = "dogru-parola-uzun";

    public HttpClient Http { get; } = http;

    public static string NewEmail() => $"kisi.{Guid.NewGuid():N}@ornek.com.tr";

    /// <summary>
    /// Türkçe büyük harf: "i" → "İ" (U+0130). Kültür verisine (ICU) bağlı kalmadan elle; adreste
    /// "i" olduğu için sonuç her zaman "İ" içerir.
    /// </summary>
    public static string TurkishUpper(string value) => value.Replace('i', 'İ').ToUpperInvariant();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async Task<string> AntiforgeryTokenAsync()
    {
        using var response = await Http.GetAsync(new Uri("/api/auth/antiforgery", UriKind.Relative), Ct);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        return body.GetProperty("token").GetString()!;
    }

    public async Task<HttpResponseMessage> PostAsync(string path, object? body, bool withAntiforgery = true)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(path, UriKind.Relative))
        {
            Content = JsonContent.Create(body ?? new { }),
        };
        if (withAntiforgery)
        {
            request.Headers.Add("X-XSRF-TOKEN", await AntiforgeryTokenAsync());
        }

        return await Http.SendAsync(request, Ct);
    }

    public Task<HttpResponseMessage> SignUpAsync(string email, string organizationName = "Demir Mühendislik", string fullName = "Ayşe Demir", string password = Password, string currency = "TRY") =>
        PostAsync("/api/auth/sign-up", new { organizationName, fullName, email, password, currency });

    public Task<HttpResponseMessage> SignInAsync(string email, string password = Password, bool rememberMe = false) =>
        PostAsync("/api/auth/sign-in", new { email, password, rememberMe });

    public async Task<JsonElement> SignUpOkAsync(string email, string organizationName = "Demir Mühendislik", string fullName = "Ayşe Demir")
    {
        using var response = await SignUpAsync(email, organizationName, fullName);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }

    public Task<HttpResponseMessage> GetAsync(string path) => Http.GetAsync(new Uri(path, UriKind.Relative), Ct);

    public void Dispose() => Http.Dispose();

    public static async Task<JsonElement> JsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(Ct);

    /// <summary>ProblemDetails gövdesi, isteğe özgü <c>traceId</c> çıkarılmış hâliyle.</summary>
    public static async Task<string> ProblemWithoutTraceAsync(HttpResponseMessage response)
    {
        var body = await JsonAsync(response);
        return JsonSerializer.Serialize(body.EnumerateObject()
            .Where(p => p.Name != "traceId")
            .ToDictionary(p => p.Name, p => p.Value.GetRawText(), StringComparer.Ordinal));
    }
}

/// <summary>Elle ilerletilen saat (oturum süresi testleri).</summary>
internal sealed class ManualTimeProvider(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _now = start;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan by) => _now = _now.Add(by);
}

/// <summary>Uygulamanın yazdığı her log satırını (biçimlenmiş mesaj + istisna) toplar.</summary>
internal sealed class LogSink : ILoggerProvider
{
    private readonly ConcurrentQueue<string> _lines = new();

    public IReadOnlyCollection<string> Lines => _lines;

    public ILogger CreateLogger(string categoryName) => new Logger(categoryName, _lines);

    public void Dispose()
    {
    }

    private sealed class Logger(string category, ConcurrentQueue<string> lines) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var values = state is IEnumerable<KeyValuePair<string, object?>> pairs
                ? string.Join(" ", pairs.Select(p => $"{p.Key}={p.Value}"))
                : string.Empty;
            lines.Enqueue($"{category} {formatter(state, exception)} {values} {exception}");
        }
    }
}
