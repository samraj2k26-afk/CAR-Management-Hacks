namespace CAR.Application.Common.Abstractions;

public interface ICarNumberGenerator
{
    Task<string> GenerateNextAsync(CancellationToken cancellationToken);
}
