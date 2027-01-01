using Mehia.Api.Security;
using Mehia.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Mehia.Api.Controller;

[ApiController]
[Route("api/auth")]
[Tags("Auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    [EnableRateLimiting(AuthorizationPolicies.LoginRateLimit)]
    [EndpointSummary("Inicia sesión y devuelve un token JWT y un refresh token")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status423Locked)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await authService.LoginAsync(request, ct);
        return result.Status switch
        {
            LoginStatus.Success => Ok(result.Response),
            LoginStatus.Locked => Problem(
                title: "Cuenta bloqueada",
                detail: "Demasiados intentos fallidos. Intente de nuevo más tarde.",
                statusCode: StatusCodes.Status423Locked),
            _ => Unauthorized()
        };
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    [EnableRateLimiting(AuthorizationPolicies.LoginRateLimit)]
    [EndpointSummary("Renueva el token JWT usando un refresh token de un solo uso")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshTokenRequest request, CancellationToken ct) =>
        await authService.RefreshAsync(request, ct) is { } response ? Ok(response) : Unauthorized();

    [Authorize]
    [HttpPost("logout")]
    [EndpointSummary("Revoca un refresh token")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Logout(RefreshTokenRequest request)
    {
        authService.RevokeRefreshToken(request.RefreshToken);
        return NoContent();
    }
}
