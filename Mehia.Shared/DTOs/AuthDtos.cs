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

/// <summary>Respuesta de autenticación con token JWT.</summary>
public sealed record AuthResponse(string AccessToken, DateTimeOffset ExpiresAt, int UserId, string FullName, string Email, string Role);
