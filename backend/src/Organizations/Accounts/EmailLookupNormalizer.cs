using Microsoft.AspNetCore.Identity;

namespace ScoreCard.Organizations.Accounts;

/// <summary>
/// E-posta ve kullanıcı adı normalizasyonu (R4: büyük/küçük harf farkı yok). Identity varsayılanı
/// (<see cref="UpperInvariantLookupNormalizer"/>) gibi Unicode NFC + değişmez büyük harf; ek olarak
/// Türkçe noktalı büyük "İ" (U+0130) "I" olur. Değişmez büyük harf "İ"yi olduğu gibi bırakır, yani
/// Türkçe klavyede büyük harfle yazılan "İnfo@…" adresi "info@…" ile eşleşmezdi (T5).
/// </summary>
internal sealed class EmailLookupNormalizer : ILookupNormalizer
{
    private const char DottedCapitalI = 'İ';

    public string? NormalizeEmail(string? email) => NormalizeName(email);

    public string? NormalizeName(string? name) =>
        name?.Normalize().ToUpperInvariant().Replace(DottedCapitalI, 'I');
}
