using ScoreCard.Organizations.Domain;

namespace ScoreCard.Organizations.Tests;

public class RoleTests
{
    [Fact]
    public void AC14_exactly_four_roles()
    {
        Assert.Equal([Role.Owner, Role.Sales, Role.Finance, Role.Viewer], Roles.All);
        Assert.Equal(["owner", "sales", "finance", "viewer"], Roles.All.Select(Roles.ToCode));
        Assert.All(Roles.All, r => Assert.Equal(r, Roles.FromCode(Roles.ToCode(r))));
    }

    [Fact]
    public void AC14_unknown_role_code_is_rejected() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Roles.FromCode("admin"));
}
