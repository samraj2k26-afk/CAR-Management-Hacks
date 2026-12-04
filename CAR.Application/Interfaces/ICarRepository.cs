using CAR.Application.Contracts;
using CAR.Domain.Entities;

namespace CAR.Application.Interfaces;

public interface ICarRepository
{
    Task<PagedResult<Car>> SearchAsync(CarListQuery query, DateOnly today, CancellationToken cancellationToken);
    Task<Car?> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> IsActiveUserInRoleAsync(Guid userId, string role, CancellationToken cancellationToken);
    Task<bool> IsValidDraftReferencesAsync(CreateCarRequest request, CancellationToken cancellationToken);
    Task<bool> IsValidDraftReferencesAsync(UpdateCarRequest request, CancellationToken cancellationToken);
    Task<Car> CreateAsync(Car car, CarAudit audit, int year, CancellationToken cancellationToken);
    Task SaveAsync(Car car, byte[] expectedVersion, CarAudit audit, CancellationToken cancellationToken);
    Task ValidateVersionAsync(Car car, byte[] expectedVersion, CancellationToken cancellationToken);
    Task<IReadOnlyList<CarAudit>> GetHistoryAsync(Guid carId, CancellationToken cancellationToken);
    Task<DashboardSummary> GetDashboardAsync(DateOnly today, CancellationToken cancellationToken);
    Task<ReferenceData> GetReferencesAsync(Guid? plantId, CancellationToken cancellationToken);
}
