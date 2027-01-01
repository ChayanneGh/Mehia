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

    public async Task<PagedResult<RoleResponse>> GetRolesAsync(PagedRequest page, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.Roles.AsNoTracking().OrderBy(r => r.Nombre);
        var total = await query.CountAsync(cancellationToken);
        var items = (await query.Skip((page.NormalizedPage - 1) * page.NormalizedPageSize).Take(page.NormalizedPageSize).ToListAsync(cancellationToken))
            .Select(ToRoleResponse).ToList();
        return new PagedResult<RoleResponse>(items, page.NormalizedPage, page.NormalizedPageSize, total);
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
        var name = request.Name.Trim();
        await EnsureRoleNameIsUniqueAsync(dbContext, name, null, cancellationToken);

        var role = new Role
        {
            Nombre = name,
            Descripcion = request.Description?.Trim()
        };

        dbContext.Roles.Add(role);
        await PostgresErrorTranslator.ExecuteAsync(() => dbContext.SaveChangesAsync(cancellationToken));
        return ToRoleResponse(role);
    }

    public async Task<RoleResponse> UpdateRoleAsync(int id, UpdateRoleRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var role = await dbContext.Roles
            .FirstOrDefaultAsync(r => r.IdRol == id, cancellationToken)
            ?? throw new NotFoundDomainException("El rol no existe.");

        var name = request.Name.Trim();
        await EnsureRoleNameIsUniqueAsync(dbContext, name, id, cancellationToken);

        role.Nombre = name;
        role.Descripcion = request.Description?.Trim();

        await PostgresErrorTranslator.ExecuteAsync(() => dbContext.SaveChangesAsync(cancellationToken));
        return ToRoleResponse(role);
    }

    public async Task DeleteRoleAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var role = await dbContext.Roles
            .FirstOrDefaultAsync(r => r.IdRol == id, cancellationToken)
            ?? throw new NotFoundDomainException("El rol no existe.");

        if (await dbContext.Usuarios.AnyAsync(u => u.IdRol == id, cancellationToken))
            throw new ConflictDomainException("El rol tiene usuarios asociados y no se puede eliminar.");

        dbContext.Roles.Remove(role);
        await PostgresErrorTranslator.ExecuteAsync(() => dbContext.SaveChangesAsync(cancellationToken));
    }

    #endregion

    #region Usuarios

    public async Task<PagedResult<UsuarioResponse>> GetUsuariosAsync(PagedRequest page, bool? active, int? roleId, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.Usuarios.AsNoTracking().AsQueryable();
        if (active.HasValue) query = query.Where(u => u.Activo == active.Value);
        if (roleId.HasValue) query = query.Where(u => u.IdRol == roleId.Value);
        query = query.OrderBy(u => u.Nombrecompleto);
        var total = await query.CountAsync(cancellationToken);
        var items = (await query.Skip((page.NormalizedPage - 1) * page.NormalizedPageSize).Take(page.NormalizedPageSize).ToListAsync(cancellationToken))
            .Select(ToUsuarioResponse).ToList();
        return new PagedResult<UsuarioResponse>(items, page.NormalizedPage, page.NormalizedPageSize, total);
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

        var email = request.Email.Trim().ToLowerInvariant();
        await EnsureUsuarioEmailIsUniqueAsync(dbContext, email, null, cancellationToken);

        var usuario = new Usuario
        {
            IdRol = request.RoleId,
            Nombrecompleto = request.FullName.Trim(),
            Email = email,
            Telefono = request.Phone?.Trim(),
            Activo = request.Active,
            Fechacreacion = DateTime.UtcNow
        };
        usuario.Passwordhash = _passwordHasher.HashPassword(usuario, request.Password);

        dbContext.Usuarios.Add(usuario);
        await PostgresErrorTranslator.ExecuteAsync(() => dbContext.SaveChangesAsync(cancellationToken));
        return ToUsuarioResponse(usuario);
    }

    public async Task<UsuarioResponse> UpdateUsuarioAsync(int id, UpdateUsuarioRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var usuario = await dbContext.Usuarios
            .FirstOrDefaultAsync(u => u.IdUsuario == id, cancellationToken)
            ?? throw new NotFoundDomainException("El usuario no existe.");

        await EnsureRoleExistsAsync(dbContext, request.RoleId, cancellationToken);

        var email = request.Email.Trim().ToLowerInvariant();
        await EnsureUsuarioEmailIsUniqueAsync(dbContext, email, id, cancellationToken);

        usuario.IdRol = request.RoleId;
        usuario.Nombrecompleto = request.FullName.Trim();
        usuario.Email = email;
        usuario.Telefono = request.Phone?.Trim();
        usuario.Activo = request.Active;

        if (!string.IsNullOrWhiteSpace(request.NewPassword))
        {
            usuario.Passwordhash = _passwordHasher.HashPassword(usuario, request.NewPassword);
        }

        await PostgresErrorTranslator.ExecuteAsync(() => dbContext.SaveChangesAsync(cancellationToken));
        return ToUsuarioResponse(usuario);
    }

    public async Task DeleteUsuarioAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var usuario = await dbContext.Usuarios
            .FirstOrDefaultAsync(u => u.IdUsuario == id, cancellationToken)
            ?? throw new NotFoundDomainException("El usuario no existe.");

        // Borrado lógico: se conserva el historial de compras, facturas, pagos y cierres.
        usuario.Activo = false;
        await PostgresErrorTranslator.ExecuteAsync(() => dbContext.SaveChangesAsync(cancellationToken));
    }

    #endregion

    #region Clientes

    public async Task<PagedResult<ClienteResponse>> GetClientesAsync(PagedRequest page, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.Clientes.AsNoTracking().OrderBy(c => c.Nombrecompleto);
        var total = await query.CountAsync(cancellationToken);
        var items = (await query.Skip((page.NormalizedPage - 1) * page.NormalizedPageSize).Take(page.NormalizedPageSize).ToListAsync(cancellationToken))
            .Select(ToClienteResponse).ToList();
        return new PagedResult<ClienteResponse>(items, page.NormalizedPage, page.NormalizedPageSize, total);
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
        await PostgresErrorTranslator.ExecuteAsync(() => dbContext.SaveChangesAsync(cancellationToken));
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
        if (request.RegisteredAt.HasValue)
            cliente.Fecharegistro = request.RegisteredAt.Value.UtcDateTime;

        await PostgresErrorTranslator.ExecuteAsync(() => dbContext.SaveChangesAsync(cancellationToken));
        return ToClienteResponse(cliente);
    }

    public async Task DeleteClienteAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var cliente = await dbContext.Clientes
            .FirstOrDefaultAsync(c => c.IdCliente == id, cancellationToken)
            ?? throw new NotFoundDomainException("El cliente no existe.");

        var hasOrders = await dbContext.Pedidos.AnyAsync(p => p.IdCliente == id, cancellationToken)
            || await dbContext.Cotizaciones.AnyAsync(c => c.IdCliente == id, cancellationToken);
        if (hasOrders)
            throw new ConflictDomainException("El cliente tiene cotizaciones o pedidos registrados y no se puede eliminar.");

        dbContext.Clientes.Remove(cliente);
        await PostgresErrorTranslator.ExecuteAsync(() => dbContext.SaveChangesAsync(cancellationToken));
    }

    #endregion

    #region Proveedores

    public async Task<PagedResult<ProveedorResponse>> GetProveedoresAsync(PagedRequest page, bool? active, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.Proveedores.AsNoTracking().AsQueryable();
        if (active.HasValue) query = query.Where(p => p.Activo == active.Value);
        query = query.OrderBy(p => p.Nombreempresa);
        var total = await query.CountAsync(cancellationToken);
        var items = (await query.Skip((page.NormalizedPage - 1) * page.NormalizedPageSize).Take(page.NormalizedPageSize).ToListAsync(cancellationToken))
            .Select(ToProveedorResponse).ToList();
        return new PagedResult<ProveedorResponse>(items, page.NormalizedPage, page.NormalizedPageSize, total);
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
        await PostgresErrorTranslator.ExecuteAsync(() => dbContext.SaveChangesAsync(cancellationToken));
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

        await PostgresErrorTranslator.ExecuteAsync(() => dbContext.SaveChangesAsync(cancellationToken));
        return ToProveedorResponse(proveedor);
    }

    public async Task DeleteProveedorAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var proveedor = await dbContext.Proveedores
            .FirstOrDefaultAsync(p => p.IdProveedor == id, cancellationToken)
            ?? throw new NotFoundDomainException("El proveedor no existe.");

        // Borrado lógico: se conserva el historial de compras de materiales.
        proveedor.Activo = false;
        await PostgresErrorTranslator.ExecuteAsync(() => dbContext.SaveChangesAsync(cancellationToken));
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

    private static async Task EnsureRoleNameIsUniqueAsync(
        DB_MehiaDbContext dbContext, string name, int? excludeRoleId, CancellationToken cancellationToken)
    {
        if (await dbContext.Roles.AnyAsync(r => r.Nombre == name && r.IdRol != excludeRoleId, cancellationToken))
            throw new ConflictDomainException("Ya existe un rol con ese nombre.");
    }

    private static async Task EnsureUsuarioEmailIsUniqueAsync(
        DB_MehiaDbContext dbContext, string email, int? excludeUserId, CancellationToken cancellationToken)
    {
        if (await dbContext.Usuarios.AnyAsync(u => u.Email == email && u.IdUsuario != excludeUserId, cancellationToken))
            throw new ConflictDomainException("Ya existe un usuario con ese correo electrónico.");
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
