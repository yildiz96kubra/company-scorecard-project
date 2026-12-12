using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using ScoreCard.SharedKernel;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace ScoreCard.Architecture.Tests;

public class SharedKernelDependencyTests
{
    private static readonly System.Reflection.Assembly SharedKernelAssembly = typeof(AppVersion).Assembly;

    // Proje derlemelerinin hepsi yüklenir; yeni modüller eklendikçe buraya da eklenir.
    private static readonly ArchUnitNET.Domain.Architecture ProjectArchitecture = new ArchLoader()
        .LoadAssemblies(SharedKernelAssembly, typeof(Program).Assembly)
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
}
