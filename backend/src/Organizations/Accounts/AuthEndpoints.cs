using System.Security.Cryptography;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using ScoreCard.Organizations.Domain;
using ScoreCard.Organizations.Persistence;

namespace ScoreCard.Organizations.Accounts;

/// <summary>Kayıt, giriş, çıkış ve oturum (R1–R11). Anonim olanlar yalnız açıkça işaretlenenlerdir.</summary>
internal static partial class AuthEndpoints
{
    /// <summary>"Beni hatırla" ile oturum süresi (R9).</summary>
    public static readonly TimeSpan RememberMeLifetime = TimeSpan.FromDays(14);

    // Kayıtlı olmayan e-postada da parola özeti doğrulanır: yanıt süresi hesabın varlığını sızdırmaz.
    private static readonly Lazy<string> TimingDummyHash = new(() =>
        new PasswordHasher<User>().HashPassword(new User(), Convert.ToHexString(RandomNumberGenerator.GetBytes(16))));

    public static void Map(IEndpointRouteBuilder api)
    {
        var auth = api.MapGroup("/auth");
        auth.MapPost("/sign-up", SignUpAsync).AllowAnonymous().RequireRateLimiting(AuthRateLimits.SignUp);
        auth.MapPost("/sign-in", SignInAsync).AllowAnonymous().RequireRateLimiting(AuthRateLimits.SignIn);
        auth.MapPost("/sign-out", SignOutAsync);
        auth.MapGet("/me", MeAsync);
        auth.MapGet("/antiforgery", Antiforgery).AllowAnonymous();
    }

    internal static async Task<Results<Ok<SessionResponse>, ValidationProblem, ProblemHttpResult>> SignUpAsync(
        SignUpRequest request,
        HttpContext http,
        OrganizationsDbContext db,
        AccountDirectory directory,
        UserManager<User> users,
        SignInManager<User> signIn,
        TimeProvider time,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        if (http.User.Identity?.IsAuthenticated == true)
        {
            return Problem(StatusCodes.Status409Conflict, AuthProblemCodes.AlreadySignedIn);
        }

        var input = new SignUpInput(request.OrganizationName, request.FullName, request.Email, request.Password, request.Currency);
        var errors = SignUpRequestValidator.Validate(input);
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var email = request.Email!.Trim();
        var normalizedEmail = users.NormalizeEmail(email);
        var orgId = Guid.CreateVersion7();
        var user = new User
        {
            Id = Guid.CreateVersion7(),
            OrgId = orgId,
            UserName = null,
            Email = email,
            EmailConfirmed = false,
            FullName = request.FullName!.Trim(),
            Role = Role.Owner,
        };
        user.UserName = user.Id.ToString("N");

        directory.Reserve(normalizedEmail, user.Id, orgId);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Organizations.Add(Organization.Create(orgId, request.OrganizationName!.Trim(), request.Currency!, time.GetUtcNow()));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            EmailTaken(loggers.CreateLogger(LogCategory), email);
            return Problem(StatusCodes.Status409Conflict, AuthProblemCodes.EmailTaken);
        }

        var created = await users.CreateAsync(user, request.Password!);
        if (!created.Succeeded)
        {
            // Doğrulayıcı Identity kurallarının üst kümesidir; buraya düşmek bir yapılandırma hatasıdır.
            throw new InvalidOperationException("Identity kullanıcıyı reddetti: " + string.Join(",", created.Errors.Select(e => e.Code)));
        }

        await transaction.CommitAsync(cancellationToken);
        await signIn.SignInAsync(user, isPersistent: false);
        return TypedResults.Ok(new SessionResponse(user.Id, user.FullName, request.OrganizationName.Trim(), user.Role));
    }

    internal static async Task<Results<Ok<SessionResponse>, ProblemHttpResult>> SignInAsync(
        SignInRequest request,
        HttpContext http,
        OrganizationsDbContext db,
        AccountDirectory directory,
        UserManager<User> users,
        SignInManager<User> signIn,
        TimeProvider time,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        if (http.User.Identity?.IsAuthenticated == true)
        {
            return Problem(StatusCodes.Status409Conflict, AuthProblemCodes.AlreadySignedIn);
        }

        var logger = loggers.CreateLogger(LogCategory);
        var email = request.Email?.Trim() ?? string.Empty;
        var password = request.Password ?? string.Empty;
        var userId = email.Length == 0 ? null : await directory.EnterTenantOfAsync(users.NormalizeEmail(email), cancellationToken);
        var user = userId is { } id ? await users.FindByIdAsync(id.ToString()) : null;
        if (user is null)
        {
            users.PasswordHasher.VerifyHashedPassword(new User(), TimingDummyHash.Value, password);
            SignInFailed(logger, email);
            return Problem(StatusCodes.Status401Unauthorized, AuthProblemCodes.InvalidCredentials);
        }

        var result = await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (result.IsLockedOut)
        {
            LockedOut(logger, email);
            return Problem(StatusCodes.Status423Locked, AuthProblemCodes.LockedOut);
        }

        if (!result.Succeeded)
        {
            SignInFailed(logger, email);
            return Problem(StatusCodes.Status401Unauthorized, AuthProblemCodes.InvalidCredentials);
        }

        var properties = new AuthenticationProperties { IsPersistent = request.RememberMe };
        if (request.RememberMe)
        {
            properties.ExpiresUtc = time.GetUtcNow().Add(RememberMeLifetime);
        }

        await signIn.SignInAsync(user, properties);
        var organization = await db.Organizations.AsNoTracking().SingleAsync(cancellationToken);
        return TypedResults.Ok(new SessionResponse(user.Id, user.FullName, organization.Name, user.Role));
    }

    internal static async Task<NoContent> SignOutAsync(SignInManager<User> signIn)
    {
        await signIn.SignOutAsync();
        return TypedResults.NoContent();
    }

    internal static async Task<Results<Ok<SessionResponse>, UnauthorizedHttpResult>> MeAsync(
        HttpContext http, OrganizationsDbContext db, UserManager<User> users, CancellationToken cancellationToken)
    {
        var user = await users.GetUserAsync(http.User);
        var organization = await db.Organizations.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        if (user is null || organization is null)
        {
            return TypedResults.Unauthorized();
        }

        return TypedResults.Ok(new SessionResponse(user.Id, user.FullName, organization.Name, user.Role));
    }

    internal static Ok<AntiforgeryTokenResponse> Antiforgery(HttpContext http, IAntiforgery antiforgery) =>
        TypedResults.Ok(new AntiforgeryTokenResponse(antiforgery.GetAndStoreTokens(http).RequestToken!));

    internal static ProblemHttpResult Problem(int status, string code) =>
        TypedResults.Problem(statusCode: status, extensions: new Dictionary<string, object?>(StringComparer.Ordinal) { ["code"] = code });

    // Maske yalnız log yazılacaksa hesaplanır (R14: loglarda e-posta maskeli).
    private static void SignInFailed(ILogger logger, string email)
    {
        if (logger.IsEnabled(LogLevel.Warning))
        {
            LogSignInFailed(logger, MaskedEmail.Mask(email));
        }
    }

    private static void LockedOut(ILogger logger, string email)
    {
        if (logger.IsEnabled(LogLevel.Warning))
        {
            LogLockedOut(logger, MaskedEmail.Mask(email));
        }
    }

    private static void EmailTaken(ILogger logger, string email)
    {
        if (logger.IsEnabled(LogLevel.Warning))
        {
            LogEmailTaken(logger, MaskedEmail.Mask(email));
        }
    }

    private const string LogCategory = "ScoreCard.Organizations.Auth";

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sign-in failed for {MaskedEmail}")]
    private static partial void LogSignInFailed(ILogger logger, string maskedEmail);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sign-in refused, account locked: {MaskedEmail}")]
    private static partial void LogLockedOut(ILogger logger, string maskedEmail);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sign-up refused, email already registered: {MaskedEmail}")]
    private static partial void LogEmailTaken(ILogger logger, string maskedEmail);
}
