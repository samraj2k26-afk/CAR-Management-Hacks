using Microsoft.AspNetCore.Identity;

namespace CAR.Infrastructure.Identity;

public sealed class AppUser : IdentityUser<Guid>
{
    public AppUser()
    {
        Id = Guid.NewGuid();
    }

    public string DisplayName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

public sealed class AppRole : IdentityRole<Guid>
{
    public AppRole()
    {
        Id = Guid.NewGuid();
    }

    public AppRole(string roleName) : base(roleName)
    {
        Id = Guid.NewGuid();
    }
}

public sealed class AppUserRole : IdentityUserRole<Guid>
{
    public Guid GrantedByUserId { get; set; }
    public DateTime GrantedUtc { get; set; } = DateTime.UtcNow;
}
