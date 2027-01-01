using System.ComponentModel.DataAnnotations;

namespace Mehia.Shared.DTOs;

/// <summary>Representa un cliente.</summary>
public sealed record ClienteResponse(int Id, int? UserId, string FullName, string? IdentityDocument, string Phone, string? Email, string? Address, DateTimeOffset RegisteredAt);
/// <summary>Datos para registrar un cliente.</summary>
public sealed record CreateClienteRequest
{
    [Range(1, int.MaxValue)] public int? UserId { get; init; }
    [Required, MaxLength(150)] public required string FullName { get; init; }
    [MaxLength(30)] public string? IdentityDocument { get; init; }
    [Required, MaxLength(20)] public required string Phone { get; init; }
    [EmailAddress, MaxLength(150)] public string? Email { get; init; }
    [MaxLength(300)] public string? Address { get; init; }
    public DateTimeOffset? RegisteredAt { get; init; }
}
/// <summary>Datos para actualizar un cliente.</summary>
public sealed record UpdateClienteRequest
{
    [Range(1, int.MaxValue)] public int? UserId { get; init; }
    [Required, MaxLength(150)] public required string FullName { get; init; }
    [MaxLength(30)] public string? IdentityDocument { get; init; }
    [Required, MaxLength(20)] public required string Phone { get; init; }
    [EmailAddress, MaxLength(150)] public string? Email { get; init; }
    [MaxLength(300)] public string? Address { get; init; }
    /// <summary>Si se omite, se conserva la fecha de registro original.</summary>
    public DateTimeOffset? RegisteredAt { get; init; }
}

/// <summary>Representa un proveedor.</summary>
public sealed record ProveedorResponse(int Id, string CompanyName, string? ContactName, string? Rnc, string Phone, string? Email, string? Address, bool Active);
/// <summary>Datos para crear un proveedor.</summary>
public sealed record CreateProveedorRequest
{
    [Required, MaxLength(150)] public required string CompanyName { get; init; }
    [MaxLength(150)] public string? ContactName { get; init; }
    [MaxLength(20)] public string? Rnc { get; init; }
    [Required, MaxLength(20)] public required string Phone { get; init; }
    [EmailAddress, MaxLength(150)] public string? Email { get; init; }
    [MaxLength(300)] public string? Address { get; init; }
    public bool Active { get; init; } = true;
}
/// <summary>Datos para actualizar un proveedor.</summary>
public sealed record UpdateProveedorRequest
{
    [Required, MaxLength(150)] public required string CompanyName { get; init; }
    [MaxLength(150)] public string? ContactName { get; init; }
    [MaxLength(20)] public string? Rnc { get; init; }
    [Required, MaxLength(20)] public required string Phone { get; init; }
    [EmailAddress, MaxLength(150)] public string? Email { get; init; }
    [MaxLength(300)] public string? Address { get; init; }
    public bool Active { get; init; }
}

/// <summary>Representa un rol de acceso.</summary>
public sealed record RoleResponse(int Id, string Name, string? Description);
/// <summary>Datos para crear un rol.</summary>
public sealed record CreateRoleRequest
{
    [Required, MaxLength(50)] public required string Name { get; init; }
    [MaxLength(200)] public string? Description { get; init; }
}
/// <summary>Datos para actualizar un rol.</summary>
public sealed record UpdateRoleRequest
{
    [Required, MaxLength(50)] public required string Name { get; init; }
    [MaxLength(200)] public string? Description { get; init; }
}

/// <summary>Representa un usuario sin exponer su hash de contraseña.</summary>
public sealed record UsuarioResponse(int Id, int RoleId, string FullName, string Email, string? Phone, bool Active, DateTimeOffset CreatedAt);
/// <summary>Datos para crear un usuario; la contraseña se almacena como hash.</summary>
public sealed record CreateUsuarioRequest
{
    [Range(1, int.MaxValue)] public required int RoleId { get; init; }
    [Required, MaxLength(150)] public required string FullName { get; init; }
    [Required, EmailAddress, MaxLength(150)] public required string Email { get; init; }
    [Required, MinLength(12), MaxLength(128)] public required string Password { get; init; }
    [MaxLength(20)] public string? Phone { get; init; }
    public bool Active { get; init; } = true;
}
/// <summary>Datos para actualizar un usuario; la contraseña nueva es opcional.</summary>
public sealed record UpdateUsuarioRequest
{
    [Range(1, int.MaxValue)] public required int RoleId { get; init; }
    [Required, MaxLength(150)] public required string FullName { get; init; }
    [Required, EmailAddress, MaxLength(150)] public required string Email { get; init; }
    [MinLength(12), MaxLength(128)] public string? NewPassword { get; init; }
    [MaxLength(20)] public string? Phone { get; init; }
    public bool Active { get; init; }
}
