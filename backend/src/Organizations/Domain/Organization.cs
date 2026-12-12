namespace ScoreCard.Organizations.Domain;

/// <summary>Kurum (kiracı). Mali yıl başı Ocak, saat dilimi Europe/Istanbul (R2).</summary>
internal sealed class Organization
{
    public const string DefaultTimeZone = "Europe/Istanbul";
    public const int DefaultFiscalYearStartMonth = 1;

    private Organization()
    {
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Currency { get; private set; } = Domain.Currency.Default;

    public int FiscalYearStartMonth { get; private set; } = DefaultFiscalYearStartMonth;

    public string TimeZone { get; private set; } = DefaultTimeZone;

    public DateTimeOffset CreatedAt { get; private set; }

    public static Organization Create(Guid id, string name, string currency, DateTimeOffset now)
    {
        if (!Domain.Currency.All.Contains(currency))
        {
            throw new ArgumentOutOfRangeException(nameof(currency));
        }

        return new Organization
        {
            Id = id,
            Name = name,
            Currency = currency,
            CreatedAt = now.ToUniversalTime(),
        };
    }
}
