using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using ScoreCard.SharedKernel;

namespace ScoreCard.Organizations.Accounts;

/// <summary>
/// Her oturumlu istekte kiracıyı çerezdeki kurum talebinden kurar (R12: kiracı yalnız oturumdan);
/// sonra Identity'nin güvenlik damgası denetimine devreder — o denetim kullanıcıyı kiracı
/// filtresi altında yükler. Talep yoksa ya da bozuksa oturum reddedilir.
/// </summary>
internal static class SessionTenant
{
    public static async Task ValidatePrincipalAsync(CookieValidatePrincipalContext context)
    {
        var claim = context.Principal?.FindFirst(SessionClaimsFactory.OrgIdClaim)?.Value;
        if (!Guid.TryParse(claim, out var orgId) || orgId == Guid.Empty)
        {
            context.RejectPrincipal();
            return;
        }

        context.HttpContext.RequestServices.GetRequiredService<TenantContext>().Set(orgId);
        await SecurityStampValidator.ValidatePrincipalAsync(context);
    }
}
