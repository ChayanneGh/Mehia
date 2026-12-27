using Mehia.Application.Services;
using Mehia.Shared.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Mehia.Api.Controller;

[ApiController]
public sealed class IdentityController(IIdentityService service) : ControllerBase
{
    #region Roles

    [HttpGet("api/roles")]
    [Tags("Roles")]
    [EndpointSummary("Obtiene los roles")]
    [ProducesResponseType<IReadOnlyList<RoleResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RoleResponse>>> GetRoles(CancellationToken ct) =>
        Ok(await service.GetRolesAsync(ct));

    [HttpGet("api/roles/{id:int}")]
    [Tags("Roles")]
    [EndpointSummary("Obtiene un rol por ID")]
    [ProducesResponseType<RoleResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoleResponse>> GetRoleById(int id, CancellationToken ct) =>
        await service.GetRoleByIdAsync(id, ct) is { } r ? Ok(r) : NotFound();

    [HttpPost("api/roles")]
    [Tags("Roles")]
    [EndpointSummary("Crea un rol")]
    [ProducesResponseType<RoleResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RoleResponse>> CreateRole(CreateRoleRequest req, CancellationToken ct)
    {
        var r = await service.CreateRoleAsync(req, ct);
        return CreatedAtAction(nameof(GetRoleById), new { id = r.Id }, r);
    }

    [HttpPut("api/roles/{id:int}")]
    [Tags("Roles")]
    [EndpointSummary("Actualiza un rol")]
    [ProducesResponseType<RoleResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoleResponse>> UpdateRole(int id, UpdateRoleRequest req, CancellationToken ct) =>
        Ok(await service.UpdateRoleAsync(id, req, ct));

    [HttpDelete("api/roles/{id:int}")]
    [Tags("Roles")]
    [EndpointSummary("Elimina un rol")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteRole(int id, CancellationToken ct)
    {
        await service.DeleteRoleAsync(id, ct);
        return NoContent();
    }

    #endregion

    #region Usuarios

    [HttpGet("api/usuarios")]
    [Tags("Usuarios")]
    [EndpointSummary("Obtiene los usuarios")]
    [ProducesResponseType<IReadOnlyList<UsuarioResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<UsuarioResponse>>> GetUsuarios(CancellationToken ct) =>
        Ok(await service.GetUsuariosAsync(ct));

    [HttpGet("api/usuarios/{id:int}")]
    [Tags("Usuarios")]
    [EndpointSummary("Obtiene un usuario por ID")]
    [ProducesResponseType<UsuarioResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UsuarioResponse>> GetUsuarioById(int id, CancellationToken ct) =>
        await service.GetUsuarioByIdAsync(id, ct) is { } u ? Ok(u) : NotFound();

    [HttpPost("api/usuarios")]
    [Tags("Usuarios")]
    [EndpointSummary("Crea un usuario")]
    [ProducesResponseType<UsuarioResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UsuarioResponse>> CreateUsuario(CreateUsuarioRequest req, CancellationToken ct)
    {
        var u = await service.CreateUsuarioAsync(req, ct);
        return CreatedAtAction(nameof(GetUsuarioById), new { id = u.Id }, u);
    }

    [HttpPut("api/usuarios/{id:int}")]
    [Tags("Usuarios")]
    [EndpointSummary("Actualiza un usuario")]
    [ProducesResponseType<UsuarioResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UsuarioResponse>> UpdateUsuario(int id, UpdateUsuarioRequest req, CancellationToken ct) =>
        Ok(await service.UpdateUsuarioAsync(id, req, ct));

    [HttpDelete("api/usuarios/{id:int}")]
    [Tags("Usuarios")]
    [EndpointSummary("Elimina un usuario")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteUsuario(int id, CancellationToken ct)
    {
        await service.DeleteUsuarioAsync(id, ct);
        return NoContent();
    }

    #endregion

    #region Clientes

    [HttpGet("api/clientes")]
    [Tags("Clientes")]
    [EndpointSummary("Obtiene los clientes")]
    [ProducesResponseType<IReadOnlyList<ClienteResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ClienteResponse>>> GetClientes(CancellationToken ct) =>
        Ok(await service.GetClientesAsync(ct));

    [HttpGet("api/clientes/{id:int}")]
    [Tags("Clientes")]
    [EndpointSummary("Obtiene un cliente por ID")]
    [ProducesResponseType<ClienteResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClienteResponse>> GetClienteById(int id, CancellationToken ct) =>
        await service.GetClienteByIdAsync(id, ct) is { } c ? Ok(c) : NotFound();

    [HttpPost("api/clientes")]
    [Tags("Clientes")]
    [EndpointSummary("Crea un cliente")]
    [ProducesResponseType<ClienteResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ClienteResponse>> CreateCliente(CreateClienteRequest req, CancellationToken ct)
    {
        var c = await service.CreateClienteAsync(req, ct);
        return CreatedAtAction(nameof(GetClienteById), new { id = c.Id }, c);
    }

    [HttpPut("api/clientes/{id:int}")]
    [Tags("Clientes")]
    [EndpointSummary("Actualiza un cliente")]
    [ProducesResponseType<ClienteResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClienteResponse>> UpdateCliente(int id, UpdateClienteRequest req, CancellationToken ct) =>
        Ok(await service.UpdateClienteAsync(id, req, ct));

    [HttpDelete("api/clientes/{id:int}")]
    [Tags("Clientes")]
    [EndpointSummary("Elimina un cliente")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCliente(int id, CancellationToken ct)
    {
        await service.DeleteClienteAsync(id, ct);
        return NoContent();
    }

    #endregion

    #region Proveedores

    [HttpGet("api/proveedores")]
    [Tags("Proveedores")]
    [EndpointSummary("Obtiene los proveedores")]
    [ProducesResponseType<IReadOnlyList<ProveedorResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProveedorResponse>>> GetProveedores(CancellationToken ct) =>
        Ok(await service.GetProveedoresAsync(ct));

    [HttpGet("api/proveedores/{id:int}")]
    [Tags("Proveedores")]
    [EndpointSummary("Obtiene un proveedor por ID")]
    [ProducesResponseType<ProveedorResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProveedorResponse>> GetProveedorById(int id, CancellationToken ct) =>
        await service.GetProveedorByIdAsync(id, ct) is { } p ? Ok(p) : NotFound();

    [HttpPost("api/proveedores")]
    [Tags("Proveedores")]
    [EndpointSummary("Crea un proveedor")]
    [ProducesResponseType<ProveedorResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProveedorResponse>> CreateProveedor(CreateProveedorRequest req, CancellationToken ct)
    {
        var p = await service.CreateProveedorAsync(req, ct);
        return CreatedAtAction(nameof(GetProveedorById), new { id = p.Id }, p);
    }

    [HttpPut("api/proveedores/{id:int}")]
    [Tags("Proveedores")]
    [EndpointSummary("Actualiza un proveedor")]
    [ProducesResponseType<ProveedorResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProveedorResponse>> UpdateProveedor(int id, UpdateProveedorRequest req, CancellationToken ct) =>
        Ok(await service.UpdateProveedorAsync(id, req, ct));

    [HttpDelete("api/proveedores/{id:int}")]
    [Tags("Proveedores")]
    [EndpointSummary("Elimina un proveedor")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteProveedor(int id, CancellationToken ct)
    {
        await service.DeleteProveedorAsync(id, ct);
        return NoContent();
    }

    #endregion
}
