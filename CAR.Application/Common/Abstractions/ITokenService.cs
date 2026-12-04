namespace CAR.Application.Common.Abstractions;

public interface ITokenService
{
    string CreateToken(Guid userId, string email, IEnumerable<string> roles);
}
