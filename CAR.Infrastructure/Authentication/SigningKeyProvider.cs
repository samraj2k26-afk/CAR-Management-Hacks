using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace CAR.Infrastructure.Authentication;

public sealed class SigningKeyProvider
{
    public SigningKeyProvider(IConfiguration configuration)
    {
        var configuredKey = configuration["Jwt:SigningKey"];
        if (!string.IsNullOrWhiteSpace(configuredKey))
        {
            SecurityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuredKey));
            return;
        }

        var generatedKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        SecurityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(generatedKey));
    }

    public SymmetricSecurityKey SecurityKey { get; }
}
