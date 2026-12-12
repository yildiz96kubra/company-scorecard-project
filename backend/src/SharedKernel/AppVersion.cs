using System.Reflection;

namespace ScoreCard.SharedKernel;

/// <summary>
/// Uygulamanın tek sürüm numarası (spec 0001 R12). Kaynak: depo kökündeki VERSION dosyası,
/// derleme sırasında <c>Directory.Build.props</c> ile derleme sürümüne yazılır.
/// </summary>
public static class AppVersion
{
    public static string Current { get; } = Read();

    private static string Read()
    {
        var informational = typeof(AppVersion).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? "0.0.0";

        // "0.1.0+<commit>" biçimindeki kaynak denetimi ekini at.
        var plus = informational.IndexOf('+', StringComparison.Ordinal);
        return plus >= 0 ? informational[..plus] : informational;
    }
}
