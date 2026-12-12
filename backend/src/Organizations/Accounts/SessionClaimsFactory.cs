using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using ScoreCard.Organizations.Domain;

namespace ScoreCard.Organizations.Accounts;

/// <summary>Oturum çerezine kurum ve rol taleplerini ekler; kiracı yalnız buradan okunur (H1).</summary>
internal sealed class SessionClaimsFactory(UserManager<User> users, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<User>(users, options)
{
    public const string OrgIdClaim = "org_id";

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(User user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(OrgIdClaim, user.OrgId.ToString("D", CultureInfo.InvariantCulture)));
        identity.AddClaim(new Claim(ClaimTypes.Role, Roles.ToCode(user.Role)));
        return identity;
    }
}
