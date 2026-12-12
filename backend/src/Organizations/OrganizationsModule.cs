using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using ScoreCard.Organizations.Accounts;
using ScoreCard.Organizations.Domain;
using ScoreCard.Organizations.Persistence;
using ScoreCard.SharedKernel;

namespace ScoreCard.Organizations;

/// <summary>Organizations modülünün Host'a açılan tek yüzü: servisler ve uç noktalar.</summary>
public static class OrganizationsModule
{
    public const string SessionCookieName = "__Host-scorecard";

    /// <summary>Hareketsizlik süresi (R9); her kullanımda yenilenir.</summary>
    public static readonly TimeSpan SessionIdleTimeout = TimeSpan.FromHours(12);

    public static IServiceCollection AddOrganizations(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<TenantContext>();
        services.AddScoped<TenantConnectionInterceptor>();
        services.AddScoped<AccountDirectory>();
        services.AddDbContext<OrganizationsDbContext>((sp, options) =>
        {
            OrganizationsDatabase.Configure((DbContextOptionsBuilder<OrganizationsDbContext>)options, sp.GetService<NpgsqlDataSource>());
            options.AddInterceptors(sp.GetRequiredService<TenantConnectionInterceptor>());
        });

        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.AddIdentityCore<User>(o =>
            {
                // R3: en az 12 karakter, bileşim kuralı yok (üst sınır doğrulayıcıda).
                o.Password.RequiredLength = SignUpRequestValidator.PasswordMinLength;
                o.Password.RequireDigit = false;
                o.Password.RequireLowercase = false;
                o.Password.RequireUppercase = false;
                o.Password.RequireNonAlphanumeric = false;
                o.Password.RequiredUniqueChars = 1;

                // R7: 5 hatalı denemede 15 dakika kilit.
                o.Lockout.AllowedForNewUsers = true;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

                // E-posta tekilliği kiracısız dizinde (R4); doğrulama sonraki spec (R5, B-10).
                o.User.RequireUniqueEmail = false;
                o.SignIn.RequireConfirmedEmail = false;
                o.SignIn.RequireConfirmedAccount = false;
            })
            .AddSignInManager()
            .AddEntityFrameworkStores<OrganizationsDbContext>()
            .AddClaimsPrincipalFactory<SessionClaimsFactory>();

        // R4: Türkçe "İ" de "I" ile eşleşir (T5); Identity varsayılan normalizer yerine.
        services.Replace(ServiceDescriptor.Scoped<ILookupNormalizer, EmailLookupNormalizer>());

        services.ConfigureApplicationCookie(o =>
        {
            o.Cookie.Name = SessionCookieName;
            o.Cookie.HttpOnly = true;
            o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            o.Cookie.SameSite = SameSiteMode.Lax;
            o.Cookie.Path = "/";
            o.ExpireTimeSpan = SessionIdleTimeout;
            o.SlidingExpiration = true;
            o.Events = new CookieAuthenticationEvents
            {
                OnValidatePrincipal = SessionTenant.ValidatePrincipalAsync,

                // Sunucu sayfası yok: yönlendirme yerine durum kodu (varsayılan ret, R10).
                OnRedirectToLogin = ctx =>
                {
                    ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                },
                OnRedirectToAccessDenied = ctx =>
                {
                    ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                },
            };
        });

        return services;
    }

    public static IEndpointRouteBuilder MapOrganizationsEndpoints(this IEndpointRouteBuilder api)
    {
        AuthEndpoints.Map(api);
        UserEndpoints.Map(api);
        return api;
    }
}
