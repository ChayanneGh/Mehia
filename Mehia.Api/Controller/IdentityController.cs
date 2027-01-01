using Mehia.Api.Security;
using Mehia.Application.Services;
using Mehia.Shared.DTOs;
using Mehia.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mehia.Api.Controller;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.Admin)]
public sealed class IdentityController(IIdentityService service) : ControllerBase
{
    [HttpGet("api/roles")]
    [Tags("Roles")]
    [EndpointSummary("Obtiene los roles (paginado)")]
    [ProducesResponseType<PagedResult<RoleResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<RoleResponse>>> GetRoles([FromQuery] PagedRequest page, CancellationToken ct) =>
        Ok(await service.GetRolesAsync(page, ct));

    [HttpGet("api/roles/{id:int}")]
    [Tags("Roles")]
    [EndpointSummary("Obtiene un rol por ID")]
    [ProducesResponseType<RoleResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoleResponse>> GetRoleById(int id, CancellationToken ct) =>
        Ok(await service.GetRoleByIdAsync(id, ct) ?? throw new NotFoundDomainException("El rol no existe."));

    [HttpPost("api/roles")]
    [Tags("Roles")]
    [EndpointSummary("Crea un rol")]
    [ProducesResponseType<RoleResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoleResponse>> CreateRole(CreateRoleRequest req, CancellationToken ct)
    {
        var r = await service.CreateRoleAsync(req, ct);
        return CreatedAtAction(nameof(GetRoleById), new { id = r.Id }, r);
    }

    [HttpPut("api/roles/{id:int}")]
    [Tags("Roles")]
    [EndpointSummary("Actualiza un rol")]
    [ProducesResponseType<RoleResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoleResponse>> UpdateRole(int id, UpdateRoleRequest req, CancellationToken ct) =>
        Ok(await service.UpdateRoleAsync(id, req, ct));

    [HttpDelete("api/roles/{id:int}")]
    [Tags("Roles")]
    [EndpointSummary("Elimina un rol")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteRole(int id, CancellationToken ct)
    {
        await service.DeleteRoleAsync(id, ct);
        return NoContent();
    }

    [HttpGet("api/usuarios")]
    [Tags("Usuarios")]
    [EndpointSummary("Obtiene los usuarios (paginado, filtros: active, roleId)")]
    [ProducesResponseType<PagedResult<UsuarioResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<UsuarioResponse>>> GetUsuarios([FromQuery] PagedRequest page, [FromQuery] bool? active, [FromQuery] int? roleId, CancellationToken ct) =>
        Ok(await service.GetUsuariosAsync(page, active, roleId, ct));

    [HttpGet("api/usuarios/{id:int}")]
    [Tags("Usuarios")]
    [EndpointSummary("Obtiene un usuario por ID")]
    [ProducesResponseType<UsuarioResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UsuarioResponse>> GetUsuarioById(int id, CancellationToken ct) =>
        Ok(await service.GetUsuarioByIdAsync(id, ct) ?? throw new NotFoundDomainException("El usuario no existe."));

    [HttpPost("api/usuarios")]
    [Tags("Usuarios")]
    [EndpointSummary("Crea un usuario")]
    [ProducesResponseType<UsuarioResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UsuarioResponse>> CreateUsuario(CreateUsuarioRequest req, CancellationToken ct)
    {
        var u = await service.CreateUsuarioAsync(req, ct);
        return CreatedAtAction(nameof(GetUsuarioById), new { id = u.Id }, u);
    }

    [HttpPut("api/usuarios/{id:int}")]
    [Tags("Usuarios")]
    [EndpointSummary("Actualiza un usuario")]
    [ProducesResponseType<UsuarioResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UsuarioResponse>> UpdateUsuario(int id, UpdateUsuarioRequest req, CancellationToken ct) =>
        Ok(await service.UpdateUsuarioAsync(id, req, ct));

    [HttpDelete("api/usuarios/{id:int}")]
    [Tags("Usuarios")]
    [EndpointSummary("Desactiva un usuario (borrado l?gico)")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteUsuario(int id, CancellationToken ct)
    {
        await service.DeleteUsuarioAsync(id, ct);
        return NoContent();
    }

    [HttpGet("api/clientes")]
    [Tags("Clientes")]
    [EndpointSummary("Obtiene los clientes (paginado)")]
    [ProducesResponseType<PagedResult<ClienteResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ClienteResponse>>> GetClientes([FromQuery] PagedRequest page, CancellationToken ct) =>
        Ok(await service.GetClientesAsync(page, ct));

    [HttpGet("api/clientes/{id:int}")]
    [Tags("Clientes")]
    [EndpointSummary("Obtiene un cliente por ID")]
    [ProducesResponseType<ClienteResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClienteResponse>> GetClienteById(int id, CancellationToken ct) =>
        Ok(await service.GetClienteByIdAsync(id, ct) ?? throw new NotFoundDomainException("El cliente no existe."));

    [HttpPost("api/clientes")]
    [Tags("Clientes")]
    [EndpointSummary("Crea un cliente")]
    [ProducesResponseType<ClienteResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ClienteResponse>> CreateCliente(CreateClienteRequest req, CancellationToken ct)
    {
        var c = await service.CreateClienteAsync(req, ct);
        return CreatedAtAction(nameof(GetClienteById), new { id = c.Id }, c);
    }

    [HttpPut("api/clientes/{id:int}")]
    [Tags("Clientes")]
    [EndpointSummary("Actualiza un cliente")]
    [ProducesResponseType<ClienteResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ClienteResponse>> UpdateCliente(int id, UpdateClienteRequest req, CancellationToken ct) =>
        Ok(await service.UpdateClienteAsync(id, req, ct));

    [HttpDelete("api/clientes/{id:int}")]
    [Tags("Clientes")]
    [EndpointSummary("Elimina un cliente")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteCliente(int id, CancellationToken ct)
    {
        await service.DeleteClienteAsync(id, ct);
        return NoContent();
    }

    [HttpGet("api/proveedores")]
    [Tags("Proveedores")]
    [EndpointSummary("Obtiene los proveedores (paginado, filtro: active)")]
    [ProducesResponseType<PagedResult<ProveedorResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ProveedorResponse>>> GetProveedores([FromQuery] PagedRequest page, [FromQuery] bool? active, CancellationToken ct) =>
        Ok(await service.GetProveedoresAsync(page, active, ct));

    [HttpGet("api/proveedores/{id:int}")]
    [Tags("Proveedores")]
    [EndpointSummary("Obtiene un proveedor por ID")]
    [ProducesResponseType<ProveedorResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProveedorResponse>> GetProveedorById(int id, CancellationToken ct) =>
        Ok(await service.GetProveedorByIdAsync(id, ct) ?? throw new NotFoundDomainException("El proveedor no existe."));

    [HttpPost("api/proveedores")]
    [Tags("Proveedores")]
    [EndpointSummary("Crea un proveedor")]
    [ProducesResponseType<ProveedorResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProveedorResponse>> CreateProveedor(CreateProveedorRequest req, CancellationToken ct)
    {
        var p = await service.CreateProveedorAsync(req, ct);
        return CreatedAtAction(nameof(GetProveedorById), new { id = p.Id }, p);
    }

    [HttpPut("api/proveedores/{id:int}")]
    [Tags("Proveedores")]
    [EndpointSummary("Actualiza un proveedor")]
    [ProducesResponseType<ProveedorResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProveedorResponse>> UpdateProveedor(int id, UpdateProveedorRequest req, CancellationToken ct) =>
        Ok(await service.UpdateProveedorAsync(id, req, ct));

    [HttpDelete("api/proveedores/{id:int}")]
    [Tags("Proveedores")]
    [EndpointSummary("Desactiva un proveedor (borrado l?gico)")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteProveedor(int id, CancellationToken ct)
    {
        await service.DeleteProveedorAsync(id, ct);
        return NoContent();
    }
}
