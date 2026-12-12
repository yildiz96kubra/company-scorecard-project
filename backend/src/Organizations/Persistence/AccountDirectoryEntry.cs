namespace ScoreCard.Organizations.Persistence;

/// <summary>
/// Kiracısız e-posta dizini: normalize e-posta → kullanıcı ve kurum. Girişte kiracı bilinmeden
/// kullanıcıyı bulmanın ve e-posta tekilliğinin (R4) tek yolu. Yalnız AccountDirectory kullanır (Y5).
/// </summary>
internal sealed class AccountDirectoryEntry
{
    public required string NormalizedEmail { get; init; }

    public required Guid UserId { get; init; }

    public required Guid OrgId { get; init; }
}
