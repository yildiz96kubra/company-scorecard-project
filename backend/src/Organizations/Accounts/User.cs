using Microsoft.AspNetCore.Identity;
using ScoreCard.Organizations.Domain;

namespace ScoreCard.Organizations.Accounts;

/// <summary>
/// Kullanıcı: Identity hesabı + kurumu ve rolü. Identity'ye bağlı olduğu için Domain'de değil (Y4).
/// E-posta doğrulanmamış başlar (R5); kullanıcı adı e-posta değil, kullanıcı kimliğidir.
/// </summary>
internal sealed class User : IdentityUser<Guid>
{
    public Guid OrgId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public Role Role { get; set; } = Role.Owner;
}
