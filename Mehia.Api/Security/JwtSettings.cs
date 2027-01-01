namespace Mehia.Api.Security;

public sealed record JwtSettings(string Key, string Issuer, string Audience, int ExpirationMinutes);

public sealed record LoginSecuritySettings(
    int MaxFailedAttempts,
    TimeSpan LockoutDuration,
    TimeSpan RefreshTokenLifetime,
    int LoginPermitLimit,
    TimeSpan LoginWindow);
