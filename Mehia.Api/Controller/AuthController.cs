using Mehia.Api.Security;
using Mehia.Infrastructure.Data;
using Mehia.Infrastructure.Models;
using Mehia.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mehia.Api.Controller;

[ApiController]
[Route("api/auth")]
[Tags("Auth")]
public sealed class AuthController(
    IDbContextFactory<DB_MehiaDbContext> contextFactory,
    JwtTokenService jwtTokenService) : ControllerBase
{
    private readonly PasswordHasher<Usuario> _passwordHasher = new();

    [AllowAnonymous]
    [HttpPost("login")]
    [EndpointSummary("Inicia sesión y devuelve un token JWT")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        await using var db = await contextFactory.CreateDbContextAsync(ct);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var usuario = await db.Usuarios
            .AsNoTracking()
            .Include(u => u.IdRolNavigation)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail && u.Activo, ct);

        if (usuario is null)
        {
            return Unauthorized();
        }

        var verification = _passwordHasher.VerifyHashedPassword(usuario, usuario.Passwordhash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            return Unauthorized();
        }

        var roleName = usuario.IdRolNavigation?.Nombre ?? "Usuario";
        var (token, expiresAt) = jwtTokenService.CreateToken(usuario.IdUsuario, usuario.Email, usuario.Nombrecompleto, roleName);

        return Ok(new AuthResponse(token, expiresAt, usuario.IdUsuario, usuario.Nombrecompleto, usuario.Email, roleName));
    }
}
