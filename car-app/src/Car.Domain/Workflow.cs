namespace Car.Domain;

public enum Who { Creator, OwnerOrApprover, Approver }
public enum FailureKind { None, Forbidden, Validation, IllegalTransition }

public sealed record TransitionRule(string Id, CarAction Action, CarStatus From, CarStatus To, Who Who, string[] Required, bool RequiresComment = false);

public sealed record TransitionResult(bool Allowed, CarStatus To, FailureKind Failure, string? Message, IReadOnlyList<string> Missing)
{
    public static TransitionResult Ok(CarStatus to) => new(true, to, FailureKind.None, null, []);
    public static TransitionResult Fail(FailureKind k, string msg, IReadOnlyList<string>? missing = null) => new(false, default, k, msg, missing ?? []);
}

/// <summary>Single source of truth for the CAR workflow (requirements section 3, T1-T8). API and UI both read it.</summary>
public static class Workflow
{
    static readonly string[] OpenFields = [Fields.Title, Fields.Description, Fields.Source, Fields.Severity, Fields.Plant, Fields.Owner, Fields.Approver, Fields.DueDate];

    public static readonly IReadOnlyList<TransitionRule> Rules = BuildRules();

    static List<TransitionRule> BuildRules()
    {
        var r = new List<TransitionRule>
        {
            new("T1", CarAction.Open, CarStatus.Draft, CarStatus.Open, Who.Creator, OpenFields),
            new("T2", CarAction.StartContainment, CarStatus.Open, CarStatus.Containment, Who.OwnerOrApprover, []),
            new("T3", CarAction.ToRootCause, CarStatus.Containment, CarStatus.RootCauseAnalysis, Who.OwnerOrApprover, [Fields.Containment]),
            new("T4", CarAction.ToCorrectiveAction, CarStatus.RootCauseAnalysis, CarStatus.CorrectiveAction, Who.OwnerOrApprover, [Fields.RootCause]),
            new("T5", CarAction.ToVerification, CarStatus.CorrectiveAction, CarStatus.Verification, Who.OwnerOrApprover, [Fields.CorrectiveAction]),
            new("T6", CarAction.Close, CarStatus.Verification, CarStatus.Closed, Who.Approver, [Fields.VerificationNotes]),
            new("T7", CarAction.Reject, CarStatus.Verification, CarStatus.CorrectiveAction, Who.Approver, [], true),
        };
        foreach (var s in Enum.GetValues<CarStatus>().Where(s => s is not (CarStatus.Closed or CarStatus.Cancelled)))
            r.Add(new("T8", CarAction.Cancel, s, CarStatus.Cancelled, Who.Approver, [], true));
        return r;
    }

    public static TransitionRule? Find(CarStatus from, CarAction action) =>
        Rules.FirstOrDefault(r => r.From == from && r.Action == action);

    static bool IsPermitted(Who who, CarRecord car, Actor a) => who switch
    {
        Who.Creator => a.Role >= CarRole.Initiator && car.InitiatorId == a.Id,
        Who.OwnerOrApprover => a.Role == CarRole.Approver || (a.Role >= CarRole.Owner && car.OwnerId == a.Id),
        Who.Approver => a.Role == CarRole.Approver,
        _ => false
    };

    public static IReadOnlyList<string> Missing(TransitionRule rule, CarRecord car)
    {
        var missing = new List<string>();
        foreach (var f in rule.Required)
        {
            var ok = f switch
            {
                Fields.Title => !string.IsNullOrWhiteSpace(car.Title),
                Fields.Description => !string.IsNullOrWhiteSpace(car.Description),
                Fields.Plant => !string.IsNullOrWhiteSpace(car.Plant),
                Fields.Owner => car.OwnerId is not null,
                Fields.Approver => car.ApproverId is not null,
                Fields.DueDate => car.DueDate is not null,
                Fields.Containment => !string.IsNullOrWhiteSpace(car.ContainmentAction),
                Fields.RootCause => !string.IsNullOrWhiteSpace(car.RootCause),
                Fields.CorrectiveAction => !string.IsNullOrWhiteSpace(car.CorrectiveActionPlan),
                Fields.VerificationNotes => !string.IsNullOrWhiteSpace(car.VerificationNotes),
                _ => true // Source and Severity are non-nullable enums and always set
            };
            if (!ok) missing.Add(f);
        }
        return missing;
    }

    public static TransitionResult Evaluate(CarRecord car, Actor actor, CarAction action, string? comment, DateOnly today)
    {
        var rule = Find(car.Status, action);
        if (rule is null) return TransitionResult.Fail(FailureKind.IllegalTransition, $"'{action}' is not allowed when the CAR is {car.Status}.");
        if (!IsPermitted(rule.Who, car, actor)) return TransitionResult.Fail(FailureKind.Forbidden, "You are not allowed to perform this action on this CAR.");
        if (rule.RequiresComment && string.IsNullOrWhiteSpace(comment)) return TransitionResult.Fail(FailureKind.Validation, "A comment is required.", ["Comment"]);
        var missing = Missing(rule, car);
        if (missing.Count > 0) return TransitionResult.Fail(FailureKind.Validation, "Required fields are missing: " + string.Join(", ", missing), missing);
        if (rule.Action == CarAction.Open && car.DueDate is { } d && d < today)
            return TransitionResult.Fail(FailureKind.Validation, "Due date must be today or later.", [Fields.DueDate]);
        return TransitionResult.Ok(rule.To);
    }

    /// <summary>Actions this actor may take in the current status (role/ownership only; missing fields are reported separately).</summary>
    public static IReadOnlyList<TransitionRule> AllowedFor(CarRecord car, Actor actor) =>
        Rules.Where(r => r.From == car.Status && IsPermitted(r.Who, car, actor)).ToList();

    /// <summary>Fields that can be edited in the current status by this actor (FR-04).</summary>
    public static IReadOnlySet<string> EditableFields(CarRecord car, Actor actor)
    {
        switch (car.Status)
        {
            case CarStatus.Draft when actor.Role >= CarRole.Initiator && car.InitiatorId == actor.Id:
                return new HashSet<string> { Fields.Title, Fields.Description, Fields.Source, Fields.Severity, Fields.Plant, Fields.Line, Fields.PartNumber, Fields.Owner, Fields.Approver, Fields.DueDate };
            case CarStatus.Containment when IsPermitted(Who.OwnerOrApprover, car, actor):
                return new HashSet<string> { Fields.Containment };
            case CarStatus.RootCauseAnalysis when IsPermitted(Who.OwnerOrApprover, car, actor):
                return new HashSet<string> { Fields.RootCause };
            case CarStatus.CorrectiveAction when IsPermitted(Who.OwnerOrApprover, car, actor):
                return new HashSet<string> { Fields.CorrectiveAction };
            case CarStatus.Verification when actor.Role == CarRole.Approver:
                return new HashSet<string> { Fields.VerificationNotes };
            default:
                return new HashSet<string>();
        }
    }
}

public static class AccessRules
{
    public static bool CanAddAttachment(CarRecord car, Actor a) =>
        !car.IsFinal && a.Role >= CarRole.Initiator && (car.InitiatorId == a.Id || car.OwnerId == a.Id || a.Role == CarRole.Approver);

    public static bool CanRemoveAttachment(CarRecord car, Actor a, Guid uploaderId) =>
        !car.IsFinal && a.Role >= CarRole.Initiator && (uploaderId == a.Id || a.Role == CarRole.Approver);

    public static bool CanComment(CarRecord car, Actor a) => !car.IsFinal && a.Role >= CarRole.Initiator;
    public static bool CanReassign(CarRecord car, Actor a) => !car.IsFinal && a.Role == CarRole.Approver;
}
