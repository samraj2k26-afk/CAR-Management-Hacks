namespace Car.Api.Data;

public class AppUser
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Email { get; set; } = "";
    /// <summary>Null = placeholder account (e.g. seed alias) that cannot sign in.</summary>
    public string? PasswordHash { get; set; }
    public bool IsActive { get; set; } = true;
    public int FailedLogins { get; set; }
    public DateTimeOffset? LockoutUntil { get; set; }
    public ICollection<UserRoleAssignment> RoleAssignments { get; set; } = new List<UserRoleAssignment>();
    public string[] RoleList => RoleAssignments.Select(x => x.Role).ToArray();
}

public class UserRoleAssignment
{
    public Guid UserId { get; set; }
    public string Role { get; set; } = "";
    public AppUser User { get; set; } = null!;
}

/// <summary>Append-only audit row. CarDb refuses to update or delete it.</summary>
public class CarHistory
{
    public Guid Id { get; set; }
    public Guid CarId { get; set; }
    public string Kind { get; set; } = "";
    public string? Field { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string? FromStatus { get; set; }
    public string? ToStatus { get; set; }
    public string? Comment { get; set; }
    public Guid? UserId { get; set; }
    public string UserName { get; set; } = "";
    public DateTimeOffset At { get; set; }
}

public class Attachment
{
    public Guid Id { get; set; }
    public Guid CarId { get; set; }
    public string FileName { get; set; } = "";
    public long SizeBytes { get; set; }
    public string ContentType { get; set; } = "";
    public string Sha256 { get; set; } = "";
    public string StorageKey { get; set; } = "";
    public Guid UploadedById { get; set; }
    public string UploadedByName { get; set; } = "";
    public DateTimeOffset UploadedAt { get; set; }
    public DateTimeOffset? RemovedAt { get; set; }
    public Guid? RemovedById { get; set; }
}

public class OutboxMessage
{
    public Guid Id { get; set; }
    public string Channel { get; set; } = "";
    public string Event { get; set; } = "";
    public Guid? CarId { get; set; }
    public Guid? RecipientUserId { get; set; }
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
    public string DedupKey { get; set; } = "";
    public int Attempts { get; set; }
    public DateTimeOffset NextAttemptAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
