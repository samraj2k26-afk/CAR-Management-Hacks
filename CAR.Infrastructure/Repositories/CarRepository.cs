using System.Data;
using CAR.Application.Contracts;
using CAR.Application.Exceptions;
using CAR.Application.Interfaces;
using CAR.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CAR.Infrastructure.Repositories;

public sealed class CarRepository(CarDbContext dbContext) : ICarRepository
{
    public async Task<PagedResult<Car>> SearchAsync(
        CarListQuery query,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        IQueryable<Car> cars = dbContext.Cars.AsNoTracking();

        if (query.Status is not null &&
            Enum.TryParse<CarStatus>(query.Status, ignoreCase: true, out var status))
        {
            cars = cars.Where(car => car.Status == status);
        }

        if (query.SeverityId is not null)
        {
            cars = cars.Where(car => car.SeverityId == query.SeverityId);
        }

        if (query.PlantId is not null)
        {
            cars = cars.Where(car => car.PlantId == query.PlantId);
        }

        if (query.OwnerUserId is not null)
        {
            cars = cars.Where(car => car.OwnerUserId == query.OwnerUserId);
        }

        if (query.Overdue == true)
        {
            cars = cars.Where(car =>
                car.DueDate < today &&
                car.Status != CarStatus.Closed &&
                car.Status != CarStatus.Cancelled);
        }
        else if (query.Overdue == false)
        {
            cars = cars.Where(car =>
                car.DueDate == null ||
                car.DueDate >= today ||
                car.Status == CarStatus.Closed ||
                car.Status == CarStatus.Cancelled);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            cars = cars.Where(car =>
                car.CarNumber.Contains(search) ||
                car.Title.Contains(search) ||
                (car.PartNumber != null && car.PartNumber.Contains(search)));
        }

        cars = query.SortBy?.ToLowerInvariant() switch
        {
            "duedate" => query.Descending
                ? cars.OrderByDescending(car => car.DueDate).ThenBy(car => car.Id)
                : cars.OrderBy(car => car.DueDate).ThenBy(car => car.Id),
            "createddate" or "createdutc" => query.Descending
                ? cars.OrderByDescending(car => car.CreatedUtc).ThenBy(car => car.Id)
                : cars.OrderBy(car => car.CreatedUtc).ThenBy(car => car.Id),
            _ => query.Descending
                ? cars.OrderByDescending(car => car.CreatedUtc).ThenBy(car => car.Id)
                : cars.OrderBy(car => car.CreatedUtc).ThenBy(car => car.Id)
        };

        var totalCount = await cars.CountAsync(cancellationToken);
        var items = await cars
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToArrayAsync(cancellationToken);

        return new PagedResult<Car>(items, query.Page, query.PageSize, totalCount);
    }

    public Task<Car?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Cars.SingleOrDefaultAsync(car => car.Id == id, cancellationToken);

    public Task<bool> IsActiveUserInRoleAsync(
        Guid userId,
        string role,
        CancellationToken cancellationToken) =>
        (from user in dbContext.Users
         join userRole in dbContext.UserRoles on user.Id equals userRole.UserId
         join appRole in dbContext.Roles on userRole.RoleId equals appRole.Id
         where user.Id == userId && user.IsActive && appRole.Name == role
         select user.Id).AnyAsync(cancellationToken);

    public async Task<bool> IsValidDraftReferencesAsync(
        CreateCarRequest request,
        CancellationToken cancellationToken)
    {
        return await IsValidReferenceValuesAsync(
            request.SourceId,
            request.SeverityId,
            request.PlantId,
            request.ProductionLineId,
            cancellationToken);
    }

    public async Task<bool> IsValidDraftReferencesAsync(
        UpdateCarRequest request,
        CancellationToken cancellationToken)
    {
        return await IsValidReferenceValuesAsync(
            request.SourceId,
            request.SeverityId,
            request.PlantId,
            request.ProductionLineId,
            cancellationToken);
    }

    public async Task<Car> CreateAsync(
        Car car,
        CarAudit audit,
        int year,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var scopeKey = $"CAR:{year}";
        var counter = await dbContext.CarNumberCounters
            .FromSqlInterpolated(
                $"SELECT * FROM [dbo].[CarNumberCounters] WITH (UPDLOCK, HOLDLOCK) WHERE [ScopeKey] = {scopeKey}")
            .SingleOrDefaultAsync(cancellationToken);

        if (counter is null)
        {
            counter = new CarNumberCounter
            {
                ScopeKey = scopeKey,
                CurrentYear = year,
                LastNumber = 1,
                ModifiedUtc = car.CreatedUtc
            };
            dbContext.CarNumberCounters.Add(counter);
        }
        else
        {
            counter.CurrentYear = year;
            counter.LastNumber++;
            counter.ModifiedUtc = car.CreatedUtc;
        }

        car.CarNumber = $"CAR-{year:D4}-{counter.LastNumber:D4}";
        dbContext.Cars.Add(car);
        dbContext.CarAudits.Add(audit);

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return car;
    }

    public async Task SaveAsync(
        Car car,
        byte[] expectedVersion,
        CarAudit audit,
        CancellationToken cancellationToken)
    {
        dbContext.Entry(car).Property(entity => entity.Version).OriginalValue = expectedVersion;
        dbContext.CarAudits.Add(audit);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw CarOperationException.Conflict(
                "This CAR changed since you loaded it. Reload the CAR and retry your change.");
        }
    }

    public async Task ValidateVersionAsync(
        Car car,
        byte[] expectedVersion,
        CancellationToken cancellationToken)
    {
        var currentVersion = await dbContext.Cars
            .AsNoTracking()
            .Where(entity => entity.Id == car.Id)
            .Select(entity => entity.Version)
            .SingleAsync(cancellationToken);

        if (!currentVersion.SequenceEqual(expectedVersion))
        {
            throw CarOperationException.Conflict(
                "This CAR changed since you loaded it. Reload the CAR and retry your change.");
        }
    }

    public async Task<IReadOnlyList<CarAudit>> GetHistoryAsync(
        Guid carId,
        CancellationToken cancellationToken) =>
        await dbContext.CarAudits
            .AsNoTracking()
            .Where(audit => audit.CarId == carId)
            .OrderByDescending(audit => audit.OccurredUtc)
            .ToArrayAsync(cancellationToken);

    public async Task<DashboardSummary> GetDashboardAsync(
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var byStatus = await dbContext.Cars
            .AsNoTracking()
            .GroupBy(car => car.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.Status.ToString(), item => item.Count, cancellationToken);

        var bySeverity = await (
                from car in dbContext.Cars.AsNoTracking()
                join severity in dbContext.Severities.AsNoTracking() on car.SeverityId equals severity.Id
                group car by severity.Name
                into severityCars
                select new { Severity = severityCars.Key, Count = severityCars.Count() })
            .ToDictionaryAsync(item => item.Severity, item => item.Count, cancellationToken);

        var overdueCount = await dbContext.Cars
            .AsNoTracking()
            .CountAsync(car =>
                car.DueDate < today &&
                car.Status != CarStatus.Closed &&
                car.Status != CarStatus.Cancelled,
                cancellationToken);

        return new DashboardSummary(byStatus, bySeverity, overdueCount);
    }

    public async Task<ReferenceData> GetReferencesAsync(
        Guid? plantId,
        CancellationToken cancellationToken)
    {
        var plants = await dbContext.Plants
            .AsNoTracking()
            .Where(plant => plant.IsActive)
            .OrderBy(plant => plant.Name)
            .Select(plant => new ReferenceItem(
                plant.Id.ToString(),
                plant.Code,
                plant.Name,
                plant.IsActive,
                plant.TimeZoneId,
                null))
            .ToArrayAsync(cancellationToken);

        var linesQuery = dbContext.ProductionLines
            .AsNoTracking()
            .Where(line => line.IsActive);
        if (plantId is not null)
        {
            linesQuery = linesQuery.Where(line => line.PlantId == plantId);
        }
        var lines = await linesQuery
            .OrderBy(line => line.Name)
            .Select(line => new ReferenceItem(
                line.Id.ToString(),
                line.Code,
                line.Name,
                line.IsActive,
                null,
                null))
            .ToArrayAsync(cancellationToken);

        var sources = await dbContext.CarSources
            .AsNoTracking()
            .Where(source => source.IsActive)
            .OrderBy(source => source.Name)
            .Select(source => new ReferenceItem(
                source.Id.ToString(),
                null,
                source.Name,
                source.IsActive,
                null,
                null))
            .ToArrayAsync(cancellationToken);

        var severities = await dbContext.Severities
            .AsNoTracking()
            .Where(severity => severity.IsActive)
            .OrderBy(severity => severity.SortOrder)
            .Select(severity => new ReferenceItem(
                severity.Id.ToString(),
                null,
                severity.Name,
                severity.IsActive,
                null,
                severity.SortOrder))
            .ToArrayAsync(cancellationToken);

        return new ReferenceData(plants, lines, sources, severities);
    }

    private async Task<bool> IsValidReferenceValuesAsync(
        int sourceId,
        int severityId,
        Guid plantId,
        Guid? productionLineId,
        CancellationToken cancellationToken)
    {
        var validSource = await dbContext.CarSources
            .AnyAsync(source => source.Id == sourceId && source.IsActive, cancellationToken);
        var validSeverity = await dbContext.Severities
            .AnyAsync(severity => severity.Id == severityId && severity.IsActive, cancellationToken);
        var validPlant = await dbContext.Plants
            .AnyAsync(plant => plant.Id == plantId && plant.IsActive, cancellationToken);

        if (!validSource || !validSeverity || !validPlant)
        {
            return false;
        }

        return productionLineId is null ||
               await dbContext.ProductionLines.AnyAsync(
                   line => line.Id == productionLineId && line.PlantId == plantId && line.IsActive,
                   cancellationToken);
    }
}
