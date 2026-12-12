using System.Text.RegularExpressions;

namespace ScoreCard.Organizations.Domain;

/// <summary>Kayıt alanları (R3). Saf: yalnız girdi alır, hata kodları döndürür.</summary>
internal sealed record SignUpInput(string? OrganizationName, string? FullName, string? Email, string? Password, string? Currency);

internal static partial class SignUpRequestValidator
{
    public const int NameMaxLength = 100;
    public const int EmailMaxLength = 254;
    public const int PasswordMinLength = 12;
    public const int PasswordMaxLength = 128;

    public static class Codes
    {
        public const string Required = "required";
        public const string TooLong = "tooLong";
        public const string TooShort = "tooShort";
        public const string Invalid = "invalid";
    }

    /// <summary>Alan adı → hata kodları. Boşsa girdi geçerlidir.</summary>
    public static Dictionary<string, string[]> Validate(SignUpInput input)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        Name("organizationName", input.OrganizationName, errors);
        Name("fullName", input.FullName, errors);

        var email = input.Email?.Trim() ?? string.Empty;
        if (email.Length == 0)
        {
            errors["email"] = [Codes.Required];
        }
        else if (email.Length > EmailMaxLength || !EmailPattern().IsMatch(email))
        {
            errors["email"] = [Codes.Invalid];
        }

        var password = input.Password ?? string.Empty;
        if (password.Length == 0)
        {
            errors["password"] = [Codes.Required];
        }
        else if (password.Length < PasswordMinLength)
        {
            errors["password"] = [Codes.TooShort];
        }
        else if (password.Length > PasswordMaxLength)
        {
            errors["password"] = [Codes.TooLong];
        }

        if (input.Currency is null || !Currency.All.Contains(input.Currency))
        {
            errors["currency"] = [Codes.Invalid];
        }

        return errors;
    }

    private static void Name(string field, string? value, Dictionary<string, string[]> errors)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            errors[field] = [Codes.Required];
        }
        else if (trimmed.Length > NameMaxLength)
        {
            errors[field] = [Codes.TooLong];
        }
    }

    // Önyüzdeki validateSignUp.ts ile aynı desen.
    [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$", RegexOptions.CultureInvariant)]
    private static partial Regex EmailPattern();
}
