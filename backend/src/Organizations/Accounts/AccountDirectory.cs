using Microsoft.EntityFrameworkCore;
using ScoreCard.Organizations.Persistence;
using ScoreCard.SharedKernel;

namespace ScoreCard.Organizations.Accounts;

/// <summary>
/// Y5'in adlandırdığı TEK sistem bileşeni (docs/architecture.md): kiracı filtresinin dışında,
/// kiracısız e-posta dizinini okur ve yazar. Girişte e-postadan kurumu bulup isteğin kiracısını
/// kurar; kayıtta e-posta tekilliğini sağlar (R4). Başka hiçbir tip dizine dokunmaz (mimari test).
/// </summary>
internal sealed class AccountDirectory(OrganizationsDbContext db, TenantContext tenant)
{
    /// <summary>
    /// E-postanın kullanıcısını bulur ve isteğin kiracısını onun kurumuna kurar. Bulunamazsa
    /// <c>null</c>; kiracı kurulmaz.
    /// </summary>
    public async Task<Guid?> EnterTenantOfAsync(string normalizedEmail, CancellationToken cancellationToken)
    {
        // Tablo uygulama rolüne kapalı (AC-13); tek e-postalık okuma fonksiyonu (RowLevelSecurity.DirectoryLookupUp).
        var entry = await db.AccountDirectory
            .FromSql($"SELECT normalized_email, user_id, org_id FROM organizations.find_account({normalizedEmail})")
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
        if (entry is null)
        {
            return null;
        }

        tenant.Set(entry.OrgId);
        return entry.UserId;
    }

    /// <summary>Kayıt: yeni kurumu isteğin kiracısı yapar ve e-postayı ona ayırır (aynı transaction).</summary>
    public void Reserve(string normalizedEmail, Guid userId, Guid orgId)
    {
        tenant.Set(orgId);
        db.AccountDirectory.Add(new AccountDirectoryEntry { NormalizedEmail = normalizedEmail, UserId = userId, OrgId = orgId });
    }
}
