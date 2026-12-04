namespace CAR.Application.Common.Abstractions;

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
    DateOnly TodayPlantLocal(string plant);
}
