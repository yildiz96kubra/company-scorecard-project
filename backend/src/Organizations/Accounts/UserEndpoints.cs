using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using ScoreCard.Organizations.Persistence;

namespace ScoreCard.Organizations.Accounts;

/// <summary>
/// Kendi kurumundan bir kullanıcı (R12). Başka kurumun kullanıcısı kiracı filtresi altında yoktur:
/// 404, varlığı sızmaz. Kurum yalnız oturumdan gelir; adres veya sorgu dizesi onu değiştiremez.
/// </summary>
internal static class UserEndpoints
{
    public static void Map(IEndpointRouteBuilder api) => api.MapGet("/users/{id:guid}", GetAsync);

    internal static async Task<Results<Ok<UserResponse>, NotFound>> GetAsync(Guid id, OrganizationsDbContext db, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new UserResponse(u.Id, u.FullName, u.Role))
            .SingleOrDefaultAsync(cancellationToken);
        return user is null ? TypedResults.NotFound() : TypedResults.Ok(user);
    }
}
