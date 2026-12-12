namespace ScoreCard.Organizations.Accounts;

/// <summary>Loglar için e-posta maskesi (R14, docs/security.md): "ayse@demir.com.tr" → "a***@d***.tr".</summary>
internal static class MaskedEmail
{
    public static string Mask(string? email)
    {
        var value = email?.Trim() ?? string.Empty;
        var at = value.LastIndexOf('@');
        if (at <= 0 || at == value.Length - 1)
        {
            return "***";
        }

        var domain = value[(at + 1)..];
        var dot = domain.LastIndexOf('.');
        var tld = dot > 0 && dot < domain.Length - 1 ? domain[dot..] : string.Empty;
        return $"{value[0]}***@{domain[0]}***{tld}";
    }
}
