using System.ComponentModel.DataAnnotations;

namespace Mehia.Shared.DTOs;

/// <summary>Credenciales para iniciar sesión.</summary>
public sealed record LoginRequest
{
    [Required, EmailAddress, MaxLength(150)]
    public required string Email { get; init; }

    [Required, MinLength(1), MaxLength(128)]
    public required string Password { get; init; }
}

/// <summary>Respuesta de autenticación con token JWT y token de refresco.</summary>
public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    int UserId,
    string FullName,
    string Email,
    string Role,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);

/// <summary>Token de refresco para renovar o revocar la sesión.</summary>
public sealed record RefreshTokenRequest
{
    [Required] public required string RefreshToken { get; init; }
}
