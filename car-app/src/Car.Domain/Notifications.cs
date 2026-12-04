namespace Car.Domain;

public enum NotificationChannel { Email, Teams }
public enum NotificationEvent { Opened, Reassigned, SentToVerification, Rejected, Closed, Cancelled, DueSoon, Overdue, OverdueDigest }

public sealed record PlannedNotification(NotificationChannel Channel, NotificationEvent Event, Guid? RecipientId);

/// <summary>FR-40..43: which event notifies whom. Table-driven and unit-tested.</summary>
public static class NotificationRules
{
    public static IReadOnlyList<PlannedNotification> ForEvent(NotificationEvent e, CarRecord car)
    {
        var list = new List<PlannedNotification>();
        void Mail(params Guid?[] ids)
        {
            foreach (var id in ids.Where(i => i is not null).Select(i => i!.Value).Distinct())
                list.Add(new(NotificationChannel.Email, e, id));
        }
        void Card() => list.Add(new(NotificationChannel.Teams, e, null));

        switch (e)
        {
            case NotificationEvent.Opened: Mail(car.OwnerId, car.ApproverId); Card(); break;
            case NotificationEvent.Reassigned: Mail(car.OwnerId); break;
            case NotificationEvent.SentToVerification: Mail(car.ApproverId); break;
            case NotificationEvent.Rejected: Mail(car.OwnerId); break;
            case NotificationEvent.Closed or NotificationEvent.Cancelled: Mail(car.InitiatorId, car.OwnerId); Card(); break;
            case NotificationEvent.DueSoon: Mail(car.OwnerId); break;
            case NotificationEvent.Overdue:
                if (car.Severity is Severity.High or Severity.Critical) Mail(car.OwnerId, car.ApproverId); else Mail(car.OwnerId);
                break;
            case NotificationEvent.OverdueDigest: Card(); break;
        }
        return list;
    }
}

public static class NotificationContent
{
    /// <summary>FR-44: only number, title, severity, status, due date, what changed and a link. Never long text.</summary>
    public static (string Subject, string Body) Build(NotificationEvent e, CarRecord car, string whatChanged, string baseUrl)
    {
        var subject = $"[CAR] {car.Number}: {Describe(e)}";
        var body = string.Join("\n",
            $"CAR: {car.Number}",
            $"Title: {car.Title}",
            $"Severity: {car.Severity}",
            $"Status: {car.Status}",
            $"Due date: {(car.DueDate is { } d ? d.ToString("yyyy-MM-dd") : "not set")}",
            $"What changed: {whatChanged}",
            $"Link: {baseUrl.TrimEnd('/')}/cars/{car.Id}");
        return (subject, body);
    }

    public static string Describe(NotificationEvent e) => e switch
    {
        NotificationEvent.Opened => "opened",
        NotificationEvent.Reassigned => "assigned to you",
        NotificationEvent.SentToVerification => "ready for verification",
        NotificationEvent.Rejected => "sent back for rework",
        NotificationEvent.Closed => "closed",
        NotificationEvent.Cancelled => "cancelled",
        NotificationEvent.DueSoon => "due soon",
        NotificationEvent.Overdue => "overdue",
        _ => "update"
    };
}

public static class RecipientPolicy
{
    /// <summary>FR-46: outside production every recipient is replaced by the test mailbox. Fails closed when none is configured.</summary>
    public static string Resolve(string realAddress, bool isProduction, string? redirectTo)
    {
        if (isProduction) return realAddress;
        if (string.IsNullOrWhiteSpace(redirectTo))
            throw new InvalidOperationException("Notifications:RedirectEmail must be configured outside production.");
        return redirectTo;
    }
}
