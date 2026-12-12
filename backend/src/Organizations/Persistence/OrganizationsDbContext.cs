using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ScoreCard.Organizations.Accounts;
using ScoreCard.Organizations.Domain;
using ScoreCard.SharedKernel;

namespace ScoreCard.Organizations.Persistence;

/// <summary>
/// Organizations modülünün veritabanı. Kiracı tabloları iki katmanla korunur (H1): EF global
/// filtresi (katman 1) ve PostgreSQL RLS (katman 2, migration). Filtre değeri isteğin kiracısıdır;
/// kiracı yoksa hiçbir satır gelmez.
/// </summary>
internal sealed class OrganizationsDbContext(DbContextOptions<OrganizationsDbContext> options, TenantContext tenant)
    : IdentityUserContext<User, Guid>(options)
{
    public const string Schema = "organizations";

    public DbSet<Organization> Organizations => Set<Organization>();

    public DbSet<AccountDirectoryEntry> AccountDirectory => Set<AccountDirectoryEntry>();

    private Guid? CurrentOrgId => tenant.OrgId;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(Schema);

        builder.Entity<Organization>(e =>
        {
            e.ToTable("organizations", t => t.HasCheckConstraint("ck_organizations_currency", "currency IN ('TRY', 'USD', 'EUR')"));
            e.Property(o => o.Name).HasMaxLength(SignUpRequestValidator.NameMaxLength);
            e.Property(o => o.Currency).HasMaxLength(3).IsFixedLength();
            e.Property(o => o.TimeZone).HasMaxLength(64);
            e.HasQueryFilter(o => o.Id == CurrentOrgId);
        });

        builder.Entity<User>(e =>
        {
            e.ToTable("users", t => t.HasCheckConstraint("ck_users_role", "role IN ('owner', 'sales', 'finance', 'viewer')"));
            e.Property(u => u.FullName).HasMaxLength(SignUpRequestValidator.NameMaxLength);
            e.Property(u => u.Role).HasMaxLength(16).HasConversion(r => Roles.ToCode(r), c => Roles.FromCode(c));
            e.HasOne<Organization>().WithMany().HasForeignKey(u => u.OrgId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(u => u.OrgId);
            e.HasQueryFilter(u => u.OrgId == CurrentOrgId);
        });

        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");

        builder.Entity<AccountDirectoryEntry>(e =>
        {
            e.ToTable("account_directory");
            e.HasKey(x => x.NormalizedEmail);
            e.Property(x => x.NormalizedEmail).HasMaxLength(256);
            e.HasIndex(x => x.UserId).IsUnique();
        });
    }
}
