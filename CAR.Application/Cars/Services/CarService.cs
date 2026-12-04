using System.Net;
using CAR.Application.Cars.Dtos;
using CAR.Application.Common.Abstractions;
using CAR.Application.Common.Constants;
using CAR.Application.Common.Exceptions;
using CAR.Domain.Cars;
using CAR.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace CAR.Application.Cars.Services;

public sealed class CarService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly ICarNumberGenerator _carNumberGenerator;
    private readonly IJsonSerializer _jsonSerializer;

    public CarService(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUser,
        IDateTimeProvider dateTimeProvider,
        ICarNumberGenerator carNumberGenerator,
        IJsonSerializer jsonSerializer)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _dateTimeProvider = dateTimeProvider;
        _carNumberGenerator = carNumberGenerator;
        _jsonSerializer = jsonSerializer;
    }

    public async Task<CarDetailDto> CreateDraftAsync(CreateCarRequest request, CancellationToken cancellationToken)
    {
        EnsureInitiatorAccess();
        var normalized = await ValidateAndNormalizeAsync(request, cancellationToken);
        var nowUtc = _dateTimeProvider.UtcNow;
        var number = await _carNumberGenerator.GenerateNextAsync(cancellationToken);

        var car = new Car(
            number,
            normalized.Title,
            normalized.Description,
            normalized.Source,
            normalized.Severity,
            normalized.Plant,
            normalized.Line,
            normalized.PartNumber,
            normalized.DueDate,
            _currentUser.UserId,
            normalized.OwnerId,
            normalized.ApproverId,
            nowUtc);

        car.AuditEntries.Add(new CarAuditEntry(
            car.Id,
            "CarCreated",
            "CAR draft created.",
            _currentUser.UserId.ToString(),
            nowUtc,
            toStatus: car.Status.ToString(),
            changeSetJson: _jsonSerializer.Serialize(new
            {
                car.Number,
                car.Title,
                car.Severity,
                car.Source,
                car.Plant,
                car.Line,
                car.PartNumber,
                car.DueDate,
                car.OwnerId,
                car.ApproverId,
            })));

        _dbContext.Cars.Add(car);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(car.Id, cancellationToken);
    }

    public async Task<CarDetailDto> UpdateDraftAsync(Guid id, UpdateDraftCarRequest request, CancellationToken cancellationToken)
    {
        EnsureInitiatorAccess();
        var car = await LoadWritableCarAsync(id, cancellationToken);

        if (car.Status != CarStatus.Draft)
        {
            throw new ForbiddenException("Only draft CARs can be edited by the initiator.");
        }

        if (car.InitiatorId != _currentUser.UserId && !_currentUser.HasRole(RoleNames.Approver))
        {
            throw new ForbiddenException("You can edit only your own draft CARs.");
        }

        EnsureRowVersion(car, request.RowVersion);
        var normalized = await ValidateAndNormalizeAsync(request, cancellationToken);
        var before = new
        {
            car.Title,
            car.Description,
            Source = car.Source.ToString(),
            Severity = car.Severity.ToString(),
            car.Plant,
            car.Line,
            car.PartNumber,
            car.DueDate,
            car.OwnerId,
            car.ApproverId,
        };

        car.UpdateDraft(
            normalized.Title,
            normalized.Description,
            normalized.Source,
            normalized.Severity,
            normalized.Plant,
            normalized.Line,
            normalized.PartNumber,
            normalized.DueDate,
            normalized.OwnerId,
            normalized.ApproverId,
            _dateTimeProvider.UtcNow);

        car.AuditEntries.Add(new CarAuditEntry(
            car.Id,
            "CarUpdated",
            "CAR draft updated.",
            _currentUser.UserId.ToString(),
            _dateTimeProvider.UtcNow,
            fromStatus: CarStatus.Draft.ToString(),
            toStatus: CarStatus.Draft.ToString(),
            changeSetJson: _jsonSerializer.Serialize(new
            {
                Before = before,
                After = new
                {
                    car.Title,
                    car.Description,
                    Source = car.Source.ToString(),
                    Severity = car.Severity.ToString(),
                    car.Plant,
                    car.Line,
                    car.PartNumber,
                    car.DueDate,
                    car.OwnerId,
                    car.ApproverId,
                },
            })));

        await SaveWithConcurrencyHandlingAsync(cancellationToken);
        return await GetByIdAsync(car.Id, cancellationToken);
    }

    public async Task<CarDetailDto> OpenAsync(Guid id, OpenCarRequest request, CancellationToken cancellationToken)
    {
        EnsureInitiatorAccess();
        var car = await LoadWritableCarAsync(id, cancellationToken);

        if (car.Status != CarStatus.Draft)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["status"] = ["Only Draft CARs can be opened."],
            });
        }

        if (car.InitiatorId != _currentUser.UserId)
        {
            throw new ForbiddenException("Only the initiator can open this CAR.");
        }

        EnsureRowVersion(car, request.RowVersion);
        ValidateOpenRequirements(car);
        var nowUtc = _dateTimeProvider.UtcNow;
        car.Open(nowUtc);
        car.AuditEntries.Add(new CarAuditEntry(
            car.Id,
            "StatusTransition",
            "CAR opened.",
            _currentUser.UserId.ToString(),
            nowUtc,
            fromStatus: CarStatus.Draft.ToString(),
            toStatus: CarStatus.Open.ToString(),
            changeSetJson: _jsonSerializer.Serialize(new { Transition = "T1" })));

        await SaveWithConcurrencyHandlingAsync(cancellationToken);
        return await GetByIdAsync(car.Id, cancellationToken);
    }

    public async Task<CarDetailDto> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        EnsureAuthenticatedWithRole();

        var car = await _dbContext.Cars
            .AsNoTracking()
            .Include(x => x.Initiator)
            .Include(x => x.Owner)
            .Include(x => x.Approver)
            .Include(x => x.AuditEntries)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (car is null)
        {
            throw new NotFoundException("CAR was not found.");
        }

        return MapDetail(car);
    }

    public async Task<CarListResponse> GetListAsync(CarQuery query, CancellationToken cancellationToken)
    {
        EnsureAuthenticatedWithRole();

        var today = _dateTimeProvider.TodayPlantLocal(query.Plant ?? string.Empty);
        var carsQuery = _dbContext.Cars
            .AsNoTracking()
            .Include(x => x.Owner)
            .Include(x => x.Approver)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            carsQuery = carsQuery.Where(x =>
                x.Number.Contains(search) ||
                x.Title.Contains(search) ||
                x.Plant.Contains(search));
        }

        if (Enum.TryParse<CarStatus>(query.Status?.Replace(" ", string.Empty), true, out var status))
        {
            carsQuery = carsQuery.Where(x => x.Status == status);
        }

        if (Enum.TryParse<CarSeverity>(query.Severity, true, out var severity))
        {
            carsQuery = carsQuery.Where(x => x.Severity == severity);
        }

        if (!string.IsNullOrWhiteSpace(query.Plant))
        {
            var plant = query.Plant.Trim();
            carsQuery = carsQuery.Where(x => x.Plant == plant);
        }

        if (query.OverdueOnly == true)
        {
            carsQuery = carsQuery.Where(x =>
                x.Status != CarStatus.Closed &&
                x.Status != CarStatus.Cancelled &&
                x.DueDate < today);
        }

        var items = await carsQuery
            .OrderByDescending(x => x.CreatedUtc)
            .ToListAsync(cancellationToken);

        return new CarListResponse
        {
            TotalCount = items.Count,
            Items = items.Select(x => MapSummary(x, today)).ToArray(),
        };
    }

    public async Task<CarDashboardDto> GetDashboardAsync(CancellationToken cancellationToken)
    {
        EnsureAuthenticatedWithRole();

        var cars = await _dbContext.Cars
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var today = _dateTimeProvider.TodayPlantLocal(string.Empty);
        var byStatus = cars
            .GroupBy(x => x.Status)
            .Select(x => new MetricCountDto { Name = x.Key.ToString(), Count = x.Count() })
            .OrderBy(x => x.Name)
            .ToArray();
        var bySeverity = cars
            .GroupBy(x => x.Severity)
            .Select(x => new MetricCountDto { Name = x.Key.ToString(), Count = x.Count() })
            .OrderBy(x => x.Name)
            .ToArray();

        return new CarDashboardDto
        {
            ByStatus = byStatus,
            BySeverity = bySeverity,
            OpenCount = cars.Count(x => x.Status != CarStatus.Closed && x.Status != CarStatus.Cancelled),
            OverdueCount = cars.Count(x => x.Status != CarStatus.Closed && x.Status != CarStatus.Cancelled && x.DueDate < today),
        };
    }

    public async Task<IReadOnlyCollection<CarLookupDto>> GetAssignableUsersAsync(CancellationToken cancellationToken)
    {
        EnsureAuthenticatedWithRole();

        var users = await _dbContext.Users
            .AsNoTracking()
            .Include(x => x.RoleAssignments)
            .Where(x => x.IsActive && x.RoleAssignments.Any(role => role.Role == CarRole.Owner || role.Role == CarRole.Approver))
            .OrderBy(x => x.DisplayName)
            .ToListAsync(cancellationToken);

        return users
            .Select(x => new CarLookupDto
            {
                Id = x.Id,
                Email = x.Email,
                DisplayName = x.DisplayName,
                Roles = x.RoleAssignments.Select(r => RoleNames.ToRoleName(r.Role)).OrderBy(r => r).ToArray(),
            })
            .ToArray();
    }

    public Task<CarMetadataDto> GetMetadataAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureAuthenticatedWithRole();

        return Task.FromResult(new CarMetadataDto
        {
            Statuses = Enum.GetNames<CarStatus>(),
            Severities = Enum.GetNames<CarSeverity>(),
            Sources = Enum.GetNames<CarSource>(),
            MinimumDueDate = _dateTimeProvider.TodayPlantLocal(string.Empty),
        });
    }

    private async Task<Car> LoadWritableCarAsync(Guid id, CancellationToken cancellationToken)
    {
        var car = await _dbContext.Cars
            .Include(x => x.AuditEntries)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (car is null)
        {
            throw new NotFoundException("CAR was not found.");
        }

        return car;
    }

    private async Task<NormalizedCarRequest> ValidateAndNormalizeAsync(CreateCarRequest request, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            errors["title"] = ["Title is required."];
        }

        if (string.IsNullOrWhiteSpace(request.Description))
        {
            errors["description"] = ["Description is required."];
        }

        if (string.IsNullOrWhiteSpace(request.Plant))
        {
            errors["plant"] = ["Plant is required."];
        }

        if (!Enum.TryParse<CarSource>(request.Source.Replace(" ", string.Empty), true, out var source))
        {
            errors["source"] = ["Source is invalid."];
        }

        if (!Enum.TryParse<CarSeverity>(request.Severity, true, out var severity))
        {
            errors["severity"] = ["Severity is invalid."];
        }

        if (request.OwnerId == Guid.Empty)
        {
            errors["ownerId"] = ["Owner is required."];
        }

        if (request.ApproverId == Guid.Empty)
        {
            errors["approverId"] = ["Approver is required."];
        }

        if (request.DueDate < _dateTimeProvider.TodayPlantLocal(request.Plant))
        {
            errors["dueDate"] = ["Due date cannot be in the past."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        var owner = await _dbContext.Users
            .Include(x => x.RoleAssignments)
            .FirstOrDefaultAsync(x => x.Id == request.OwnerId && x.IsActive, cancellationToken);
        var approver = await _dbContext.Users
            .Include(x => x.RoleAssignments)
            .FirstOrDefaultAsync(x => x.Id == request.ApproverId && x.IsActive, cancellationToken);

        if (owner is null)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["ownerId"] = ["Assigned owner was not found."],
            });
        }

        if (approver is null)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["approverId"] = ["Assigned approver was not found."],
            });
        }

        if (!owner.RoleAssignments.Any(x => x.Role is CarRole.Owner or CarRole.Approver))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["ownerId"] = ["Assigned owner must have Car.Owner or Car.Approver role."],
            });
        }

        if (!approver.RoleAssignments.Any(x => x.Role == CarRole.Approver))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["approverId"] = ["Assigned approver must have Car.Approver role."],
            });
        }

        return new NormalizedCarRequest(
            request.Title.Trim(),
            request.Description.Trim(),
            source,
            severity,
            request.Plant.Trim(),
            string.IsNullOrWhiteSpace(request.Line) ? null : request.Line.Trim(),
            string.IsNullOrWhiteSpace(request.PartNumber) ? null : request.PartNumber.Trim(),
            request.DueDate,
            request.OwnerId,
            request.ApproverId);
    }

    private Task<NormalizedCarRequest> ValidateAndNormalizeAsync(UpdateDraftCarRequest request, CancellationToken cancellationToken)
    {
        return ValidateAndNormalizeAsync(new CreateCarRequest
        {
            Title = request.Title,
            Description = request.Description,
            Source = request.Source,
            Severity = request.Severity,
            Plant = request.Plant,
            Line = request.Line,
            PartNumber = request.PartNumber,
            DueDate = request.DueDate,
            OwnerId = request.OwnerId,
            ApproverId = request.ApproverId,
        }, cancellationToken);
    }

    private static void ValidateOpenRequirements(Car car)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(car.Title))
        {
            errors["title"] = ["Title is required before opening the CAR."];
        }

        if (string.IsNullOrWhiteSpace(car.Description))
        {
            errors["description"] = ["Description is required before opening the CAR."];
        }

        if (string.IsNullOrWhiteSpace(car.Plant))
        {
            errors["plant"] = ["Plant is required before opening the CAR."];
        }

        if (car.OwnerId == Guid.Empty)
        {
            errors["ownerId"] = ["Owner is required before opening the CAR."];
        }

        if (car.ApproverId == Guid.Empty)
        {
            errors["approverId"] = ["Approver is required before opening the CAR."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }
    }

    private void EnsureInitiatorAccess()
    {
        EnsureAuthenticatedWithRole();

        if (!_currentUser.HasRole(RoleNames.Initiator) &&
            !_currentUser.HasRole(RoleNames.Owner) &&
            !_currentUser.HasRole(RoleNames.Approver))
        {
            throw new ForbiddenException("The signed-in user does not have a CAR role.");
        }
    }

    private void EnsureAuthenticatedWithRole()
    {
        if (!_currentUser.IsAuthenticated)
        {
            throw new AppException("Authentication is required.", HttpStatusCode.Unauthorized);
        }

        if (_currentUser.Roles.Count == 0)
        {
            throw new ForbiddenException("The signed-in user has no CAR role assignment.");
        }

        if (!RoleNames.HasAnyCarRole(_currentUser.Roles))
        {
            throw new ForbiddenException("The signed-in user does not have a CAR business role.");
        }
    }

    private static void EnsureRowVersion(Car car, string requestRowVersion)
    {
        var current = Convert.ToBase64String(car.RowVersion);
        if (!string.Equals(current, requestRowVersion, StringComparison.Ordinal))
        {
            throw new ConcurrencyException("This CAR was updated by another user. Reload and try again.");
        }
    }

    private async Task SaveWithConcurrencyHandlingAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyException("This CAR was updated by another user. Reload and try again.");
        }
    }

    private CarSummaryDto MapSummary(Car car, DateOnly today)
    {
        return new CarSummaryDto
        {
            Id = car.Id,
            Number = car.Number,
            Title = car.Title,
            Status = car.Status.ToString(),
            Severity = car.Severity.ToString(),
            Plant = car.Plant,
            Line = car.Line,
            DueDate = car.DueDate,
            OwnerName = car.Owner?.DisplayName ?? string.Empty,
            ApproverName = car.Approver?.DisplayName ?? string.Empty,
            IsOverdue = car.Status != CarStatus.Closed && car.Status != CarStatus.Cancelled && car.DueDate < today,
            RowVersion = Convert.ToBase64String(car.RowVersion),
        };
    }

    private CarDetailDto MapDetail(Car car)
    {
        var today = _dateTimeProvider.TodayPlantLocal(car.Plant);
        return new CarDetailDto
        {
            Id = car.Id,
            Number = car.Number,
            Title = car.Title,
            Description = car.Description,
            Source = car.Source.ToString(),
            Status = car.Status.ToString(),
            Severity = car.Severity.ToString(),
            Plant = car.Plant,
            Line = car.Line,
            DueDate = car.DueDate,
            OwnerName = car.Owner?.DisplayName ?? string.Empty,
            ApproverName = car.Approver?.DisplayName ?? string.Empty,
            IsOverdue = car.Status != CarStatus.Closed && car.Status != CarStatus.Cancelled && car.DueDate < today,
            RowVersion = Convert.ToBase64String(car.RowVersion),
            InitiatorId = car.InitiatorId,
            InitiatorName = car.Initiator?.DisplayName ?? string.Empty,
            OwnerId = car.OwnerId,
            ApproverId = car.ApproverId,
            History = car.AuditEntries
                .OrderByDescending(x => x.ChangedUtc)
                .Select(x => new CarHistoryDto
                {
                    Id = x.Id,
                    ActionType = x.ActionType,
                    Description = x.Description,
                    ChangedBy = x.ChangedByUserId ?? string.Empty,
                    ChangedUtc = x.ChangedUtc,
                    FromStatus = x.FromStatus,
                    ToStatus = x.ToStatus,
                })
                .ToArray(),
            CanEditDraft = car.Status == CarStatus.Draft && car.InitiatorId == _currentUser.UserId,
            CanOpen = car.Status == CarStatus.Draft && car.InitiatorId == _currentUser.UserId,
        };
    }
    private sealed record NormalizedCarRequest(
        string Title,
        string Description,
        CarSource Source,
        CarSeverity Severity,
        string Plant,
        string? Line,
        string? PartNumber,
        DateOnly DueDate,
        Guid OwnerId,
        Guid ApproverId);
}
