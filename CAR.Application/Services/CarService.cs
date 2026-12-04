using System.Text.Json;
using CAR.Application.Contracts;
using CAR.Application.Exceptions;
using CAR.Application.Interfaces;
using CAR.Domain.Entities;

namespace CAR.Application.Services;

public sealed class CarService(
    ICarRepository repository,
    ICurrentActor actor,
    TimeProvider timeProvider)
{
    private static readonly string[] CarRoles =
    [
        "Car.Initiator",
        "Car.Owner",
        "Car.Approver"
    ];

    public async Task<PagedResult<CarListItem>> SearchAsync(
        CarListQuery query,
        CancellationToken cancellationToken)
    {
        if (query.Page < 1 || query.PageSize is < 1 or > 100)
        {
            throw CarOperationException.BadRequest("Page must be positive and pageSize must be between 1 and 100.");
        }

        if (query.Status is not null &&
            !Enum.TryParse<CarStatus>(query.Status, ignoreCase: true, out _))
        {
            throw CarOperationException.BadRequest("The status filter is invalid.");
        }

        var sortBy = query.SortBy?.Trim();
        if (!string.IsNullOrEmpty(sortBy) &&
            !string.Equals(sortBy, "dueDate", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(sortBy, "createdDate", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(sortBy, "createdUtc", StringComparison.OrdinalIgnoreCase))
        {
            throw CarOperationException.BadRequest("SortBy must be dueDate, createdDate, or createdUtc.");
        }

        await EnsureCarRoleAsync(cancellationToken);
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var result = await repository.SearchAsync(query, today, cancellationToken);

        return new PagedResult<CarListItem>(
            result.Items.Select(car => new CarListItem(
                car.Id,
                car.CarNumber,
                car.Title,
                car.SeverityId,
                car.PlantId,
                car.OwnerUserId,
                car.DueDate,
                car.Status,
                car.Version)).ToArray(),
            result.Page,
            result.PageSize,
            result.TotalCount);
    }

    public async Task<CarDetails> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        await EnsureCarRoleAsync(cancellationToken);
        var car = await repository.GetAsync(id, cancellationToken) ?? throw CarOperationException.NotFound();
        return ToDetails(car);
    }

    public async Task<CarDetails> CreateAsync(
        CreateCarRequest request,
        CancellationToken cancellationToken)
    {
        await EnsureRoleAsync("Car.Initiator", cancellationToken);

        ValidateBasicFields(request.Title, request.Description, request.PartNumber);
        if (!await repository.IsValidDraftReferencesAsync(request, cancellationToken))
        {
            throw CarOperationException.BadRequest("One or more selected reference values are missing or inactive.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var car = new Car
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            SourceId = request.SourceId,
            SeverityId = request.SeverityId,
            PlantId = request.PlantId,
            ProductionLineId = request.ProductionLineId,
            PartNumber = NormalizeOptional(request.PartNumber),
            InitiatorUserId = actor.UserId,
            Status = CarStatus.Draft,
            CreatedUtc = now,
            ModifiedUtc = now
        };
        var audit = CreateAudit(car.Id, "Created", null, CarStatus.Draft, "CAR created in Draft.");
        var created = await repository.CreateAsync(car, audit, now.Year, cancellationToken);
        return ToDetails(created);
    }

    public async Task<CarDetails> UpdateDraftAsync(
        Guid id,
        UpdateCarRequest request,
        CancellationToken cancellationToken)
    {
        var car = await repository.GetAsync(id, cancellationToken) ?? throw CarOperationException.NotFound();
        if (car.Status != CarStatus.Draft)
        {
            throw CarOperationException.Forbidden();
        }
        await EnsureInitiatorAsync(car, cancellationToken);

        ValidateBasicFields(request.Title, request.Description, request.PartNumber);
        if (!await repository.IsValidDraftReferencesAsync(request, cancellationToken))
        {
            throw CarOperationException.BadRequest("One or more selected reference values are missing or inactive.");
        }

        var expectedVersion = ParseVersion(request.Version);
        var changedFields = new List<string>();
        RecordChangedField(changedFields, nameof(car.Title), car.Title, request.Title.Trim());
        RecordChangedField(changedFields, nameof(car.Description), car.Description, request.Description.Trim());
        RecordChangedField(changedFields, nameof(car.SourceId), car.SourceId, request.SourceId);
        RecordChangedField(changedFields, nameof(car.SeverityId), car.SeverityId, request.SeverityId);
        RecordChangedField(changedFields, nameof(car.PlantId), car.PlantId, request.PlantId);
        RecordChangedField(changedFields, nameof(car.ProductionLineId), car.ProductionLineId, request.ProductionLineId);
        RecordChangedField(changedFields, nameof(car.PartNumber), car.PartNumber, NormalizeOptional(request.PartNumber));

        if (changedFields.Count > 0)
        {
            car.Title = request.Title.Trim();
            car.Description = request.Description.Trim();
            car.SourceId = request.SourceId;
            car.SeverityId = request.SeverityId;
            car.PlantId = request.PlantId;
            car.ProductionLineId = request.ProductionLineId;
            car.PartNumber = NormalizeOptional(request.PartNumber);
            car.ModifiedUtc = timeProvider.GetUtcNow().UtcDateTime;

            var audit = CreateAudit(
                car.Id,
                "Updated",
                car.Status,
                car.Status,
                $"Draft fields changed: {string.Join(", ", changedFields)}.");
            await repository.SaveAsync(car, expectedVersion, audit, cancellationToken);
        }
        else
        {
            await repository.ValidateVersionAsync(car, expectedVersion, cancellationToken);
        }

        return ToDetails(car);
    }

    public async Task<CarDetails> TransitionAsync(
        Guid id,
        TransitionCarRequest request,
        CancellationToken cancellationToken)
    {
        var car = await repository.GetAsync(id, cancellationToken) ?? throw CarOperationException.NotFound();
        var expectedVersion = ParseVersion(request.Version);
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var oldStatus = car.Status;
        var comment = NormalizeOptional(request.Comment);

        if (request.TargetStatus == CarStatus.Cancelled)
        {
            await EnsureApproverAsync(cancellationToken);
            if (IsFinal(car.Status))
            {
                throw CarOperationException.Conflict("Closed and Cancelled CARs are final.");
            }
            RequireComment(comment);
        }
        else
        {
            switch (car.Status, request.TargetStatus)
            {
                case (CarStatus.Draft, CarStatus.Open):
                    await EnsureInitiatorAsync(car, cancellationToken);
                    await AssignOnOpenAsync(car, request, today, cancellationToken);
                    break;
                case (CarStatus.Open, CarStatus.Containment):
                    await EnsureOwnerAsync(car, cancellationToken);
                    break;
                case (CarStatus.Containment, CarStatus.RootCauseAnalysis):
                    await EnsureOwnerAsync(car, cancellationToken);
                    car.ContainmentAction = RequireText(request.ContainmentAction, nameof(request.ContainmentAction));
                    break;
                case (CarStatus.RootCauseAnalysis, CarStatus.CorrectiveAction):
                    await EnsureOwnerAsync(car, cancellationToken);
                    car.RootCause = RequireText(request.RootCause, nameof(request.RootCause));
                    break;
                case (CarStatus.CorrectiveAction, CarStatus.Verification):
                    await EnsureOwnerAsync(car, cancellationToken);
                    car.CorrectiveActionPlan = RequireText(request.CorrectiveActionPlan, nameof(request.CorrectiveActionPlan));
                    break;
                case (CarStatus.Verification, CarStatus.Closed):
                    await EnsureApproverAsync(cancellationToken);
                    car.VerificationNotes = RequireText(request.VerificationNotes, nameof(request.VerificationNotes));
                    break;
                case (CarStatus.Verification, CarStatus.CorrectiveAction):
                    await EnsureApproverAsync(cancellationToken);
                    RequireComment(comment);
                    break;
                default:
                    throw CarOperationException.Conflict(
                        $"Transition from {car.Status} to {request.TargetStatus} is not allowed.");
            }
        }

        car.Status = request.TargetStatus;
        car.ModifiedUtc = timeProvider.GetUtcNow().UtcDateTime;
        var summary = request.TargetStatus == CarStatus.Cancelled ||
                      oldStatus == CarStatus.Verification && request.TargetStatus == CarStatus.CorrectiveAction
            ? $"Comment: {comment}"
            : $"Transition {oldStatus} -> {request.TargetStatus}. {TransitionFields(request.TargetStatus)}";
        var audit = CreateAudit(car.Id, "Transition", oldStatus, car.Status, summary);
        await repository.SaveAsync(car, expectedVersion, audit, cancellationToken);
        return ToDetails(car);
    }

    public async Task<CarDetails> ReassignOwnerAsync(
        Guid id,
        ReassignOwnerRequest request,
        CancellationToken cancellationToken)
    {
        await EnsureApproverAsync(cancellationToken);
        var car = await repository.GetAsync(id, cancellationToken) ?? throw CarOperationException.NotFound();
        if (car.Status is CarStatus.Draft or CarStatus.Closed or CarStatus.Cancelled)
        {
            throw CarOperationException.Conflict("The owner can only be reassigned on an open CAR.");
        }

        if (!await repository.IsActiveUserInRoleAsync(request.OwnerUserId, "Car.Owner", cancellationToken))
        {
            throw CarOperationException.BadRequest("The selected user is not an active CAR owner.");
        }

        var expectedVersion = ParseVersion(request.Version);
        var previousOwnerId = car.OwnerUserId;
        car.OwnerUserId = request.OwnerUserId;
        car.ModifiedUtc = timeProvider.GetUtcNow().UtcDateTime;
        var audit = CreateAudit(
            car.Id,
            "OwnerReassigned",
            car.Status,
            car.Status,
            JsonSerializer.Serialize(new { oldOwnerUserId = previousOwnerId, newOwnerUserId = request.OwnerUserId }));
        await repository.SaveAsync(car, expectedVersion, audit, cancellationToken);
        return ToDetails(car);
    }

    public async Task<IReadOnlyList<CarAuditItem>> GetHistoryAsync(Guid id, CancellationToken cancellationToken)
    {
        await EnsureCarRoleAsync(cancellationToken);
        if (await repository.GetAsync(id, cancellationToken) is null)
        {
            throw CarOperationException.NotFound();
        }

        var history = await repository.GetHistoryAsync(id, cancellationToken);
        return history.Select(audit => new CarAuditItem(
            audit.Id,
            audit.ActorUserId,
            audit.EventType,
            audit.FromStatus,
            audit.ToStatus,
            audit.ChangeSummary,
            audit.OccurredUtc)).ToArray();
    }

    public async Task<DashboardSummary> GetDashboardAsync(CancellationToken cancellationToken)
    {
        await EnsureCarRoleAsync(cancellationToken);
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        return await repository.GetDashboardAsync(today, cancellationToken);
    }

    public async Task<ReferenceData> GetReferencesAsync(
        Guid? plantId,
        CancellationToken cancellationToken)
    {
        await EnsureCarRoleAsync(cancellationToken);
        return await repository.GetReferencesAsync(plantId, cancellationToken);
    }

    private async Task AssignOnOpenAsync(
        Car car,
        TransitionCarRequest request,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var ownerUserId = request.OwnerUserId ?? throw CarOperationException.BadRequest("OwnerUserId is required to open a CAR.");
        var approverUserId = request.ApproverUserId ?? throw CarOperationException.BadRequest("ApproverUserId is required to open a CAR.");
        var dueDate = request.DueDate ?? throw CarOperationException.BadRequest("DueDate is required to open a CAR.");

        if (dueDate < today)
        {
            throw CarOperationException.BadRequest("DueDate must be today or later.");
        }

        if (!await repository.IsActiveUserInRoleAsync(ownerUserId, "Car.Owner", cancellationToken))
        {
            throw CarOperationException.BadRequest("The selected user is not an active CAR owner.");
        }

        if (!await repository.IsActiveUserInRoleAsync(approverUserId, "Car.Approver", cancellationToken))
        {
            throw CarOperationException.BadRequest("The selected user is not an active CAR approver.");
        }

        car.OwnerUserId = ownerUserId;
        car.ApproverUserId = approverUserId;
        car.DueDate = dueDate;
    }

    private async Task EnsureInitiatorAsync(Car car, CancellationToken cancellationToken)
    {
        await EnsureRoleAsync("Car.Initiator", cancellationToken);
        if (car.InitiatorUserId != actor.UserId)
        {
            throw CarOperationException.Forbidden();
        }
    }

    private async Task EnsureOwnerAsync(Car car, CancellationToken cancellationToken)
    {
        await EnsureRoleAsync("Car.Owner", cancellationToken);
        if (car.OwnerUserId != actor.UserId)
        {
            throw CarOperationException.Forbidden();
        }
    }

    private Task EnsureApproverAsync(CancellationToken cancellationToken) =>
        EnsureRoleAsync("Car.Approver", cancellationToken);

    private async Task EnsureRoleAsync(string role, CancellationToken cancellationToken)
    {
        if (!actor.IsInRole(role) ||
            !await repository.IsActiveUserInRoleAsync(actor.UserId, role, cancellationToken))
        {
            throw CarOperationException.Forbidden();
        }
    }

    private async Task EnsureCarRoleAsync(CancellationToken cancellationToken)
    {
        foreach (var role in CarRoles)
        {
            if (actor.IsInRole(role) &&
                await repository.IsActiveUserInRoleAsync(actor.UserId, role, cancellationToken))
            {
                return;
            }
        }

        throw CarOperationException.Forbidden();
    }

    private static void EnsureTextLength(string value, int maxLength, string field)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > maxLength)
        {
            throw CarOperationException.BadRequest($"{field} is required and must be at most {maxLength} characters.");
        }
    }

    private static void ValidateBasicFields(string title, string description, string? partNumber)
    {
        EnsureTextLength(title, 200, "Title");
        EnsureTextLength(description, 4000, "Description");
        if (partNumber?.Length > 100)
        {
            throw CarOperationException.BadRequest("PartNumber must be at most 100 characters.");
        }
    }

    private static string RequireText(string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw CarOperationException.BadRequest($"{field} is required for this transition.");
        }

        return value.Trim();
    }

    private static void RequireComment(string? comment)
    {
        if (string.IsNullOrWhiteSpace(comment))
        {
            throw CarOperationException.BadRequest("A comment is required for this transition.");
        }

        if (comment.Length > 1900)
        {
            throw CarOperationException.BadRequest("Comment must be at most 1900 characters.");
        }
    }

    private static bool IsFinal(CarStatus status) =>
        status is CarStatus.Closed or CarStatus.Cancelled;

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static byte[] ParseVersion(string version)
    {
        if (string.IsNullOrWhiteSpace(version))
        {
            throw CarOperationException.BadRequest("Version is required.");
        }

        try
        {
            return Convert.FromBase64String(version);
        }
        catch (FormatException exception)
        {
            throw new CarOperationException(400, "VALIDATION_FAILED", "Version must be a base64 rowversion.", exception);
        }
    }

    private CarAudit CreateAudit(
        Guid carId,
        string eventType,
        CarStatus? fromStatus,
        CarStatus? toStatus,
        string summary) =>
        new()
        {
            Id = Guid.NewGuid(),
            CarId = carId,
            ActorUserId = actor.UserId,
            EventType = eventType,
            FromStatus = fromStatus?.ToString(),
            ToStatus = toStatus?.ToString(),
            ChangeSummary = summary,
            CorrelationId = actor.CorrelationId,
            OccurredUtc = timeProvider.GetUtcNow().UtcDateTime
        };

    private static CarDetails ToDetails(Car car) =>
        new(
            car.Id,
            car.CarNumber,
            car.Title,
            car.Description,
            car.SourceId,
            car.SeverityId,
            car.PlantId,
            car.ProductionLineId,
            car.PartNumber,
            car.DueDate,
            car.InitiatorUserId,
            car.OwnerUserId,
            car.ApproverUserId,
            car.Status,
            car.ContainmentAction,
            car.RootCause,
            car.CorrectiveActionPlan,
            car.VerificationNotes,
            car.CreatedUtc,
            car.ModifiedUtc,
            car.Version);

    private static string TransitionFields(CarStatus targetStatus) =>
        targetStatus switch
        {
            CarStatus.Open => "Owner, approver, and due date assigned.",
            CarStatus.RootCauseAnalysis => "Containment action recorded.",
            CarStatus.CorrectiveAction => "Root cause recorded or corrective action returned for rework.",
            CarStatus.Verification => "Corrective action plan recorded.",
            CarStatus.Closed => "Verification notes recorded.",
            CarStatus.Cancelled => "CAR cancelled.",
            _ => "Workflow state updated."
        };

    private static void RecordChangedField(
        ICollection<string> changedFields,
        string propertyName,
        object? oldValue,
        object? newValue)
    {
        if (!Equals(oldValue, newValue))
        {
            changedFields.Add(propertyName);
        }
    }
}
