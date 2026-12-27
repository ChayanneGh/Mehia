using Mehia.Shared.DTOs;

namespace Mehia.Application.Services;

public interface IIdentityService
{
    Task<IReadOnlyList<RoleResponse>> GetRolesAsync(CancellationToken cancellationToken);
    Task<RoleResponse?> GetRoleByIdAsync(int id, CancellationToken cancellationToken);
    Task<RoleResponse> CreateRoleAsync(CreateRoleRequest request, CancellationToken cancellationToken);
    Task<RoleResponse> UpdateRoleAsync(int id, UpdateRoleRequest request, CancellationToken cancellationToken);
    Task DeleteRoleAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<UsuarioResponse>> GetUsuariosAsync(CancellationToken cancellationToken);
    Task<UsuarioResponse?> GetUsuarioByIdAsync(int id, CancellationToken cancellationToken);
    Task<UsuarioResponse> CreateUsuarioAsync(CreateUsuarioRequest request, CancellationToken cancellationToken);
    Task<UsuarioResponse> UpdateUsuarioAsync(int id, UpdateUsuarioRequest request, CancellationToken cancellationToken);
    Task DeleteUsuarioAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<ClienteResponse>> GetClientesAsync(CancellationToken cancellationToken);
    Task<ClienteResponse?> GetClienteByIdAsync(int id, CancellationToken cancellationToken);
    Task<ClienteResponse> CreateClienteAsync(CreateClienteRequest request, CancellationToken cancellationToken);
    Task<ClienteResponse> UpdateClienteAsync(int id, UpdateClienteRequest request, CancellationToken cancellationToken);
    Task DeleteClienteAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<ProveedorResponse>> GetProveedoresAsync(CancellationToken cancellationToken);
    Task<ProveedorResponse?> GetProveedorByIdAsync(int id, CancellationToken cancellationToken);
    Task<ProveedorResponse> CreateProveedorAsync(CreateProveedorRequest request, CancellationToken cancellationToken);
    Task<ProveedorResponse> UpdateProveedorAsync(int id, UpdateProveedorRequest request, CancellationToken cancellationToken);
    Task DeleteProveedorAsync(int id, CancellationToken cancellationToken);
}
