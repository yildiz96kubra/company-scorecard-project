using ScoreCard.Organizations.Domain;

namespace ScoreCard.Organizations.Accounts;

/// <summary>Kayıt isteği (R1). Alanlar sunucuda doğrulanır (R3).</summary>
public sealed record SignUpRequest(string? OrganizationName, string? FullName, string? Email, string? Password, string? Currency);

/// <summary>Giriş isteği (R6, R9).</summary>
public sealed record SignInRequest(string? Email, string? Password, bool RememberMe);

/// <summary>Oturumdaki kullanıcı (R11): başlık çubuğunun gösterdikleri.</summary>
public sealed record SessionResponse(Guid UserId, string FullName, string OrganizationName, Role Role);

/// <summary>Kendi kurumundan bir kullanıcı (R12).</summary>
public sealed record UserResponse(Guid Id, string FullName, Role Role);

/// <summary>Güvensiz isteklerde <c>X-XSRF-TOKEN</c> başlığına konacak değer.</summary>
public sealed record AntiforgeryTokenResponse(string Token);

/// <summary>ProblemDetails <c>code</c> uzantısının değerleri; önyüz mesajı buna göre seçer.</summary>
public static class AuthProblemCodes
{
    public const string InvalidCredentials = "invalid_credentials";
    public const string LockedOut = "locked_out";
    public const string EmailTaken = "email_taken";
    public const string TooManyAttempts = "too_many_attempts";
    public const string Antiforgery = "antiforgery";
    public const string AlreadySignedIn = "already_signed_in";
}

/// <summary>Deneme sınırı politikalarının adları (R8); sınırları Host yapılandırır.</summary>
public static class AuthRateLimits
{
    public const string SignIn = "sign-in";
    public const string SignUp = "sign-up";
}
