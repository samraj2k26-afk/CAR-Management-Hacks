using Car.Domain;
using Xunit;

namespace Car.Tests;

/// <summary>From FR-40..FR-46 and the notification table in the briefing.</summary>
public class NotificationRuleTests
{
    static readonly Guid Ini = Guid.NewGuid(), Own = Guid.NewGuid(), Appr = Guid.NewGuid();
    static CarRecord Car(Severity s = Severity.Medium) => new()
    {
        Id = Guid.NewGuid(), Number = "CAR-2026-0100", Title = "Weld porosity", Severity = s, Status = CarStatus.Open,
        InitiatorId = Ini, OwnerId = Own, ApproverId = Appr, DueDate = new DateOnly(2026, 7, 1),
        Description = "SECRET-DESCRIPTION", RootCause = "SECRET-ROOT-CAUSE", ContainmentAction = "SECRET-CONTAINMENT"
    };

    static List<(NotificationChannel, Guid?)> Plan(NotificationEvent e, CarRecord c) =>
        NotificationRules.ForEvent(e, c).Select(n => (n.Channel, n.RecipientId)).ToList();

    static void AssertPlan(List<(NotificationChannel, Guid?)> actual, params (NotificationChannel, Guid?)[] expected) =>
        Assert.True(expected.SequenceEqual(actual), "Unexpected notification plan: " + string.Join(", ", actual));

    [Fact] public void Opened_emails_owner_and_approver_and_posts_a_card() =>
        AssertPlan(Plan(NotificationEvent.Opened, Car()), (NotificationChannel.Email, (Guid?)Own), (NotificationChannel.Email, Appr), (NotificationChannel.Teams, null));

    [Fact] public void Sent_to_verification_emails_the_approver() =>
        AssertPlan(Plan(NotificationEvent.SentToVerification, Car()), (NotificationChannel.Email, (Guid?)Appr));

    [Fact] public void Rejected_emails_the_owner() =>
        AssertPlan(Plan(NotificationEvent.Rejected, Car()), (NotificationChannel.Email, (Guid?)Own));

    [Fact] public void Reassigned_emails_only_the_new_owner() =>
        AssertPlan(Plan(NotificationEvent.Reassigned, Car()), (NotificationChannel.Email, (Guid?)Own));

    [Theory]
    [InlineData(NotificationEvent.Closed)]
    [InlineData(NotificationEvent.Cancelled)]
    public void Closed_and_cancelled_email_initiator_and_owner_and_post_a_card(NotificationEvent e) =>
        AssertPlan(Plan(e, Car()), (NotificationChannel.Email, (Guid?)Ini), (NotificationChannel.Email, Own), (NotificationChannel.Teams, null));

    [Fact] public void One_logical_notification_per_recipient_even_when_roles_overlap()
    {
        var c = Car(); c.InitiatorId = Own; // initiator is also the owner
        var emails = NotificationRules.ForEvent(NotificationEvent.Closed, c).Where(n => n.Channel == NotificationChannel.Email).ToList();
        Assert.Single(emails);
    }

    [Fact] public void Due_soon_goes_to_the_owner_only() =>
        AssertPlan(Plan(NotificationEvent.DueSoon, Car(Severity.Critical)), (NotificationChannel.Email, (Guid?)Own));

    [Fact] public void Overdue_adds_the_approver_for_high_and_critical_only()
    {
        AssertPlan(Plan(NotificationEvent.Overdue, Car(Severity.Low)), (NotificationChannel.Email, (Guid?)Own));
        AssertPlan(Plan(NotificationEvent.Overdue, Car(Severity.Medium)), (NotificationChannel.Email, (Guid?)Own));
        AssertPlan(Plan(NotificationEvent.Overdue, Car(Severity.High)), (NotificationChannel.Email, (Guid?)Own), (NotificationChannel.Email, Appr));
        AssertPlan(Plan(NotificationEvent.Overdue, Car(Severity.Critical)), (NotificationChannel.Email, (Guid?)Own), (NotificationChannel.Email, Appr));
    }

    [Fact] public void Overdue_digest_is_a_teams_post() =>
        AssertPlan(Plan(NotificationEvent.OverdueDigest, Car()), (NotificationChannel.Teams, (Guid?)null));

    [Fact] // FR-44
    public void Content_never_contains_long_text()
    {
        foreach (var e in Enum.GetValues<NotificationEvent>())
        {
            var (subject, body) = NotificationContent.Build(e, Car(), "Status changed from Open to Containment", "https://localhost:7001");
            var all = subject + body;
            Assert.DoesNotContain("SECRET", all);
            Assert.Contains("CAR-2026-0100", all);
            Assert.Contains("Weld porosity", body);
            Assert.Contains("Medium", body);
            Assert.Contains("2026-07-01", body);
            Assert.Contains("https://localhost:7001/cars/", body);
        }
    }

    [Fact] // FR-46: non-production always redirects, and fails closed without a test mailbox
    public void Non_production_redirects_every_recipient()
    {
        Assert.Equal("test@acme.test", RecipientPolicy.Resolve("real.person@polaris.example", false, "test@acme.test"));
        Assert.Throws<InvalidOperationException>(() => RecipientPolicy.Resolve("a@b.c", false, null));
        Assert.Throws<InvalidOperationException>(() => RecipientPolicy.Resolve("a@b.c", false, "  "));
    }

    [Fact] public void Production_uses_the_real_address() =>
        Assert.Equal("a@b.c", RecipientPolicy.Resolve("a@b.c", true, "test@acme.test"));
}
