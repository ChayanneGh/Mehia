using Mehia.Shared.DTOs;

namespace Mehia.Api.Security;

public enum LoginStatus
{
    Success,
    InvalidCredentials,
    Locked
}

public sealed record LoginResult(LoginStatus Status, AuthResponse? Response = null);

public interface IAuthService
{
    Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<AuthResponse?> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken);
    void RevokeRefreshToken(string? refreshToken);
}
