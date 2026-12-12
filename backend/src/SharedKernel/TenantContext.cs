namespace ScoreCard.SharedKernel;

/// <summary>
/// İsteğin kiracısı (H1, docs/security.md). Yalnız oturumdan — ya da girişte, Y5'in adlandırdığı
/// tek sistem bileşeninden — kurulur; adres, sorgu dizesi veya istek gövdesinden asla gelmez.
/// Bir istek içinde bir kez kurulur; başka bir kuruma geçmek hata verir.
/// </summary>
public sealed class TenantContext
{
    /// <summary>Kiracı kurulmamışsa <c>null</c>: kiracı tablolarından hiçbir satır gelmez.</summary>
    public Guid? OrgId { get; private set; }

    public void Set(Guid orgId)
    {
        if (orgId == Guid.Empty)
        {
            throw new ArgumentException("Kurum kimliği boş olamaz.", nameof(orgId));
        }

        if (OrgId is { } current && current != orgId)
        {
            throw new InvalidOperationException("Bir istek içinde kiracı değiştirilemez.");
        }

        OrgId = orgId;
    }
}
