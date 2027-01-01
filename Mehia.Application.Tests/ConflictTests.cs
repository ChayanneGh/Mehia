using Mehia.Application.Services;
using Mehia.Domain.Exceptions;
using Mehia.Infrastructure.Models;
using Mehia.Shared.DTOs;
using Mehia.Shared.Enums;

namespace Mehia.Application.Tests;

public sealed class ConflictTests
{
    private static async Task<TestDbContextFactory> SeedBaseAsync(string testName)
    {
        var factory = new TestDbContextFactory(testName);
        await using var db = await factory.CreateDbContextAsync();
        db.Roles.Add(new Role { Nombre = "Admin" });
        db.Usuarios.Add(new Usuario
        {
            IdRol = 1, Nombrecompleto = "Admin", Email = "admin@mehia.com",
            Passwordhash = "x", Activo = true, Fechacreacion = DateTime.UtcNow
        });
        db.Clientes.Add(new Cliente { Nombrecompleto = "Cliente", Telefono = "809-000-0000" });
        db.Tipostrabajos.Add(new Tipostrabajo
        {
            Nombre = "Puerta", Porcentajedesperdiciobase = 8, Porcentajemargenbase = 30,
            Nivelcomplejidad = 3, Requierecostoriesgopordefecto = false, Costoriesgosugerido = 0
        });
        await db.SaveChangesAsync();
        return factory;
    }

    [Fact]
    public async Task CreateUsuario_DuplicateEmail_ThrowsConflict()
    {
        var factory = await SeedBaseAsync(nameof(CreateUsuario_DuplicateEmail_ThrowsConflict));
        var service = new IdentityService(factory);

        await Assert.ThrowsAsync<ConflictDomainException>(() => service.CreateUsuarioAsync(
            new CreateUsuarioRequest
            {
                RoleId = 1, FullName = "Otro", Email = "ADMIN@mehia.com",
                Password = "secret123", Active = true
            }, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateUsuario_DuplicateEmail_ThrowsConflict()
    {
        var factory = await SeedBaseAsync(nameof(UpdateUsuario_DuplicateEmail_ThrowsConflict));
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Usuarios.Add(new Usuario
            {
                IdRol = 1, Nombrecompleto = "Vendedor", Email = "vendedor@mehia.com",
                Passwordhash = "x", Activo = true, Fechacreacion = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        var service = new IdentityService(factory);
        await Assert.ThrowsAsync<ConflictDomainException>(() => service.UpdateUsuarioAsync(2,
            new UpdateUsuarioRequest
            {
                RoleId = 1, FullName = "Vendedor", Email = "admin@mehia.com", Active = true
            }, CancellationToken.None));
    }

    [Fact]
    public async Task CreateRole_DuplicateName_ThrowsConflict()
    {
        var factory = await SeedBaseAsync(nameof(CreateRole_DuplicateName_ThrowsConflict));
        var service = new IdentityService(factory);

        await Assert.ThrowsAsync<ConflictDomainException>(() =>
            service.CreateRoleAsync(new CreateRoleRequest { Name = "Admin" }, CancellationToken.None));
    }

    [Fact]
    public async Task CreateFactura_DuplicateInvoiceNumber_ThrowsConflict()
    {
        var factory = await SeedBaseAsync(nameof(CreateFactura_DuplicateInvoiceNumber_ThrowsConflict));
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Pedidos.Add(new Pedido
            {
                IdCliente = 1, IdTipotrabajo = 1, Tipopedido = "Fabricacion", Estado = "Entregado",
                Fechacreacion = DateTime.UtcNow, Totalacordado = 1000m
            });
            await db.SaveChangesAsync();
            db.Facturas.Add(new Factura
            {
                IdPedido = 1, Numerofactura = "F-001", Tipocomprobante = "Factura",
                Fechaemision = DateTime.UtcNow, Subtotal = 1000m, Impuestos = 180m,
                Totalfacturado = 1180m, Estadopago = "Pendiente", Anulado = false
            });
            await db.SaveChangesAsync();
        }

        var service = new FinanceService(factory);
        await Assert.ThrowsAsync<ConflictDomainException>(() => service.CreateFacturaAsync(
            new CreateFacturaRequest
            {
                OrderId = 1, InvoiceNumber = "F-001", ReceiptType = ReceiptType.Factura,
                Subtotal = 1000m, Taxes = 180m
            }, CancellationToken.None));
    }

    [Fact]
    public async Task DeleteRole_WithUsers_ThrowsConflict()
    {
        var factory = await SeedBaseAsync(nameof(DeleteRole_WithUsers_ThrowsConflict));
        var service = new IdentityService(factory);

        await Assert.ThrowsAsync<ConflictDomainException>(() => service.DeleteRoleAsync(1, CancellationToken.None));
    }

    [Fact]
    public async Task DeleteCliente_WithOrders_ThrowsConflict()
    {
        var factory = await SeedBaseAsync(nameof(DeleteCliente_WithOrders_ThrowsConflict));
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Pedidos.Add(new Pedido
            {
                IdCliente = 1, IdTipotrabajo = 1, Tipopedido = "Fabricacion", Estado = "Cotizado",
                Fechacreacion = DateTime.UtcNow, Totalacordado = 100m
            });
            await db.SaveChangesAsync();
        }

        var service = new IdentityService(factory);
        await Assert.ThrowsAsync<ConflictDomainException>(() => service.DeleteClienteAsync(1, CancellationToken.None));
    }

    [Fact]
    public async Task DeleteProveedor_WithPurchases_IsSoftDelete()
    {
        var factory = await SeedBaseAsync(nameof(DeleteProveedor_WithPurchases_IsSoftDelete));
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Proveedores.Add(new Proveedore { Nombreempresa = "Proveedor", Telefono = "809-000-0000", Activo = true });
            await db.SaveChangesAsync();
            db.Compramaterials.Add(new Compramaterial
            {
                IdProveedor = 1, IdUsuarioregistro = 1, Fechacompra = DateTime.UtcNow, Totalcompra = 100m
            });
            await db.SaveChangesAsync();
        }

        var service = new IdentityService(factory);
        await service.DeleteProveedorAsync(1, CancellationToken.None);

        var persisted = await service.GetProveedorByIdAsync(1, CancellationToken.None);
        Assert.NotNull(persisted);
        Assert.False(persisted!.Active);
    }

    [Fact]
    public async Task DeleteMaterial_WithMovements_ThrowsConflict()
    {
        var factory = await SeedBaseAsync(nameof(DeleteMaterial_WithMovements_ThrowsConflict));
        await using (var db = await factory.CreateDbContextAsync())
        {
            db.Proveedores.Add(new Proveedore { Nombreempresa = "Proveedor", Telefono = "809-000-0000", Activo = true });
            db.Materiales.Add(new Materiale
            {
                Nombre = "Roble", Tipo = "Madera", Unidadmedida = "Ft3",
                Stockactual = 5m, Costopromedio = 100m, Stockminimo = 1m
            });
            await db.SaveChangesAsync();
            db.Compramaterials.Add(new Compramaterial
            {
                IdProveedor = 1, IdUsuarioregistro = 1, Fechacompra = DateTime.UtcNow, Totalcompra = 100m
            });
            await db.SaveChangesAsync();
            db.Detallecompras.Add(new Detallecompra
            {
                IdCompra = 1, IdMaterial = 1, Cantidad = 1m, Costounitario = 100m, Subtotal = 100m
            });
            await db.SaveChangesAsync();
        }

        var service = new InventoryService(factory);
        await Assert.ThrowsAsync<ConflictDomainException>(() => service.DeleteMaterialAsync(1, CancellationToken.None));
    }
}
