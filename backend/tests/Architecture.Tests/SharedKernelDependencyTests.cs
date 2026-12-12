using ArchUnitNET.Domain;
using ArchUnitNET.Domain.Dependencies;
using ArchUnitNET.Loader;
using ScoreCard.Organizations.Accounts;
using ScoreCard.Organizations.Persistence;
using ScoreCard.SharedKernel;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace ScoreCard.Architecture.Tests;

public class SharedKernelDependencyTests
{
    private static readonly System.Reflection.Assembly SharedKernelAssembly = typeof(AppVersion).Assembly;
    private static readonly System.Reflection.Assembly OrganizationsAssembly = typeof(OrganizationsDatabase).Assembly;

    // Proje derlemelerinin hepsi yüklenir; yeni modüller eklendikçe buraya da eklenir.
    private static readonly ArchUnitNET.Domain.Architecture ProjectArchitecture = new ArchLoader()
        .LoadAssemblies(SharedKernelAssembly, typeof(Program).Assembly, OrganizationsAssembly)
        .Build();

    [Fact]
    public void Y4_shared_kernel_depends_on_no_module()
    {
        // Boş kümeye karşı koşulsuz geçmesin: SharedKernel'de en az bir tip olmalı.
        Assert.NotEmpty(Types().That().ResideInAssembly(SharedKernelAssembly).GetObjects(ProjectArchitecture));

        // Y4 (docs/architecture.md): SharedKernel, ScoreCard'ın başka hiçbir parçasına bağımlı değildir.
        var otherProjectTypes = Types().That().ResideInNamespaceMatching(@"^ScoreCard\.(?!SharedKernel$|SharedKernel\.)");
        var rule = Types().That().ResideInAssembly(SharedKernelAssembly)
            .Should().NotDependOnAny(otherProjectTypes)
            .Because("Y4: SharedKernel hiçbir modüle bağımlı değildir");

        var violations = rule.Evaluate(ProjectArchitecture)
            .Where(r => !r.Passed)
            .Select(r => r.Description)
            .ToList();

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void Y4_module_domain_depends_on_neither_ef_core_nor_aspnet_core()
    {
        // Çerçeve tipleri mimari modele yüklenmez: kural, bağımlılığın hedef adına bakar
        // (boş kümeye karşı koşulsuz geçmesin).
        var domainTypes = ProjectArchitecture.Types
            .Where(t => System.Text.RegularExpressions.Regex.IsMatch(t.Namespace.FullName, @"^ScoreCard\.[A-Za-z]+\.Domain(\..*)?$"))
            .ToList();
        Assert.NotEmpty(domainTypes);

        var violations = domainTypes
            .SelectMany(t => t.Dependencies
                .Where(d => d.Target.FullName.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
                    || d.Target.FullName.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal))
                .Select(d => $"{t.FullName} → {d.Target.FullName}"))
            .Distinct()
            .ToList();

        Assert.True(violations.Count == 0, "Y4: domain çekirdeği EF Core'a / ASP.NET Core'a bağımlı: " + string.Join(", ", violations));
    }

    [Fact]
    public void Y5_only_account_directory_bypasses_tenant_filter()
    {
        // Y5 (docs/architecture.md, H1): kiracı filtresini aşan erişim yalnız AccountDirectory'de.
        // Derleyicinin ürettiği iç tipler (async durum makineleri, lambda sınıfları) sahibine sayılır.
        static bool IsOwnedBy(IType type, System.Type owner) =>
            type.FullName == owner.FullName || type.FullName.StartsWith(owner.FullName + "+", StringComparison.Ordinal);

        var projectTypes = ProjectArchitecture.Types.Where(t => t.FullName.StartsWith("ScoreCard.", StringComparison.Ordinal)).ToList();
        Assert.Contains(projectTypes, t => IsOwnedBy(t, typeof(AccountDirectory)));

        // 1) Kiracısız e-posta dizinine yalnız AccountDirectory (ve onu eşleyen DbContext) dokunur.
        var directoryUsers = projectTypes
            .Where(t => t.Dependencies.Any(d => d.Target.FullName == typeof(AccountDirectoryEntry).FullName))
            .Where(t => !IsOwnedBy(t, typeof(AccountDirectory)) && !IsOwnedBy(t, typeof(OrganizationsDbContext)) && !IsOwnedBy(t, typeof(AccountDirectoryEntry)))
            .Select(t => t.FullName)
            .ToList();

        // 2) IgnoreQueryFilters yalnız AccountDirectory'de çağrılabilir.
        var filterBypassers = projectTypes
            .Where(t => t.Dependencies.OfType<MethodCallDependency>().Any(d => d.TargetMember.Name.StartsWith("IgnoreQueryFilters", StringComparison.Ordinal)))
            .Where(t => !IsOwnedBy(t, typeof(AccountDirectory)))
            .Select(t => t.FullName)
            .ToList();
        Assert.True(
            directoryUsers.Count == 0 && filterBypassers.Count == 0,
            "Y5: e-posta dizinine dokunan başka tip: [" + string.Join(", ", directoryUsers) + "]; IgnoreQueryFilters çağıran başka tip: [" + string.Join(", ", filterBypassers) + "]");
    }
}
