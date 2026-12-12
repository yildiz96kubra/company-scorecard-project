using System.Text.Json.Serialization;

namespace ScoreCard.Organizations.Domain;

/// <summary>Dört rol (R13, docs/security.md yetki matrisi). Her kullanıcının tam bir rolü vardır.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<Role>))]
public enum Role
{
    [JsonStringEnumMemberName("owner")]
    Owner,

    [JsonStringEnumMemberName("sales")]
    Sales,

    [JsonStringEnumMemberName("finance")]
    Finance,

    [JsonStringEnumMemberName("viewer")]
    Viewer,
}

internal static class Roles
{
    /// <summary>Veritabanındaki değer; CHECK kısıtı aynı listeyi taşır.</summary>
    public static string ToCode(Role role) => role switch
    {
        Role.Owner => "owner",
        Role.Sales => "sales",
        Role.Finance => "finance",
        Role.Viewer => "viewer",
        _ => throw new ArgumentOutOfRangeException(nameof(role)),
    };

    public static Role FromCode(string code) => code switch
    {
        "owner" => Role.Owner,
        "sales" => Role.Sales,
        "finance" => Role.Finance,
        "viewer" => Role.Viewer,
        _ => throw new ArgumentOutOfRangeException(nameof(code)),
    };

    public static IReadOnlyList<Role> All { get; } = Enum.GetValues<Role>();
}
