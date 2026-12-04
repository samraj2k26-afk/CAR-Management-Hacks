using Car.Domain;
using Xunit;

namespace Car.Tests;

/// <summary>Contract tests written from requirements section 3 (T1-T8), FR-10, FR-12, US-02..US-04.</summary>
public class WorkflowTests
{
    static readonly Guid Ini = Guid.NewGuid(), Own = Guid.NewGuid(), Appr = Guid.NewGuid(), Other = Guid.NewGuid();
    static readonly DateOnly Today = new(2026, 6, 15);

    static CarRecord Car(CarStatus s) => new()
    {
        Id = Guid.NewGuid(), Number = "CAR-2026-0100", Title = "Weld porosity", Description = "d", Plant = "Acme Rockets – Plant 1",
        InitiatorId = Ini, OwnerId = Own, ApproverId = Appr, DueDate = Today, Status = s,
        ContainmentAction = "c", RootCause = "r", CorrectiveActionPlan = "p", VerificationNotes = "v"
    };

    static Actor A(Guid id, CarRole r) => new(id, r);
    static readonly Actor Initiator = A(Ini, CarRole.Initiator), Owner = A(Own, CarRole.Owner), Approver = A(Appr, CarRole.Approver);

    [Theory] // every allowed transition, performed by the right role
    [InlineData(CarStatus.Draft, CarAction.Open, CarStatus.Open, "Initiator")]
    [InlineData(CarStatus.Open, CarAction.StartContainment, CarStatus.Containment, "Owner")]
    [InlineData(CarStatus.Containment, CarAction.ToRootCause, CarStatus.RootCauseAnalysis, "Owner")]
    [InlineData(CarStatus.RootCauseAnalysis, CarAction.ToCorrectiveAction, CarStatus.CorrectiveAction, "Owner")]
    [InlineData(CarStatus.CorrectiveAction, CarAction.ToVerification, CarStatus.Verification, "Owner")]
    [InlineData(CarStatus.Verification, CarAction.Close, CarStatus.Closed, "Approver")]
    [InlineData(CarStatus.Verification, CarAction.Reject, CarStatus.CorrectiveAction, "Approver")]
    [InlineData(CarStatus.Draft, CarAction.Cancel, CarStatus.Cancelled, "Approver")]
    [InlineData(CarStatus.Open, CarAction.Cancel, CarStatus.Cancelled, "Approver")]
    [InlineData(CarStatus.Containment, CarAction.Cancel, CarStatus.Cancelled, "Approver")]
    [InlineData(CarStatus.RootCauseAnalysis, CarAction.Cancel, CarStatus.Cancelled, "Approver")]
    [InlineData(CarStatus.CorrectiveAction, CarAction.Cancel, CarStatus.Cancelled, "Approver")]
    [InlineData(CarStatus.Verification, CarAction.Cancel, CarStatus.Cancelled, "Approver")]
    public void Allowed_transitions_succeed(CarStatus from, CarAction action, CarStatus to, string role)
    {
        var actor = role switch { "Initiator" => Initiator, "Owner" => Owner, _ => Approver };
        var r = Workflow.Evaluate(Car(from), actor, action, "because", Today);
        Assert.True(r.Allowed, r.Message);
        Assert.Equal(to, r.To);
    }

    [Fact] // "Any transition not in this table is rejected"
    public void Every_transition_not_in_the_table_is_illegal()
    {
        foreach (var s in Enum.GetValues<CarStatus>())
            foreach (var a in Enum.GetValues<CarAction>())
            {
                var expected = Workflow.Rules.Any(r => r.From == s && r.Action == a);
                var res = Workflow.Evaluate(Car(s), Approver, a, "c", Today);
                if (!expected) { Assert.False(res.Allowed); Assert.Equal(FailureKind.IllegalTransition, res.Failure); }
            }
    }

    [Theory] // Closed and Cancelled are final
    [InlineData(CarStatus.Closed)]
    [InlineData(CarStatus.Cancelled)]
    public void Final_states_allow_nothing(CarStatus s)
    {
        foreach (var a in Enum.GetValues<CarAction>())
            Assert.Equal(FailureKind.IllegalTransition, Workflow.Evaluate(Car(s), Approver, a, "c", Today).Failure);
        Assert.Empty(Workflow.AllowedFor(Car(s), Approver));
    }

    [Fact] // US-04: an Owner who is not an Approver cannot close
    public void Owner_cannot_close() =>
        Assert.Equal(FailureKind.Forbidden, Workflow.Evaluate(Car(CarStatus.Verification), Owner, CarAction.Close, null, Today).Failure);

    [Fact] // US-03: not the assigned owner and not an approver
    public void Other_owner_cannot_work_a_car_assigned_to_someone_else() =>
        Assert.Equal(FailureKind.Forbidden, Workflow.Evaluate(Car(CarStatus.Open), A(Other, CarRole.Owner), CarAction.StartContainment, null, Today).Failure);

    [Fact] // T1: only the creator opens a draft
    public void Only_the_creator_can_open_a_draft()
    {
        Assert.Equal(FailureKind.Forbidden, Workflow.Evaluate(Car(CarStatus.Draft), A(Other, CarRole.Initiator), CarAction.Open, null, Today).Failure);
        Assert.Equal(FailureKind.Forbidden, Workflow.Evaluate(Car(CarStatus.Draft), Approver, CarAction.Open, null, Today).Failure);
    }

    [Fact] public void No_role_means_no_transition() =>
        Assert.Equal(FailureKind.Forbidden, Workflow.Evaluate(Car(CarStatus.Open), A(Own, CarRole.None), CarAction.StartContainment, null, Today).Failure);

    [Theory] // FR-12: reject and cancel need a comment
    [InlineData(CarStatus.Verification, CarAction.Reject)]
    [InlineData(CarStatus.Open, CarAction.Cancel)]
    public void Reject_and_cancel_require_a_comment(CarStatus s, CarAction a)
    {
        Assert.Equal(FailureKind.Validation, Workflow.Evaluate(Car(s), Approver, a, null, Today).Failure);
        Assert.Equal(FailureKind.Validation, Workflow.Evaluate(Car(s), Approver, a, "   ", Today).Failure);
    }

    [Theory] // required fields per transition
    [InlineData(CarStatus.Containment, CarAction.ToRootCause, "ContainmentAction")]
    [InlineData(CarStatus.RootCauseAnalysis, CarAction.ToCorrectiveAction, "RootCause")]
    [InlineData(CarStatus.CorrectiveAction, CarAction.ToVerification, "CorrectiveActionPlan")]
    [InlineData(CarStatus.Verification, CarAction.Close, "VerificationNotes")]
    public void Missing_required_field_is_refused(CarStatus s, CarAction a, string field)
    {
        var car = Car(s);
        typeof(CarRecord).GetProperty(field)!.SetValue(car, " ");
        var r = Workflow.Evaluate(car, Approver, a, null, Today);
        Assert.Equal(FailureKind.Validation, r.Failure);
        Assert.Contains(field, r.Missing);
    }

    [Fact] public void Open_requires_owner_approver_and_due_date()
    {
        var car = Car(CarStatus.Draft); car.OwnerId = null; car.ApproverId = null; car.DueDate = null;
        var r = Workflow.Evaluate(car, Initiator, CarAction.Open, null, Today);
        Assert.Equal(FailureKind.Validation, r.Failure);
        Assert.Contains("Owner", r.Missing); Assert.Contains("Approver", r.Missing); Assert.Contains("DueDate", r.Missing);
    }

    [Fact] // boundary: due date today is fine, yesterday is not (US-02)
    public void Due_date_boundary_is_today()
    {
        var car = Car(CarStatus.Draft);
        car.DueDate = Today;
        Assert.True(Workflow.Evaluate(car, Initiator, CarAction.Open, null, Today).Allowed);
        car.DueDate = Today.AddDays(-1);
        var r = Workflow.Evaluate(car, Initiator, CarAction.Open, null, Today);
        Assert.Equal(FailureKind.Validation, r.Failure);
        Assert.Contains("DueDate", r.Missing);
    }

    [Fact] // FR-11: the UI is driven by what the server allows
    public void Allowed_actions_depend_on_role_and_status()
    {
        Assert.Equal(new[] { CarAction.Open }, Workflow.AllowedFor(Car(CarStatus.Draft), Initiator).Select(r => r.Action).ToArray());
        Assert.Empty(Workflow.AllowedFor(Car(CarStatus.Verification), Owner));
        Assert.Contains(CarAction.Close, Workflow.AllowedFor(Car(CarStatus.Verification), Approver).Select(r => r.Action));
    }

    [Fact] // FR-04
    public void Fields_are_only_editable_in_their_own_status()
    {
        Assert.Contains(Fields.Title, Workflow.EditableFields(Car(CarStatus.Draft), Initiator));
        Assert.Empty(Workflow.EditableFields(Car(CarStatus.Draft), Owner));
        Assert.Equal(new[] { Fields.RootCause }, Workflow.EditableFields(Car(CarStatus.RootCauseAnalysis), Owner).ToArray());
        Assert.Empty(Workflow.EditableFields(Car(CarStatus.Containment), A(Other, CarRole.Owner)));
        Assert.Empty(Workflow.EditableFields(Car(CarStatus.Closed), Approver));
    }

    [Fact] public void Effective_role_is_the_highest_held() =>
        Assert.Equal(CarRole.Approver, Roles.Effective([Roles.Initiator, Roles.Approver]));

    [Fact] public void Overdue_excludes_final_states_and_today()
    {
        var c = Car(CarStatus.Open); c.DueDate = Today.AddDays(-1);
        Assert.True(c.IsOverdue(Today));
        c.DueDate = Today; Assert.False(c.IsOverdue(Today));
        c.DueDate = Today.AddDays(-1); c.Status = CarStatus.Closed; Assert.False(c.IsOverdue(Today));
    }
}
