using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using ScoreCard.SharedKernel;

namespace ScoreCard.Organizations.Persistence;

/// <summary>Yalnız <c>dotnet ef migrations</c> için; bağlantı açmaz.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<OrganizationsDbContext>
{
    public OrganizationsDbContext CreateDbContext(string[] args) =>
        new(OrganizationsDatabase.Configure(new DbContextOptionsBuilder<OrganizationsDbContext>(), null).Options, new TenantContext());
}
