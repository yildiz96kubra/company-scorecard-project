namespace ScoreCard.Organizations.Domain;

/// <summary>Kurum para birimleri (R1). Kayıttan sonra değişmez (R2, K12).</summary>
internal static class Currency
{
    public static IReadOnlyList<string> All { get; } = ["TRY", "USD", "EUR"];

    public const string Default = "TRY";
}
