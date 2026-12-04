using CAR.Application.Common.Abstractions;

namespace CAR.Infrastructure.Common;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;

    public DateOnly TodayPlantLocal(string plant)
    {
        return DateOnly.FromDateTime(DateTime.UtcNow);
    }
}
