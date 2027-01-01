using System.Security.Cryptography;
using System.Text;
using Mehia.Infrastructure.Data;
using Mehia.Infrastructure.Models;
using Mehia.Shared.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Mehia.Api.Security;

public sealed class AuthService(
    IDbContextFactory<DB_MehiaDbContext> contextFactory,
    JwtTokenService jwtTokenService,
    ILoginLockoutStore lockoutStore,
    IRefreshTokenStore refreshTokenStore,
    LoginSecuritySettings securitySettings,
    ILogger<AuthService> logger) : IAuthService
{
    private readonly PasswordHasher<Usuario> _passwordHasher = new();

    public async Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var now = DateTimeOffset.UtcNow;

        if (lockoutStore.IsLocked(email, now))
        {
            logger.LogWarning("Intento de login bloqueado por demasiados fallos: {Email}", email);
            return new LoginResult(LoginStatus.Locked);
        }

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var usuario = await db.Usuarios
            .AsNoTracking()
            .Include(u => u.IdRolNavigation)
            .FirstOrDefaultAsync(u => u.Email == email && u.Activo, cancellationToken);

        var verification = usuario is null
            ? PasswordVerificationResult.Failed
            : _passwordHasher.VerifyHashedPassword(usuario, usuario.Passwordhash, request.Password);

        if (usuario is null || verification == PasswordVerificationResult.Failed)
        {
            lockoutStore.RecordFailedAttempt(email, securitySettings, now);
            return new LoginResult(LoginStatus.InvalidCredentials);
        }

        lockoutStore.Reset(email);
        return new LoginResult(LoginStatus.Success, IssueTokens(usuario));
    }

    public async Task<AuthResponse?> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return null;

        if (!refreshTokenStore.TryConsume(HashToken(request.RefreshToken), out var entry) ||
            entry.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            return null;
        }

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var usuario = await db.Usuarios
            .AsNoTracking()
            .Include(u => u.IdRolNavigation)
            .FirstOrDefaultAsync(u => u.IdUsuario == entry.UserId && u.Activo, cancellationToken);

        return usuario is null ? null : IssueTokens(usuario);
    }

    public void RevokeRefreshToken(string? refreshToken)
    {
        if (!string.IsNullOrWhiteSpace(refreshToken))
            refreshTokenStore.Revoke(HashToken(refreshToken));
    }

    private AuthResponse IssueTokens(Usuario usuario)
    {
        var roleName = usuario.IdRolNavigation?.Nombre ?? "Usuario";
        var (accessToken, expiresAt) = jwtTokenService.CreateToken(
            usuario.IdUsuario, usuario.Email, usuario.Nombrecompleto, roleName);

        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
        var refreshExpiresAt = DateTimeOffset.UtcNow.Add(securitySettings.RefreshTokenLifetime);
        refreshTokenStore.Store(HashToken(refreshToken), new RefreshTokenEntry(usuario.IdUsuario, refreshExpiresAt));

        return new AuthResponse(
            accessToken, expiresAt, usuario.IdUsuario, usuario.Nombrecompleto,
            usuario.Email, roleName, refreshToken, refreshExpiresAt);
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
