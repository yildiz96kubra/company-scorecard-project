namespace ScoreCard.Host.Security;

/// <summary>R8: istemci (IP) başına deneme sınırı. Varsayılanlar spec'in sayılarıdır; testler kısaltır.</summary>
internal sealed record RateLimitSettings(int PermitLimit, int WindowSeconds)
{
    public static RateLimitSettings Read(IConfiguration configuration, string name, RateLimitSettings defaults)
    {
        var section = configuration.GetSection($"RateLimits:{name}");
        return new RateLimitSettings(
            section.GetValue("PermitLimit", defaults.PermitLimit),
            section.GetValue("WindowSeconds", defaults.WindowSeconds));
    }
}
