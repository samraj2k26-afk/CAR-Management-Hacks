using CAR.Application.Common.Abstractions;
using CAR.Domain.Numbering;
using Microsoft.EntityFrameworkCore;

namespace CAR.Infrastructure.Cars;

public sealed class CarNumberGenerator : ICarNumberGenerator
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public CarNumberGenerator(IApplicationDbContext dbContext, IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<string> GenerateNextAsync(CancellationToken cancellationToken)
    {
        var year = _dateTimeProvider.UtcNow.Year;
        var sequence = await _dbContext.CarNumberSequences
            .FirstOrDefaultAsync(x => x.Year == year, cancellationToken);

        if (sequence is null)
        {
            sequence = new CarNumberSequence(year, 0);
            _dbContext.CarNumberSequences.Add(sequence);
        }

        var value = sequence.Increment();
        return $"CAR-{year}-{value:0000}";
    }
}
