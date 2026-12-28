using Mehia.Domain.Exceptions;
using Mehia.Infrastructure.Data;
using Mehia.Infrastructure.Models;
using Mehia.Shared.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Mehia.Application.Services;

public sealed class IdentityService(IDbContextFactory<DB_MehiaDbContext> contextFactory) : IIdentityService
{
    private readonly PasswordHasher<Usuario> _passwordHasher = new();

    #region Roles

    public async Task<IReadOnlyList<RoleResponse>> GetRolesAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var roles = await dbContext.Roles
            .AsNoTracking()
            .OrderBy(r => r.Nombre)
            .ToListAsync(cancellationToken);

        return roles.Select(ToRoleResponse).ToList();
    }

    public async Task<RoleResponse?> GetRoleByIdAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var role = await dbContext.Roles
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.IdRol == id, cancellationToken);

        return role is null ? null : ToRoleResponse(role);
    }

    public async Task<RoleResponse> CreateRoleAsync(CreateRoleRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var role = new Role
        {
            Nombre = request.Name.Trim(),
            Descripcion = request.Description?.Trim()
        };

        dbContext.Roles.Add(role);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToRoleResponse(role);
    }

    public async Task<RoleResponse> UpdateRoleAsync(int id, UpdateRoleRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var role = await dbContext.Roles
            .FirstOrDefaultAsync(r => r.IdRol == id, cancellationToken)
            ?? throw new NotFoundDomainException("El rol no existe.");

        role.Nombre = request.Name.Trim();
        role.Descripcion = request.Description?.Trim();

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToRoleResponse(role);
    }

    public async Task DeleteRoleAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var role = await dbContext.Roles
            .FirstOrDefaultAsync(r => r.IdRol == id, cancellationToken)
            ?? throw new NotFoundDomainException("El rol no existe.");

        dbContext.Roles.Remove(role);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    #endregion

    #region Usuarios

    public async Task<IReadOnlyList<UsuarioResponse>> GetUsuariosAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var usuarios = await dbContext.Usuarios
            .AsNoTracking()
            .OrderBy(u => u.Nombrecompleto)
            .ToListAsync(cancellationToken);

        return usuarios.Select(ToUsuarioResponse).ToList();
    }

    public async Task<UsuarioResponse?> GetUsuarioByIdAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var usuario = await dbContext.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.IdUsuario == id, cancellationToken);

        return usuario is null ? null : ToUsuarioResponse(usuario);
    }

    public async Task<UsuarioResponse> CreateUsuarioAsync(CreateUsuarioRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        await EnsureRoleExistsAsync(dbContext, request.RoleId, cancellationToken);

        var usuario = new Usuario
        {
            IdRol = request.RoleId,
            Nombrecompleto = request.FullName.Trim(),
            Email = request.Email.Trim().ToLowerInvariant(),
            Telefono = request.Phone?.Trim(),
            Activo = request.Active,
            Fechacreacion = DateTime.UtcNow
        };
        usuario.Passwordhash = _passwordHasher.HashPassword(usuario, request.Password);

        dbContext.Usuarios.Add(usuario);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToUsuarioResponse(usuario);
    }

    public async Task<UsuarioResponse> UpdateUsuarioAsync(int id, UpdateUsuarioRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var usuario = await dbContext.Usuarios
            .FirstOrDefaultAsync(u => u.IdUsuario == id, cancellationToken)
            ?? throw new NotFoundDomainException("El usuario no existe.");

        await EnsureRoleExistsAsync(dbContext, request.RoleId, cancellationToken);

        usuario.IdRol = request.RoleId;
        usuario.Nombrecompleto = request.FullName.Trim();
        usuario.Email = request.Email.Trim().ToLowerInvariant();
        usuario.Telefono = request.Phone?.Trim();
        usuario.Activo = request.Active;

        if (!string.IsNullOrWhiteSpace(request.NewPassword))
        {
            usuario.Passwordhash = _passwordHasher.HashPassword(usuario, request.NewPassword);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToUsuarioResponse(usuario);
    }

    public async Task DeleteUsuarioAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var usuario = await dbContext.Usuarios
            .FirstOrDefaultAsync(u => u.IdUsuario == id, cancellationToken)
            ?? throw new NotFoundDomainException("El usuario no existe.");

        dbContext.Usuarios.Remove(usuario);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    #endregion

    #region Clientes

    public async Task<IReadOnlyList<ClienteResponse>> GetClientesAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var clientes = await dbContext.Clientes
            .AsNoTracking()
            .OrderBy(c => c.Nombrecompleto)
            .ToListAsync(cancellationToken);

        return clientes.Select(ToClienteResponse).ToList();
    }

    public async Task<ClienteResponse?> GetClienteByIdAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var cliente = await dbContext.Clientes
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.IdCliente == id, cancellationToken);

        return cliente is null ? null : ToClienteResponse(cliente);
    }

    public async Task<ClienteResponse> CreateClienteAsync(CreateClienteRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        if (request.UserId.HasValue)
        {
            await EnsureUsuarioExistsAsync(dbContext, request.UserId.Value, cancellationToken);
        }

        var cliente = new Cliente
        {
            IdUsuario = request.UserId,
            Nombrecompleto = request.FullName.Trim(),
            Documentoidentidad = request.IdentityDocument?.Trim(),
            Telefono = request.Phone.Trim(),
            Email = request.Email?.Trim(),
            Direccion = request.Address?.Trim(),
            Fecharegistro = (request.RegisteredAt ?? DateTimeOffset.UtcNow).UtcDateTime
        };

        dbContext.Clientes.Add(cliente);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToClienteResponse(cliente);
    }

    public async Task<ClienteResponse> UpdateClienteAsync(int id, UpdateClienteRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var cliente = await dbContext.Clientes
            .FirstOrDefaultAsync(c => c.IdCliente == id, cancellationToken)
            ?? throw new NotFoundDomainException("El cliente no existe.");

        if (request.UserId.HasValue)
        {
            await EnsureUsuarioExistsAsync(dbContext, request.UserId.Value, cancellationToken);
        }

        cliente.IdUsuario = request.UserId;
        cliente.Nombrecompleto = request.FullName.Trim();
        cliente.Documentoidentidad = request.IdentityDocument?.Trim();
        cliente.Telefono = request.Phone.Trim();
        cliente.Email = request.Email?.Trim();
        cliente.Direccion = request.Address?.Trim();
        cliente.Fecharegistro = request.RegisteredAt.UtcDateTime;

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToClienteResponse(cliente);
    }

    public async Task DeleteClienteAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var cliente = await dbContext.Clientes
            .FirstOrDefaultAsync(c => c.IdCliente == id, cancellationToken)
            ?? throw new NotFoundDomainException("El cliente no existe.");

        dbContext.Clientes.Remove(cliente);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    #endregion

    #region Proveedores

    public async Task<IReadOnlyList<ProveedorResponse>> GetProveedoresAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var proveedores = await dbContext.Proveedores
            .AsNoTracking()
            .OrderBy(p => p.Nombreempresa)
            .ToListAsync(cancellationToken);

        return proveedores.Select(ToProveedorResponse).ToList();
    }

    public async Task<ProveedorResponse?> GetProveedorByIdAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var proveedor = await dbContext.Proveedores
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.IdProveedor == id, cancellationToken);

        return proveedor is null ? null : ToProveedorResponse(proveedor);
    }

    public async Task<ProveedorResponse> CreateProveedorAsync(CreateProveedorRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var proveedor = new Proveedore
        {
            Nombreempresa = request.CompanyName.Trim(),
            Contactonombre = request.ContactName?.Trim(),
            Rnc = request.Rnc?.Trim(),
            Telefono = request.Phone.Trim(),
            Email = request.Email?.Trim(),
            Direccion = request.Address?.Trim(),
            Activo = request.Active
        };

        dbContext.Proveedores.Add(proveedor);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToProveedorResponse(proveedor);
    }

    public async Task<ProveedorResponse> UpdateProveedorAsync(int id, UpdateProveedorRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var proveedor = await dbContext.Proveedores
            .FirstOrDefaultAsync(p => p.IdProveedor == id, cancellationToken)
            ?? throw new NotFoundDomainException("El proveedor no existe.");

        proveedor.Nombreempresa = request.CompanyName.Trim();
        proveedor.Contactonombre = request.ContactName?.Trim();
        proveedor.Rnc = request.Rnc?.Trim();
        proveedor.Telefono = request.Phone.Trim();
        proveedor.Email = request.Email?.Trim();
        proveedor.Direccion = request.Address?.Trim();
        proveedor.Activo = request.Active;

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToProveedorResponse(proveedor);
    }

    public async Task DeleteProveedorAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var proveedor = await dbContext.Proveedores
            .FirstOrDefaultAsync(p => p.IdProveedor == id, cancellationToken)
            ?? throw new NotFoundDomainException("El proveedor no existe.");

        dbContext.Proveedores.Remove(proveedor);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    #endregion

    private static async Task EnsureRoleExistsAsync(DB_MehiaDbContext dbContext, int roleId, CancellationToken cancellationToken)
    {
        var exists = await dbContext.Roles.AnyAsync(r => r.IdRol == roleId, cancellationToken);
        if (!exists)
        {
            throw new NotFoundDomainException("El rol especificado no existe.");
        }
    }

    private static async Task EnsureUsuarioExistsAsync(DB_MehiaDbContext dbContext, int usuarioId, CancellationToken cancellationToken)
    {
        var exists = await dbContext.Usuarios.AnyAsync(u => u.IdUsuario == usuarioId, cancellationToken);
        if (!exists)
        {
            throw new NotFoundDomainException("El usuario especificado no existe.");
        }
    }

    private static RoleResponse ToRoleResponse(Role role) =>
        new(role.IdRol, role.Nombre, role.Descripcion);

    private static UsuarioResponse ToUsuarioResponse(Usuario usuario) =>
        new(
            usuario.IdUsuario,
            usuario.IdRol,
            usuario.Nombrecompleto,
            usuario.Email,
            usuario.Telefono,
            usuario.Activo,
            new DateTimeOffset(DateTime.SpecifyKind(usuario.Fechacreacion, DateTimeKind.Utc)));

    private static ClienteResponse ToClienteResponse(Cliente cliente) =>
        new(
            cliente.IdCliente,
            cliente.IdUsuario,
            cliente.Nombrecompleto,
            cliente.Documentoidentidad,
            cliente.Telefono,
            cliente.Email,
            cliente.Direccion,
            new DateTimeOffset(DateTime.SpecifyKind(cliente.Fecharegistro, DateTimeKind.Utc)));

    private static ProveedorResponse ToProveedorResponse(Proveedore proveedor) =>
        new(
            proveedor.IdProveedor,
            proveedor.Nombreempresa,
            proveedor.Contactonombre,
            proveedor.Rnc,
            proveedor.Telefono,
            proveedor.Email,
            proveedor.Direccion,
            proveedor.Activo);
}
