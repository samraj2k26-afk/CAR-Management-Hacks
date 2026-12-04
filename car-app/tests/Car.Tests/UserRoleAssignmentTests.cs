using Car.Api.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Car.Tests;

public class UserRoleAssignmentTests
{
    [Fact]
    public void User_and_role_form_the_assignment_primary_key()
    {
        var options = new DbContextOptionsBuilder<CarDb>()
            .UseSqlServer("Server=localhost;Database=metadata-only;Trusted_Connection=True")
            .Options;
        using var db = new CarDb(options);

        var key = db.Model.FindEntityType(typeof(UserRoleAssignment))?.FindPrimaryKey();

        Assert.NotNull(key);
        Assert.Equal(new[] { "UserId", "Role" }, key.Properties.Select(property => property.Name));
    }

    [Fact]
    public void A_user_can_have_multiple_distinct_roles()
    {
        var user = new AppUser();
        user.RoleAssignments.Add(new UserRoleAssignment { Role = "Car.Initiator" });
        user.RoleAssignments.Add(new UserRoleAssignment { Role = "Car.Owner" });

        Assert.Equal(new[] { "Car.Initiator", "Car.Owner" }, user.RoleList);
    }
}
