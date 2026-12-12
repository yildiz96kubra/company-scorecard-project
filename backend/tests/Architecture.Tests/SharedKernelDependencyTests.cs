using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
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
        var domain = Types().That().ResideInNamespaceMatching(@"^ScoreCard.[A-Za-z]+.Domain(..*)?$");
        Assert.NotEmpty(domain.GetObjects(ProjectArchitecture));

        var frameworks = Types().That().ResideInNamespaceMatching(@"^Microsoft.(EntityFrameworkCore|AspNetCore)(..*)?$");
        var rule = domain.Should().NotDependOnAny(frameworks)
            .Because("Y4: modüllerin domain çekirdeği EF Core'a ve ASP.NET Core'a bağımlı değildir");

        AssertHolds(rule);
    }

    private static void AssertHolds(ArchUnitNET.Fluent.Syntax.Elements.Types.TypesShouldConjunctionWithDescription rule)
    {
        var violations = rule.Evaluate(ProjectArchitecture)
            .Where(r => !r.Passed)
            .Select(r => r.Description)
            .ToList();

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }
}
