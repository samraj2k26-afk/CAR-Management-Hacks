namespace CAR.Application.Interfaces;

public interface ICurrentActor
{
    Guid UserId { get; }
    string? CorrelationId { get; }
    bool IsInRole(string role);
}
