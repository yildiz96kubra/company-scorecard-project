using ScoreCard.SharedKernel;

namespace ScoreCard.Host.Tests;

public class AppVersionTests
{
    [Fact]
    public void R12_assembly_version_equals_VERSION_file()
    {
        var expected = File.ReadAllText(FindVersionFile()).Trim();

        Assert.Equal(expected, AppVersion.Current);
    }

    private static string FindVersionFile()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "VERSION");
            if (File.Exists(candidate) && File.Exists(Path.Combine(dir.FullName, "global.json")))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException("VERSION dosyası depo kökünde bulunamadı.");
    }
}
