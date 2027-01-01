using Mehia.Shared.DTOs;

namespace Mehia.Application.Services;

public interface IIdentityService
{
    Task<PagedResult<RoleResponse>> GetRolesAsync(PagedRequest page, CancellationToken cancellationToken);
    Task<RoleResponse?> GetRoleByIdAsync(int id, CancellationToken cancellationToken);
    Task<RoleResponse> CreateRoleAsync(CreateRoleRequest request, CancellationToken cancellationToken);
    Task<RoleResponse> UpdateRoleAsync(int id, UpdateRoleRequest request, CancellationToken cancellationToken);
    Task DeleteRoleAsync(int id, CancellationToken cancellationToken);

    Task<PagedResult<UsuarioResponse>> GetUsuariosAsync(PagedRequest page, bool? active, int? roleId, CancellationToken cancellationToken);
    Task<UsuarioResponse?> GetUsuarioByIdAsync(int id, CancellationToken cancellationToken);
    Task<UsuarioResponse> CreateUsuarioAsync(CreateUsuarioRequest request, CancellationToken cancellationToken);
    Task<UsuarioResponse> UpdateUsuarioAsync(int id, UpdateUsuarioRequest request, CancellationToken cancellationToken);
    Task DeleteUsuarioAsync(int id, CancellationToken cancellationToken);

    Task<PagedResult<ClienteResponse>> GetClientesAsync(PagedRequest page, CancellationToken cancellationToken);
    Task<ClienteResponse?> GetClienteByIdAsync(int id, CancellationToken cancellationToken);
    Task<ClienteResponse> CreateClienteAsync(CreateClienteRequest request, CancellationToken cancellationToken);
    Task<ClienteResponse> UpdateClienteAsync(int id, UpdateClienteRequest request, CancellationToken cancellationToken);
    Task DeleteClienteAsync(int id, CancellationToken cancellationToken);

    Task<PagedResult<ProveedorResponse>> GetProveedoresAsync(PagedRequest page, bool? active, CancellationToken cancellationToken);
    Task<ProveedorResponse?> GetProveedorByIdAsync(int id, CancellationToken cancellationToken);
    Task<ProveedorResponse> CreateProveedorAsync(CreateProveedorRequest request, CancellationToken cancellationToken);
    Task<ProveedorResponse> UpdateProveedorAsync(int id, UpdateProveedorRequest request, CancellationToken cancellationToken);
    Task DeleteProveedorAsync(int id, CancellationToken cancellationToken);
}
