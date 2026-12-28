using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Mehia.Api.Security;

public sealed class JwtTokenService(IConfiguration configuration)
{
    public (string Token, DateTimeOffset ExpiresAt) CreateToken(int userId, string email, string fullName, string role)
    {
        var key = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Falta la configuración 'Jwt:Key'.");
        if (key.Length < 32)
        {
            throw new InvalidOperationException("La clave 'Jwt:Key' debe tener al menos 32 caracteres.");
        }

        var issuer = configuration["Jwt:Issuer"] ?? "Mehia.Api";
        var audience = configuration["Jwt:Audience"] ?? "Mehia.Client";
        var expirationMinutes = configuration.GetValue<int?>("Jwt:ExpirationMinutes") ?? 120;

        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(expirationMinutes);
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim(ClaimTypes.Name, fullName),
            new Claim(ClaimTypes.Role, role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
